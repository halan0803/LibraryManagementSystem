using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Infrastructure.Configuration;
using LibraryManagementSystem.Infrastructure.Gateways;

namespace LibraryManagementSystem.Tests;

// Kiểm thử các lỗi đã sửa ở lượt chạy thử thứ hai trên dữ liệu thật:
// giá bìa kế thừa, hoàn tất sửa chữa, đối soát chuyển khoản, tra cứu ẩn cuốn không lưu thông,
// tìm theo từng từ, mã thể loại không phân biệt hoa thường, không xử lý trùng sự kiện.
internal static class KiemThuSuaLoiLan2
{
    internal static int RunAll()
    {
        int loi = 0;
        void Chay(string ten, Action<MoiTruong> kiemThu)
        {
            using var mt = new MoiTruong();
            try
            {
                kiemThu(mt);
                Console.WriteLine("PASS: " + ten);
            }
            catch (Exception e)
            {
                loi++;
                Console.WriteLine("FAIL: " + ten + " -> " + e.Message);
            }
        }

        Chay("Nhập cuốn không ghi giá thì lấy giá bìa của đầu sách", mt =>
        {
            var cuon = mt.A.Sach.NhapCuon(mt.Tt, MaMoi(), "C9", "DS", null, TinhTrangSach.Tot, "KE");
            XacNhan(cuon.GiaBia == 100000m, "giá bìa phải là 100000");
            var coGia = mt.A.Sach.NhapCuon(mt.Tt, MaMoi(), "C10", "DS", 80000m, TinhTrangSach.Tot, "KE");
            XacNhan(coGia.GiaBia == 80000m, "giá nhập tay phải được giữ");
        });

        Chay("Hoàn tất sửa chữa đưa cuốn hư nhẹ về sẵn sàng", mt =>
        {
            mt.TraHong("C1", TinhTrangSach.HuNhe);
            XacNhan(mt.Cuon("C1").TrangThaiLuuThong == TrangThaiCuonSach.DangSua, "trả hư nhẹ phải vào trạng thái đang sửa");
            MongDoiLoi(() => mt.A.Sach.HoanTatSuaChua(mt.Tt, MaMoi(), "C1", TinhTrangSach.HuNang));
            MongDoiLoi(() => mt.A.Sach.HoanTatSuaChua(mt.Dg, MaMoi(), "C1", TinhTrangSach.Tot));
            var cuon = mt.A.Sach.HoanTatSuaChua(mt.Tt, MaMoi(), "C1", TinhTrangSach.HaoMon);
            XacNhan(cuon.TrangThaiLuuThong == TrangThaiCuonSach.SanSang && cuon.TinhTrangVatLy == TinhTrangSach.HaoMon,
                "sau khi sửa phải sẵn sàng, tình trạng hao mòn");
            MongDoiLoi(() => mt.A.Sach.HoanTatSuaChua(mt.Tt, MaMoi(), "C2", TinhTrangSach.Tot));
        });

        Chay("Hoàn tất sửa chữa cấp quyền cho người đang chờ", mt =>
        {
            var dong = mt.Muon(mt.The1, "C1");
            var dk = mt.A.HangCho.DangKyCho(mt.Tt, MaMoi(), mt.The2DocGia, "C1");
            mt.A.MuonTra.TraTungCuon(mt.Tt, MaMoi(), dong, "C1", mt.Cuon("C1").PhienBanDuLieu,
                mt.DongHo.HomNay, TinhTrangSach.HuNhe, "Rách bìa");
            var cuon = mt.A.Sach.HoanTatSuaChua(mt.Tt, MaMoi(), "C1", TinhTrangSach.Tot);
            XacNhan(cuon.TrangThaiLuuThong == TrangThaiCuonSach.DangGiuCho,
                "có người chờ thì cuốn sửa xong phải chuyển sang giữ chỗ, đang là " + cuon.TrangThaiLuuThong);
            XacNhan(dk.MaDocGia == mt.The2DocGia, "đăng ký đúng độc giả");
        });

        Chay("Đối soát chuyển khoản ghi đã thu đủ và lập phiếu thu", mt =>
        {
            var dong = mt.Muon(mt.The1, "C1");
            var suCo = mt.A.SuCo.BaoMat(mt.Tt, MaMoi(), dong, "Biên bản mất sách");
            var maKhoan = mt.A.SuCo.ChotBoiThuong(mt.Tt, MaMoi(), suCo, "Theo giá bìa")!;
            mt.A.ThanhToan.GhiChoDoiSoat(mt.Tt, MaMoi(), maKhoan, "Ảnh chụp chuyển khoản");
            mt.A.ThanhToan.DoiSoat(mt.Ql, MaMoi(), maKhoan, "Sao kê ngân hàng");
            var khoan = mt.A.TraCuuThongKe.XemNghiaVu(mt.Ql, mt.The1DocGia).KhoanThu.Single(x => x.MaKhoan == maKhoan);
            XacNhan(khoan.TrangThai == TrangThaiKhoanThu.DaThuDu && khoan.SoTienConNo() == 0,
                "khoản phải đã thu đủ, đang là " + khoan.TrangThai + " còn nợ " + khoan.SoTienConNo());
            var bc = mt.A.TraCuuThongKe.ThongKe(mt.Ql, mt.DongHo.HomNay, mt.DongHo.HomNay);
            XacNhan(bc.TongThucThu == 100000m, "phiếu thu phải ghi 100000, đang là " + bc.TongThucThu);
            var loiThu = MongDoiLoi(() => mt.A.ThanhToan.XacNhanThu(mt.Tt, MaMoi(), [new TienThu(maKhoan, 100000m)], "Thu lần hai"));
            XacNhan(loiThu.MaLoi == "DA_THU", "thu lần hai phải báo đã thu, mã lỗi " + loiThu.MaLoi);
        });

        Chay("Tra cứu ẩn cuốn đã thuộc độc giả và cuốn đã thanh lý", mt =>
        {
            // C1: mất, độc giả bồi thường đủ -> cuốn thuộc độc giả.
            var dong = mt.Muon(mt.The1, "C1");
            var suCo = mt.A.SuCo.BaoMat(mt.Tt, MaMoi(), dong, "Biên bản mất sách");
            var maKhoan = mt.A.SuCo.ChotBoiThuong(mt.Tt, MaMoi(), suCo, "Theo giá bìa")!;
            mt.A.ThanhToan.XacNhanThu(mt.Tt, MaMoi(), [new TienThu(maKhoan, 100000m)], "Thu tiền mặt");
            XacNhan(mt.Cuon("C1").QuyenSoHuu == QuyenSoHuuSach.NguoiDoc, "C1 phải thuộc độc giả");
            // C2: trả hư nặng rồi thanh lý.
            mt.TraHong("C2", TinhTrangSach.HuNang);
            var duyet = mt.A.SuCo.DuyetThanhLy(mt.Ql, MaMoi(), "C2", "Hư nặng");
            mt.A.SuCo.ThanhLy(mt.Tt, MaMoi(), "C2", duyet, "Không sửa được");
            var cacCuon = mt.A.TraCuuThongKe.TraCuu(mt.Tt, "OOP").Single().Cuon.Select(x => x.MaCuon).ToArray();
            XacNhan(!cacCuon.Contains("C1") && !cacCuon.Contains("C2") && cacCuon.Contains("C3"),
                "kết quả tra cứu: " + string.Join(",", cacCuon));
        });

        Chay("Tìm theo từng từ, không cần đúng thứ tự, nhiều dấu cách", mt =>
        {
            XacNhan(mt.A.TraCuuThongKe.TraCuu(mt.Tt, "lập  trình").Count == 1, "\"lập  trình\"");
            XacNhan(mt.A.TraCuuThongKe.TraCuu(mt.Tt, "trinh lap").Count == 1, "\"trinh lap\"");
            XacNhan(mt.A.TraCuuThongKe.TraCuu(mt.Tt, "lap huong").Count == 1, "\"lap huong\"");
            XacNhan(mt.A.TraCuuThongKe.TraCuu(mt.Tt, "dang lap").Count == 1, "tên tác giả có chữ đ");
            XacNhan(mt.A.TraCuuThongKe.TraCuu(mt.Tt, "lap python").Count == 0, "từ không có phải không ra kết quả");
            XacNhan(mt.A.TraCuuThongKe.TraCuu(mt.Tt, "").Count == 1, "từ khóa trống liệt kê tất cả");
        });

        Chay("Lọc thể loại không phân biệt hoa thường", mt =>
        {
            XacNhan(mt.A.TraCuuThongKe.TraCuu(mt.Tt, "", "tl").Count == 1, "\"tl\" phải tìm ra TL");
            MongDoiLoi(() => mt.A.TraCuuThongKe.TraCuu(mt.Tt, "", "KHONGCO"));
        });

        Chay("Không xử lý trùng sự kiện, không gửi trùng thông báo", mt =>
        {
            var dong = mt.Muon(mt.The1, "C1");
            mt.A.HangCho.DangKyCho(mt.Tt, MaMoi(), mt.The2DocGia, "C1");
            mt.A.MuonTra.TraTungCuon(mt.Tt, MaMoi(), dong, "C1", mt.Cuon("C1").PhienBanDuLieu,
                mt.DongHo.HomNay, TinhTrangSach.Tot);
            int SoThongBao() => mt.A.ThongBao.DanhSach(mt.Tt).Count;
            var truoc = SoThongBao();
            // Thêm vài lệnh ghi nữa: các sự kiện cũ không được xử lý lại.
            mt.A.Sach.LuuTacGia(mt.Tt, MaMoi(), "TG9", "Tác giả chín");
            mt.A.Sach.LuuTacGia(mt.Tt, MaMoi(), "TG8", "Tác giả tám");
            XacNhan(SoThongBao() == truoc, "số thông báo thay đổi từ " + truoc + " thành " + SoThongBao());
            var tx = mt.A.GiaoDich;
            tx.BatDau();
            try
            {
                var xuLy = tx.Kho<XuLySuKien>().LayTatCa();
                var suKien = tx.Kho<SuKienThuVien>().LayTatCa().Count;
                XacNhan(xuLy.All(x => x.ThanhCong && x.SoLan == 1), "mỗi cặp sự kiện/observer chỉ xử lý một lần");
                XacNhan(xuLy.Count == suKien * 2, "mỗi sự kiện có đủ 2 observer xử lý");
                var thongBao = tx.Kho<ThongBao>().LayTatCa();
                XacNhan(thongBao.GroupBy(x => (x.MaSuKien, x.NguoiNhan)).All(g => g.Count() == 1), "có thông báo trùng");
            }
            finally { tx.Rollback(); }
        });

        Console.WriteLine($"KiemThuSuaLoiLan2: {(loi == 0 ? "tất cả PASS" : loi + " FAIL")}");
        return loi;
    }

    private static void XacNhan(bool dieuKien, string moTa)
    {
        if (!dieuKien) throw new InvalidOperationException(moTa);
    }

    private static NghiepVuException MongDoiLoi(Action hanhDong)
    {
        try { hanhDong(); }
        catch (NghiepVuException e) { return e; }
        throw new InvalidOperationException("Mong đợi lỗi nghiệp vụ nhưng lệnh vẫn chạy.");
    }

    // Kho JSON tạm với 1 đầu sách, 3 cuốn, thủ thư, quản lý và hai độc giả có thẻ.
    private sealed class MoiTruong : IDisposable
    {
        private readonly string tep = Path.Combine(Path.GetTempPath(), "thu-vien-sua-loi-" + Guid.NewGuid().ToString("N") + ".json");
        public DongHoThu DongHo { get; } = new();
        public NghiepVuMuon A { get; }
        public PhienLamViec Tt { get; }
        public PhienLamViec Ql { get; }
        public PhienLamViec Dg { get; }
        public string The1 { get; }
        public string The1DocGia { get; }
        public string The2DocGia { get; }

        public MoiTruong()
        {
            var truong = new DonViTruongGiaLap(new[]
            {
                new ThongTinTruong("SV01", "Sinh viên Một", LoaiDocGia.SinhVien, true),
                new ThongTinTruong("SV02", "Sinh viên Hai", LoaiDocGia.SinhVien, true)
            });
            A = new NghiepVuMuon(tep, new CauHinhThuVien(), DongHo, truong);
            var tx = A.GiaoDich;
            tx.BatDau();
            try
            {
                tx.Kho<NhanVien>().Luu(new NhanVien("NV01", "Thủ thư", VaiTro.ThuThu));
                tx.Kho<NhanVien>().Luu(new NhanVien("NV02", "Quản lý", VaiTro.QuanLy));
                tx.Kho<TaiKhoan>().Luu(new TaiKhoan("TK01", "tt", "Demo123!", VaiTro.ThuThu, maNhanVien: "NV01"));
                tx.Kho<TaiKhoan>().Luu(new TaiKhoan("TK02", "ql", "Demo123!", VaiTro.QuanLy, maNhanVien: "NV02"));
                tx.Commit();
            }
            catch { tx.Rollback(); throw; }
            Tt = A.TaiKhoan.DangNhap("tt", "Demo123!");
            Ql = A.TaiKhoan.DangNhap("ql", "Demo123!");
            var t1 = A.The.CapThe(Tt, MaMoi(), "SV01", LoaiDocGia.SinhVien, "Sinh viên Một");
            var t2 = A.The.CapThe(Tt, MaMoi(), "SV02", LoaiDocGia.SinhVien, "Sinh viên Hai");
            The1 = t1.MaThe; The1DocGia = t1.MaDocGia; The2DocGia = t2.MaDocGia;
            A.TaiKhoan.TaoTaiKhoanDocGia(Tt, MaMoi(), The1DocGia, "sv01", "Demo123!");
            Dg = A.TaiKhoan.DangNhap("sv01", "Demo123!");
            A.Sach.LuuTacGia(Tt, MaMoi(), "TG", "Đặng Văn Lập");
            A.Sach.LuuTheLoai(Tt, MaMoi(), "TL", "Tin học");
            A.Sach.LuuKe(Tt, MaMoi(), "KE", "A", "1", "1");
            A.Sach.ThemDauSach(Tt, MaMoi(), "DS", "OOP - Lập trình hướng đối tượng", "1", "Tiếng Việt", ["TG"], "TL", gia: 100000m);
            foreach (var ma in new[] { "C1", "C2", "C3" })
                A.Sach.NhapCuon(Tt, MaMoi(), ma, "DS", 100000m, TinhTrangSach.Tot, "KE");
        }

        public CuonSach Cuon(string ma) => A.KhoSach.TimCuon(Tt, ma)!;

        public string Muon(string maThe, string maCuon) =>
            A.MuonTra.LapPhieuMuon(Tt, MaMoi(), maThe, [new CuonMuon(maCuon, Cuon(maCuon).PhienBanDuLieu)]).MaDong[0];

        public void TraHong(string maCuon, TinhTrangSach tinhTrang)
        {
            var dong = Muon(The1, maCuon);
            A.MuonTra.TraTungCuon(Tt, MaMoi(), dong, maCuon, Cuon(maCuon).PhienBanDuLieu,
                DongHo.HomNay, tinhTrang, "Ảnh chụp tình trạng");
        }

        public void Dispose()
        {
            A.Dispose();
            foreach (var f in new[] { tep, tep + ".bak", tep + ".lock" })
                if (File.Exists(f)) File.Delete(f);
        }
    }

    private sealed class DongHoThu : IDongHo
    {
        public DateTimeOffset BayGio { get; set; } = new(2026, 11, 30, 10, 0, 0, TimeSpan.FromHours(7));
        public DateOnly HomNay => DateOnly.FromDateTime(BayGio.DateTime);
    }
}
