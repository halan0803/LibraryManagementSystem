using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Infrastructure.Configuration;
using LibraryManagementSystem.Infrastructure.Gateways;

namespace LibraryManagementSystem.Tests;

internal static class KiemThuTichHop
{
    internal static int RunAll()
    {
        string tep = Path.Combine(Path.GetTempPath(), "thu-vien-tich-hop-" + Guid.NewGuid().ToString("N") + ".json");
        var dongHo = new DongHoThu();
        var truong = new DonViTruongGiaLap(new[]
        {
            new ThongTinTruong("SV01", "Sinh viên Một", LoaiDocGia.SinhVien, true),
            new ThongTinTruong("SV02", "Sinh viên Hai", LoaiDocGia.SinhVien, true)
        });
        try
        {
            string maDocGia;
            using (var a = new NghiepVuMuon(tep, new CauHinhThuVien(), dongHo, truong))
            {
                var tx = a.GiaoDich;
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

                var tt = a.TaiKhoan.DangNhap("tt", "Demo123!");
                var ql = a.TaiKhoan.DangNhap("ql", "Demo123!");
                var t1 = a.The.CapThe(tt, MaMoi(), "SV01", LoaiDocGia.SinhVien, "Sinh viên Một");
                var t2 = a.The.CapThe(tt, MaMoi(), "SV02", LoaiDocGia.SinhVien, "Sinh viên Hai");
                maDocGia = t1.MaDocGia;
                KiemTra(a.The.DanhSach(tt).Count == 2, "UC01: cấp thẻ");

                a.Sach.LuuTacGia(tt, MaMoi(), "TG", "Tác giả");
                a.Sach.LuuTheLoai(tt, MaMoi(), "TL", "Tin học");
                a.Sach.LuuKe(tt, MaMoi(), "KE", "A", "1", "1");
                a.Sach.ThemDauSach(tt, MaMoi(), "DS", "OOP", "1", "Tiếng Việt", ["TG"], "TL", gia: 100000m);
                a.Sach.NhapCuon(tt, MaMoi(), "C1", "DS", 100000m, TinhTrangSach.Tot, "KE");
                a.Sach.NhapCuon(tt, MaMoi(), "C2", "DS", 100000m, TinhTrangSach.Tot, "KE");
                KiemTra(a.Sach.DanhSachCuon(tt).Count == 2, "UC11: danh mục");

                CuonMuon Chon(string ma) => new(ma, a.KhoSach.TimCuon(tt, ma)!.PhienBanDuLieu);
                var pm = a.MuonTra.LapPhieuMuon(tt, MaMoi(), t1.MaThe, [Chon("C1"), Chon("C2")]);
                var han = a.GiaHan.GiaHan(tt, MaMoi(), pm.MaDong[0], 3);
                KiemTra(han == a.Lich.CongNgayMoCua(pm.HanTra, 3), "UC03–04: mượn và gia hạn");

                var dk = a.HangCho.DangKyCho(tt, MaMoi(), t2.MaDocGia, "C1");
                KiemTra(dk.ConHieuLuc(), "UC06: đăng ký chờ");
                var tra = a.MuonTra.TraTungCuon(tt, MaMoi(), pm.MaDong[0], "C1", Chon("C1").PhienBan,
                    dongHo.HomNay, TinhTrangSach.Tot);
                KiemTra(tra.TienPhat == 0 && a.KhoSach.TimCuon(tt, "C1")!.TrangThaiLuuThong == TrangThaiCuonSach.DangGiuCho,
                    "UC05–07: trả sách và cấp quyền giữ chỗ");

                var sc = a.SuCo.BaoMat(tt, MaMoi(), pm.MaDong[1], "Biên bản kiểm thử");
                var maKhoan = a.SuCo.ChotBoiThuong(tt, MaMoi(), sc, "Giá bìa")!;
                var phieuThu = a.ThanhToan.XacNhanThu(tt, MaMoi(), [new TienThu(maKhoan, 100000m)], "Kiểm thử thu đủ");
                KiemTra(phieuThu.TongTien == 100000m, "UC08: bồi thường và thanh toán");

                var nghiaVu = a.HoSo.XacNhanNghiaVu(ql, MaMoi(), maDocGia, "Đã hoàn tất");
                KiemTra(nghiaVu.DaHoanTat, "UC10: xác nhận nghĩa vụ");
                a.HoSo.DongHoSo(ql, MaMoi(), maDocGia, "Kết thúc sử dụng");

                var baoCao = a.TraCuuThongKe.ThongKe(ql, dongHo.HomNay, dongHo.HomNay);
                KiemTra(baoCao.TongThucThu == 100000m && baoCao.TongPhaiThu == 0, "UC12: thống kê");
                KiemTra(a.TraCuuThongKe.TraCuu(ql, "OOP").Count == 1, "UC12: tra cứu");
                KiemTra(a.ThongBao.DanhSach(tt).Any(x => x.NguoiNhan == t2.MaDocGia), "Observer: thông báo quyền nhận");
            }
            // Mở lại kho để kiểm tra dữ liệu tích hợp đã thực sự được ghi.
            using (var a = new NghiepVuMuon(tep, new CauHinhThuVien(), dongHo, truong))
            {
                var ql = a.TaiKhoan.DangNhap("ql", "Demo123!");
                KiemTra(a.HoSo.DanhSach(ql).Single(x => x.MaDocGia == maDocGia).TinhTrangQuyen == TrangThaiDocGia.DaDong,
                    "JSON: trạng thái hồ sơ sau khi mở lại");
                KiemTra(a.TraCuuThongKe.ThongKe(ql, dongHo.HomNay, dongHo.HomNay).TongThucThu == 100000m,
                    "JSON: tiền thực thu sau khi mở lại");
            }
            Console.WriteLine("[PASS] Tích hợp 8 nhóm chức năng, thông báo và lưu/đọc JSON.");
            return 0;
        }
        catch (Exception e)
        {
            Console.WriteLine("[FAIL] Tích hợp: " + e.Message);
            return 1;
        }
        finally
        {
            foreach (string file in new[] { tep, tep + ".bak", tep + ".lock" })
                if (File.Exists(file)) File.Delete(file);
        }
    }

    private static void KiemTra(bool dieuKien, string ten)
    {
        if (!dieuKien) throw new InvalidOperationException(ten);
    }

    private sealed class DongHoThu : IDongHo
    {
        public DateTimeOffset BayGio { get; } = new(2026, 11, 30, 10, 0, 0, TimeSpan.FromHours(7));
        public DateOnly HomNay => DateOnly.FromDateTime(BayGio.DateTime);
    }
}