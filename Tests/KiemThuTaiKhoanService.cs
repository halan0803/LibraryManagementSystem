using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Infrastructure.Configuration;
using LibraryManagementSystem.Infrastructure.Gateways;

namespace LibraryManagementSystem.Tests;

// Kiểm thử các bổ sung: mã thẻ dễ đọc, tạo tài khoản độc giả, đổi mật khẩu, khóa sau nhiều lần sai, tìm "đ".
internal static class KiemThuTaiKhoanService
{
    internal static int RunAll()
    {
        var cases = new (string Ten, Action<NghiepVuMuon, PhienLamViec, PhienLamViec> Chay)[]
        {
            ("Cấp thẻ sinh mã thẻ và mã độc giả ngắn (THE0001, DG0001)", MaDeDoc),
            ("Tạo tài khoản cho độc giả mới rồi đăng nhập được", TaoTaiKhoan),
            ("Không tạo trùng tên đăng nhập hoặc tài khoản thứ hai", ChanTrung),
            ("Đổi mật khẩu: sai mật khẩu cũ bị từ chối, đúng thì đăng nhập bằng mật khẩu mới", DoiMatKhau),
            ("Sai mật khẩu 5 lần thì khóa, quản lý mở khóa được", KhoaVaMoKhoa),
            ("Tìm kiếm không dấu khớp cả chữ đ", TimChuD)
        };
        int pass = 0, fail = 0;
        foreach (var (ten, chay) in cases)
        {
            string tep = Path.Combine(Path.GetTempPath(), "thu-vien-tk-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                using var a = TaoHeThong(tep, out var tt, out var ql);
                chay(a, tt, ql);
                Console.WriteLine("PASS: " + ten);
                pass++;
            }
            catch (Exception e)
            {
                Console.WriteLine($"FAIL: {ten} -> {e.Message}");
                fail++;
            }
            finally
            {
                foreach (var f in new[] { tep, tep + ".bak", tep + ".lock", tep + ".tmp" })
                    if (File.Exists(f)) File.Delete(f);
            }
        }
        try { DoiMaTaiKhoanCu(); pass++; }
        catch (Exception e) { Console.WriteLine($"FAIL: Đổi mã tài khoản GUID cũ -> {e.Message}"); fail++; }
        Console.WriteLine($"Kiểm thử TaiKhoanService: {pass} PASS, {fail} FAIL");
        return fail;
    }


    // Dữ liệu cũ có tài khoản mã GUID: mở kho phải đổi sang TK0003, giữ đăng nhập được và có bản sao lưu.
    private static void DoiMaTaiKhoanCu()
    {
        string tep = Path.Combine(Path.GetTempPath(), "thu-vien-doi-ma-" + Guid.NewGuid().ToString("N") + ".json");
        const string guid = "f458e0d6136940a293e5d77425329e3b";
        try
        {
            using (var a = TaoHeThong(tep, out var tt, out _))
            {
                var the = a.The.CapThe(tt, MaMoi(), "SV01", LoaiDocGia.SinhVien, "Sinh viên Một");
                KiemTra(a.TaiKhoan.TaoTaiKhoanDocGia(tt, MaMoi(), the.MaDocGia, "sv01", "MatKhau01") == "TK0003", "tài khoản mới phải là TK0003");
            }
            File.WriteAllText(tep, File.ReadAllText(tep).Replace("\"TK0003\"", $"\"{guid}\"").Replace("\\u0022TK0003\\u0022", $"\\u0022{guid}\\u0022"));
            KiemTra(File.ReadAllText(tep).Contains(guid), "giả lập dữ liệu cũ có mã GUID");
            using (var a = TaoHeThongCo(tep))
            {
                var p = a.TaiKhoan.DangNhap("sv01", "MatKhau01");
                KiemTra(p.MaTaiKhoan == "TK0003", "mã GUID phải đổi thành TK0003");
                KiemTra(a.TaiKhoan.DangNhap("tt", "Demo123!").MaTaiKhoan == "TK0001", "mã ngắn TK01 phải đổi thành TK0001");
            }
            KiemTra(!File.ReadAllText(tep).Contains(guid), "không còn sót mã GUID");
            KiemTra(Directory.GetFiles(Path.GetDirectoryName(tep)!, Path.GetFileName(tep) + ".truoc-doi-ma-tk-*.bak").Length == 1, "có bản sao lưu trước khi đổi");
            Console.WriteLine("PASS: Đổi mã tài khoản GUID cũ sang TK0003, đăng nhập vẫn được");
        }
        finally
        {
            foreach (var f in Directory.GetFiles(Path.GetDirectoryName(tep)!, Path.GetFileName(tep) + "*")) File.Delete(f);
        }
    }

    private static NghiepVuMuon TaoHeThongCo(string tep) =>
        new(tep, new CauHinhThuVien(), new DongHoThu(), new DonViTruongGiaLap(Array.Empty<ThongTinTruong>()));

    private static NghiepVuMuon TaoHeThong(string tep, out PhienLamViec tt, out PhienLamViec ql)
    {
        var truong = new DonViTruongGiaLap(new[]
        {
            new ThongTinTruong("SV01", "Sinh viên Một", LoaiDocGia.SinhVien, true),
            new ThongTinTruong("SV02", "Sinh viên Hai", LoaiDocGia.SinhVien, true)
        });
        var a = new NghiepVuMuon(tep, new CauHinhThuVien(), new DongHoThu(), truong);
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
        catch { tx.Rollback(); a.Dispose(); throw; }
        tt = a.TaiKhoan.DangNhap("tt", "Demo123!");
        ql = a.TaiKhoan.DangNhap("ql", "Demo123!");
        return a;
    }

    private static void MaDeDoc(NghiepVuMuon a, PhienLamViec tt, PhienLamViec ql)
    {
        var t1 = a.The.CapThe(tt, MaMoi(), "SV01", LoaiDocGia.SinhVien, "Sinh viên Một");
        var t2 = a.The.CapThe(tt, MaMoi(), "SV02", LoaiDocGia.SinhVien, "Sinh viên Hai");
        KiemTra(t1.MaThe == "THE0001" && t2.MaThe == "THE0002", "mã thẻ phải là THE0001, THE0002");
        KiemTra(t1.MaDocGia == "DG0001" && t2.MaDocGia == "DG0002", "mã độc giả phải là DG0001, DG0002");
        var moi = a.The.CapLaiThe(tt, MaMoi(), t1.MaDocGia, t1.MaThe, "Mất thẻ");
        KiemTra(moi.MaThe == "THE0003", "cấp lại thẻ phải sinh THE0003");
    }

    private static void TaoTaiKhoan(NghiepVuMuon a, PhienLamViec tt, PhienLamViec ql)
    {
        var the = a.The.CapThe(tt, MaMoi(), "SV01", LoaiDocGia.SinhVien, "Sinh viên Một");
        KiemTra(a.TaiKhoan.TaoTaiKhoanDocGia(tt, MaMoi(), the.MaDocGia, "sv01", "MatKhau01") == "TK0003", "mã tài khoản mới phải là TK0003");
        var p = a.TaiKhoan.DangNhap("sv01", "MatKhau01");
        KiemTra(p.VaiTro == VaiTro.DocGia && p.MaDocGia == the.MaDocGia, "đăng nhập vai trò độc giả");
        KiemTra(a.TraCuuThongKe.XemNghiaVu(p).MaDocGia == the.MaDocGia, "độc giả xem được nghĩa vụ của mình");
        KiemTra(a.TaiKhoan.DanhSach(ql).Any(x => x.TenDangNhap == "sv01"), "quản lý thấy tài khoản mới");
    }

    private static void ChanTrung(NghiepVuMuon a, PhienLamViec tt, PhienLamViec ql)
    {
        var t1 = a.The.CapThe(tt, MaMoi(), "SV01", LoaiDocGia.SinhVien, "Sinh viên Một");
        var t2 = a.The.CapThe(tt, MaMoi(), "SV02", LoaiDocGia.SinhVien, "Sinh viên Hai");
        a.TaiKhoan.TaoTaiKhoanDocGia(tt, MaMoi(), t1.MaDocGia, "sv01", "MatKhau01");
        KiemTra(Loi(() => a.TaiKhoan.TaoTaiKhoanDocGia(tt, MaMoi(), t2.MaDocGia, "SV01", "MatKhau01")) == "TEN_TRUNG", "chặn trùng tên đăng nhập");
        KiemTra(Loi(() => a.TaiKhoan.TaoTaiKhoanDocGia(tt, MaMoi(), t1.MaDocGia, "khac", "MatKhau01")) == "DA_CO_TAI_KHOAN", "chặn tài khoản thứ hai");
        KiemTra(Loi(() => a.TaiKhoan.TaoTaiKhoanDocGia(tt, MaMoi(), t2.MaDocGia, "sv02", "ngan")) == "MAT_KHAU", "chặn mật khẩu ngắn");
    }

    private static void DoiMatKhau(NghiepVuMuon a, PhienLamViec tt, PhienLamViec ql)
    {
        KiemTra(Loi(() => a.TaiKhoan.DoiMatKhau(tt, MaMoi(), "SaiRoi123", "MoiMoi123")) == "MAT_KHAU_CU", "từ chối mật khẩu cũ sai");
        a.TaiKhoan.DoiMatKhau(tt, MaMoi(), "Demo123!", "MoiMoi123");
        KiemTra(Loi(() => a.TaiKhoan.DangNhap("tt", "Demo123!")) == "DANG_NHAP", "mật khẩu cũ không còn dùng được");
        KiemTra(a.TaiKhoan.DangNhap("tt", "MoiMoi123").VaiTro == VaiTro.ThuThu, "đăng nhập bằng mật khẩu mới");
    }

    private static void KhoaVaMoKhoa(NghiepVuMuon a, PhienLamViec tt, PhienLamViec ql)
    {
        for (int i = 1; i < TaiKhoanService.SoLanSaiToiDa; i++)
            KiemTra(Loi(() => a.TaiKhoan.DangNhap("tt", "Sai" + i + "xxxxx")) == "DANG_NHAP", "lần sai " + i);
        // Lần sai thứ 5 khóa tài khoản nhưng vẫn chỉ báo câu chung, không lộ việc tài khoản tồn tại.
        KiemTra(Loi(() => a.TaiKhoan.DangNhap("tt", "SaiCuoixxxx")) == "DANG_NHAP", "lần sai thứ 5 vẫn báo câu chung");
        KiemTra(Loi(() => a.TaiKhoan.DangNhap("tt", "SaiTiepxxxx")) == "DANG_NHAP", "sai mật khẩu khi đang khóa vẫn báo câu chung");
        KiemTra(Loi(() => a.TaiKhoan.DangNhap("tt", "Demo123!")) == "TAI_KHOAN_KHOA", "đúng mật khẩu thì mới biết đang bị khóa");
        a.TaiKhoan.MoKhoa(ql, MaMoi(), "TK01");
        KiemTra(a.TaiKhoan.DangNhap("tt", "Demo123!").VaiTro == VaiTro.ThuThu, "mở khóa xong đăng nhập lại được");
        KiemTra(ThongBao(() => a.TaiKhoan.DangNhap("khongtontai", "Saixxxxx")) == ThongBao(() => a.TaiKhoan.DangNhap("tt", "Saixxxxx")),
            "tên không tồn tại và sai mật khẩu nhận cùng một thông báo");
    }

    private static void TimChuD(NghiepVuMuon a, PhienLamViec tt, PhienLamViec ql)
    {
        a.Sach.LuuTacGia(tt, MaMoi(), "TG", "Đỗ Đức Định");
        a.Sach.LuuTheLoai(tt, MaMoi(), "TL", "Tin học");
        a.Sach.ThemDauSach(tt, MaMoi(), "DS", "Lập trình đồ họa", "1", "Tiếng Việt", ["TG"], "TL");
        KiemTra(a.TraCuuThongKe.TraCuu(tt, "do hoa").Count == 1, "\"do hoa\" khớp \"đồ họa\"");
        KiemTra(a.TraCuuThongKe.TraCuu(tt, "duc dinh").Count == 1, "\"duc dinh\" khớp tên tác giả");
    }

    private static string? ThongBao(Action hanhDong)
    {
        try { hanhDong(); return null; }
        catch (NghiepVuException e) { return e.Message; }
    }

    private static string? Loi(Action hanhDong)
    {
        try { hanhDong(); return null; }
        catch (NghiepVuException e) { return e.MaLoi; }
    }

    private static void KiemTra(bool dieuKien, string ten)
    {
        if (!dieuKien) throw new InvalidOperationException(ten);
    }

    private sealed class DongHoThu : IDongHo
    {
        public DateTimeOffset BayGio { get; } = new(2026, 11, 30, 10, 0, 0, TimeSpan.FromHours(7));
    }
}
