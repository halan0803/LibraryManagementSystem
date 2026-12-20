using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.ValueObjects;
using LibraryManagementSystem.Infrastructure.Configuration;
using LibraryManagementSystem.Infrastructure.Gateways;

namespace LibraryManagementSystem.Tests;

internal static class KiemThuTraCuuThongKeService
{
    internal static int RunAll()
    {
        var cacCa = new (string Ten, Action<DuLieuKiemThu> Ca)[]
        {
            ("Tìm sách theo tên, tác giả và mã", TimSach),
            ("Lọc thể loại, vị trí kệ và cuốn có thể mượn", LocKhaDung),
            ("Độc giả xem lịch sử và nghĩa vụ của mình khi thẻ hết hạn", XemNghiaVu),
            ("Quyền xem nghĩa vụ và sự cố theo vai trò", KiemTraQuyen),
            ("Thống kê đúng kỳ, phân biệt phạt dự kiến, phải thu và thực thu", ThongKe),
            ("Kiểm tra bộ lọc và trả kết quả rỗng khi không có dữ liệu", KiemTraBoLoc),
            ("Danh sách lượt đang mượn kèm tên sách, độc giả và lọc theo quyền", DanhSachDangMuon),
            ("Tra cứu và báo cáo chỉ đọc kho dữ liệu", ChiDocDuLieu)
        };

        int soCaLoi = 0;
        foreach (var (ten, ca) in cacCa)
        {
            try
            {
                using var f = new DuLieuKiemThu();
                ca(f);
                Console.WriteLine($"PASS: UC12 {ten}");
            }
            catch (Exception loi)
            {
                soCaLoi++;
                Console.WriteLine($"FAIL: UC12 {ten} — {loi.Message}");
            }
        }

        Console.WriteLine($"Kiểm thử TraCuuThongKeService: {cacCa.Length - soCaLoi} PASS, {soCaLoi} FAIL");
        return soCaLoi;
    }

    private static void TimSach(DuLieuKiemThu f)
    {
        Bang("DS1", f.TraCuu.TraCuu(f.DocGia, "  CO SO DU LIEU  ").Single().MaDauSach);
        Bang("DS1", f.TraCuu.TraCuu(f.DocGia, "NGUYEN MINH AN").Single().MaDauSach);
        Bang("DS2", f.TraCuu.TraCuu(f.DocGia, "ds2").Single().MaDauSach);

        var cuon = f.TraCuu.TraCuu(f.DocGia, "c3").Single().Cuon.Single();
        Bang("C3", cuon.MaCuon);
        Bang(TrangThaiCuonSach.DangGiuCho, cuon.TrangThai);
        Bang(false, cuon.SanSang);
    }

    private static void LocKhaDung(DuLieuKiemThu f)
    {
        var dau = f.TraCuu.TraCuu(f.DocGia, maTheLoai: " TL1 ", chiSanSang: true).Single();
        Bang("DS1", dau.MaDauSach);
        var cuon = dau.Cuon.Single();
        Bang("C1", cuon.MaCuon);
        Bang("KE1", cuon.MaKe);
        Bang("A / tầng 1 / dãy 2", cuon.ViTri);
    }

    private static void XemNghiaVu(DuLieuKiemThu f)
    {
        var hoSo = f.TraCuu.XemNghiaVu(f.DocGia);
        Bang("DG1", hoSo.MaDocGia);
        Bang(false, hoSo.The.Single().ConHieuLuc(f.Ngay));
        Bang(2, hoSo.LichSuMuon.Length);
        Bang(new DateOnly(2026, 11, 26), hoSo.LichSuMuon.Single(x => x.MaDong == "DM1").HanTra);
        Bang("DK1", hoSo.HangCho.Single().MaDangKy);
        Bang(8_000m, hoSo.KhoanThu.Single().SoTienConNo());
    }

    private static void KiemTraQuyen(DuLieuKiemThu f)
    {
        TuChoi("CHU_HO_SO", () => f.TraCuu.XemNghiaVu(f.DocGia, "DG2"));
        TuChoi("QUYEN", () => f.TraCuu.XemSuCo(f.DocGia, "DG1"));
        TuChoi("QUYEN", () => f.TraCuu.ThongKe(f.DocGia, f.Ngay, f.Ngay));

        Bang("DG2", f.TraCuu.XemNghiaVu(f.ThuThu, "DG2").MaDocGia);
        Bang("SC1", f.TraCuu.XemSuCo(f.QuanLy, "DG1").Single().MaSuCo);
        Bang(0, f.TraCuu.XemSuCo(f.ThuThu, "DG2").Count);
    }

    private static void ThongKe(DuLieuKiemThu f)
    {
        var tuNgay = new DateOnly(2026, 11, 10);
        var baoCao = f.TraCuu.ThongKe(f.ThuThu, tuNgay, f.Ngay);

        Bang("DM1,DM2", string.Join(",", baoCao.DangMuon.Select(x => x.MaDong).Order()));
        var quaHan = baoCao.QuaHan.Single();
        Bang("DM1", quaHan.MaDong);
        Bang(10_000m, quaHan.PhatDuKien);
        Bang("KT1", baoCao.ChuaThu.Single().MaKhoan);
        Bang(8_000m, baoCao.TongPhaiThu);
        Bang("PT2", baoCao.PhieuDaThu.Single().MaPhieuThu);
        Bang(7_000m, baoCao.TongThucThu);

        var ngayTruocThu = f.TraCuu.ThongKe(f.QuanLy, tuNgay, f.Ngay.AddDays(-1));
        Bang(0m, ngayTruocThu.TongThucThu);
    }

    private static void KiemTraBoLoc(DuLieuKiemThu f)
    {
        TuChoi("DU_LIEU", () => f.TraCuu.TraCuu(f.DocGia, maTheLoai: " "));
        TuChoi("KHONG_TIM_THAY", () => f.TraCuu.TraCuu(f.DocGia, maTheLoai: "TL-KHONG-CO"));
        TuChoi("KHOANG_NGAY", () => f.TraCuu.ThongKe(f.QuanLy, f.Ngay.AddDays(1), f.Ngay));

        Bang(0, f.TraCuu.TraCuu(f.DocGia, "không-tồn-tại").Count);
        var baoCao = f.TraCuu.ThongKe(f.QuanLy, f.Ngay.AddMonths(-2), f.Ngay.AddMonths(-2));
        Bang(0, baoCao.DangMuon.Length + baoCao.QuaHan.Length + baoCao.ChuaThu.Length + baoCao.PhieuDaThu.Length);
        Bang(0m, baoCao.TongPhaiThu);
        Bang(0m, baoCao.TongThucThu);
    }

    private static void DanhSachDangMuon(DuLieuKiemThu f)
    {
        var tatCa = f.TraCuu.DanhSachDangMuon(f.ThuThu);
        Bang(string.Join(",", f.TraCuu.ThongKe(f.ThuThu, DateOnly.MinValue, f.Ngay).DangMuon
            .Where(x => x.TrangThai == TrangThaiMuon.DangMuon).Select(x => x.MaDong).Order()),
            string.Join(",", tatCa.Select(x => x.MaDong).Order()));
        Bang(true, tatCa.Count > 0 && tatCa.All(x => x.TenSach.Length > 0 && x.HoTen.Length > 0 && x.MaTruong.Length > 0));
        Bang(true, tatCa.Zip(tatCa.Skip(1)).All(x => x.First.HanTra <= x.Second.HanTra));
        var dm1 = tatCa.SingleOrDefault(x => x.MaDong == "DM1");
        if (dm1 != null) Bang(true, dm1.SoNgayQuaHan > 0);

        var cuaToi = f.TraCuu.DanhSachDangMuon(f.DocGia);
        Bang(true, cuaToi.All(x => x.MaDocGia == "DG1"));
        Bang(tatCa.Count(x => x.MaDocGia == "DG1"), cuaToi.Count);
    }

    private static void ChiDocDuLieu(DuLieuKiemThu f)
    {
        var banDau = f.DocFileDuLieu();

        f.TraCuu.TraCuu(f.DocGia);
        f.TraCuu.XemNghiaVu(f.DocGia);
        f.TraCuu.XemSuCo(f.QuanLy, "DG1");
        f.TraCuu.DanhSachDangMuon(f.ThuThu);
        f.TraCuu.ThongKe(f.ThuThu, f.Ngay.AddDays(-20), f.Ngay);

        Bang(true, banDau.SequenceEqual(f.DocFileDuLieu()));
    }

    private static void Bang<T>(T mongDoi, T thucTe)
    {
        if (!EqualityComparer<T>.Default.Equals(mongDoi, thucTe))
            throw new InvalidOperationException($"Mong đợi {mongDoi}, thực tế {thucTe}.");
    }

    private static void TuChoi(string maLoi, Action thaoTac)
    {
        try
        {
            thaoTac();
        }
        catch (NghiepVuException loi) when (loi.MaLoi == maLoi)
        {
            return;
        }

        throw new InvalidOperationException($"Cần từ chối với mã lỗi {maLoi}.");
    }

    private sealed class DuLieuKiemThu : IDisposable
    {
        private const string MatKhau = "MatKhauTest01!";
        private readonly string tep = Path.Combine(AppContext.BaseDirectory, $"kiem-thu-uc12-{MaMoi()}.json");
        private readonly NghiepVuMuon app;

        internal DateOnly Ngay { get; } = new(2026, 11, 30);
        internal TraCuuThongKeService TraCuu => app.TraCuuThongKe;
        internal PhienLamViec DocGia { get; }
        internal PhienLamViec ThuThu { get; }
        internal PhienLamViec QuanLy { get; }

        internal DuLieuKiemThu()
        {
            var cauHinh = new CauHinhThuVien { NgayNghiDacBiet = [new DateOnly(2026, 11, 27)] };
            var dongHo = new DongHoKiemThu();
            app = new NghiepVuMuon(tep, cauHinh, dongHo, new DonViTruongGiaLap([]));
            var tx = app.GiaoDich;

            try
            {
                tx.BatDau();
                tx.Kho<NhanVien>().Luu(new("NV1", "Thủ thư", VaiTro.ThuThu));
                tx.Kho<TaiKhoan>().Luu(new("TT", "thuthu", MatKhau, VaiTro.ThuThu, maNhanVien: "NV1"));
                tx.Kho<NhanVien>().Luu(new("NV2", "Quản lý", VaiTro.QuanLy));
                tx.Kho<TaiKhoan>().Luu(new("QL", "quanly", MatKhau, VaiTro.QuanLy, maNhanVien: "NV2"));

                tx.Kho<DocGia>().Luu(new SinhVien("DG1", "SV1", "Sinh viên 1"));
                tx.Kho<DocGia>().Luu(new SinhVien("DG2", "SV2", "Sinh viên 2"));
                tx.Kho<TaiKhoan>().Luu(new("TK1", "docgia1", MatKhau, VaiTro.DocGia, maDocGia: "DG1"));
                tx.Kho<TheThuVien>().Luu(new("THE1", "DG1", Ngay.AddMonths(-7)));

                GhiDanhMuc(tx);
                GhiGiaoDich(tx, dongHo.BayGio);
                tx.Commit();

                DocGia = app.TaiKhoan.DangNhap("docgia1", MatKhau);
                ThuThu = app.TaiKhoan.DangNhap("thuthu", MatKhau);
                QuanLy = app.TaiKhoan.DangNhap("quanly", MatKhau);
            }
            catch
            {
                tx.Rollback();
                Dispose();
                throw;
            }
        }

        private static void GhiDanhMuc(ITransactionManager tx)
        {
            tx.Kho<TacGia>().Luu(new("TG1", "Nguyễn Minh An"));
            tx.Kho<TacGia>().Luu(new("TG2", "Trần Bình"));
            tx.Kho<TheLoai>().Luu(new("TL1", "Công nghệ"));
            tx.Kho<TheLoai>().Luu(new("TL2", "Kỹ năng"));
            tx.Kho<DauSach>().Luu(new("DS1", "Cơ sở dữ liệu", "1", "Tiếng Việt", ["TG1"], "TL1"));
            tx.Kho<DauSach>().Luu(new("DS2", "Kỹ năng học tập", "1", "Tiếng Việt", ["TG2"], "TL2"));
            tx.Kho<KeSach>().Luu(new("KE1", new ViTriKe("A", "1", "2")));

            var cuonSanSang = new CuonSach("C1", "DS1");
            cuonSanSang.ChuyenKe("KE1", null);
            tx.Kho<CuonSach>().Luu(cuonSanSang);

            var cuonQuaHan = new CuonSach("C2", "DS1");
            cuonQuaHan.DanhDauMuon();
            tx.Kho<CuonSach>().Luu(cuonQuaHan);

            var cuonGiuCho = new CuonSach("C3", "DS1");
            cuonGiuCho.ChuyenTrangThai(TrangThaiCuonSach.DangGiuCho);
            tx.Kho<CuonSach>().Luu(cuonGiuCho);

            var cuonTrongHan = new CuonSach("C4", "DS2");
            cuonTrongHan.DanhDauMuon();
            tx.Kho<CuonSach>().Luu(cuonTrongHan);

            tx.Kho<CuonSach>().Luu(new("C5", "DS1", tinhTrang: TinhTrangSach.HuNang));
            tx.Kho<CuonSach>().Luu(new("C6", "DS2"));
        }

        private void GhiGiaoDich(ITransactionManager tx, DateTimeOffset bayGio)
        {
            var dauKy = new DateOnly(2026, 11, 10);
            var hanTra = new DateOnly(2026, 11, 26);
            var ngayMuonCu = new DateOnly(2026, 11, 1);
            var ngayNhanCu = new DateOnly(2026, 11, 8);
            var ngayNhanHong = new DateOnly(2026, 11, 28);

            tx.Kho<PhieuMuon>().Luu(new("PM1", "DG1", dauKy, "NV1", "MUON1"));
            tx.Kho<PhieuMuon>().Luu(new("PM2", "DG2", Ngay.AddDays(-1), "NV1", "MUON2"));
            tx.Kho<PhieuMuon>().Luu(new("PM3", "DG2", ngayMuonCu, "NV1", "MUON3"));
            tx.Kho<ChiTietMuon>().Luu(new("DM1", "PM1", "C2", dauKy, hanTra, LoaiDocGia.SinhVien));
            tx.Kho<ChiTietMuon>().Luu(new("DM2", "PM2", "C4", Ngay.AddDays(-1), Ngay.AddDays(10), LoaiDocGia.SinhVien));

            var dongHong = new ChiTietMuon("DM3", "PM1", "C5", dauKy, hanTra, LoaiDocGia.SinhVien);
            dongHong.NhanTra(ngayNhanHong, TinhTrangSach.HuNang.ToString());
            tx.Kho<ChiTietMuon>().Luu(dongHong);
            tx.Kho<BienBanSuCo>().Luu(new("SC1", "DM3", LoaiSuCo.Hong, ngayNhanHong,
                "Ảnh tình trạng khi trả", TinhTrangSach.HuNang));
            tx.Kho<DangKyCho>().Luu(new("DK1", "DG1", "C3", 1, bayGio.AddDays(-1)));

            var dongCu = new ChiTietMuon("DM4", "PM3", "C6", ngayMuonCu,
                ngayMuonCu.AddDays(4), LoaiDocGia.SinhVien);
            dongCu.NhanTra(ngayNhanCu, TinhTrangSach.Tot.ToString());
            dongCu.KetThucNghiaVu(Ngay);
            tx.Kho<ChiTietMuon>().Luu(dongCu);

            var choDoiSoat = new KhoanThu("KT1", "DG1", "DM3", 8_000m);
            choDoiSoat.ChoDoiSoatTienNhan();
            tx.Kho<KhoanThu>().Luu(choDoiSoat);
            tx.Kho<PhieuThu>().Luu(TaoPhieuThu("PT1", choDoiSoat, Ngay, TrangThaiPhieuThu.ChoXacNhan));

            var daThu = new KhoanThu("KT2", "DG2", "DM4", 7_000m);
            daThu.XacNhanThuDu(7_000m);
            tx.Kho<KhoanThu>().Luu(daThu);
            tx.Kho<PhieuThu>().Luu(TaoPhieuThu("PT2", daThu, Ngay, TrangThaiPhieuThu.DaXacNhan));

            var daThuTruocKy = new KhoanThu("KT3", "DG2", "DM4", 3_000m, loai: LoaiKhoanThu.BoiThuong);
            daThuTruocKy.XacNhanThuDu(3_000m);
            tx.Kho<KhoanThu>().Luu(daThuTruocKy);
            tx.Kho<PhieuThu>().Luu(TaoPhieuThu("PT3", daThuTruocKy, ngayNhanCu, TrangThaiPhieuThu.DaXacNhan));
        }

        private static PhieuThu TaoPhieuThu(string ma, KhoanThu khoan, DateOnly ngay, TrangThaiPhieuThu trangThai) =>
            new(ma, khoan.MaDocGia, "NV1", ngay, "Chứng từ kiểm thử",
                [new ChiTietThu { MaDongThu = $"{ma}-1", MaKhoan = khoan.MaKhoan, MaPhieuThu = ma, SoTien = khoan.SoTienChot }],
                trangThai);

        internal byte[] DocFileDuLieu() => File.ReadAllBytes(tep);

        public void Dispose()
        {
            app.Dispose();
            File.Delete(tep);
            File.Delete(tep + ".bak");
            File.Delete(tep + ".lock");
        }
    }

    private sealed class DongHoKiemThu : IDongHo
    {
        public DateTimeOffset BayGio { get; } = new(2026, 11, 30, 10, 0, 0, TimeSpan.FromHours(7));
    }
}
