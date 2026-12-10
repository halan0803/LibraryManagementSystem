using LibraryManagementSystem.Domain.ValueObjects;
using LibraryManagementSystem.Infrastructure.Gateways;

namespace LibraryManagementSystem;

public static class KhoiTaoDemo
{
    public static NghiepVuMuon Mo(AppBootstrapper boot, string duongDan)
    {
        var truong = new DonViTruongGiaLap(new[]
        {
            new ThongTinTruong("SV01", "Nguyễn Văn An", LoaiDocGia.SinhVien, true),
            new ThongTinTruong("GV01", "Trần Minh Anh", LoaiDocGia.GiangVien, true),
            new ThongTinTruong("SV02", "Lê Văn Bình", LoaiDocGia.SinhVien, true),
            new ThongTinTruong("SV03", "Phạm Minh Hà", LoaiDocGia.SinhVien, true)
        });

        bool khoMoi = !File.Exists(duongDan) && !File.Exists(duongDan + ".bak");
        var app = new NghiepVuMuon(duongDan, boot.CauHinh, boot.DongHo, truong);

        try
        {
            if (khoMoi)
                TaoDuLieuMau(app, boot.DongHo.HomNay);

            return app;
        }
        catch
        {
            app.Dispose();
            throw;
        }
    }

    static void TaoDuLieuMau(NghiepVuMuon a, DateOnly ngay)
    {
        var tx = a.GiaoDich;
        tx.BatDau();
        try
        {
            tx.Kho<NhanVien>().Luu(new NhanVien("NV01", "Thủ thư mẫu", VaiTro.ThuThu));
            tx.Kho<NhanVien>().Luu(new NhanVien("NV02", "Quản lý mẫu", VaiTro.QuanLy));
            tx.Kho<TaiKhoan>().Luu(new TaiKhoan("TKTT", "thuthu", "Demo123!", VaiTro.ThuThu, maNhanVien: "NV01"));
            tx.Kho<TaiKhoan>().Luu(new TaiKhoan("TKQL", "quanly", "Demo123!", VaiTro.QuanLy, maNhanVien: "NV02"));
            tx.Kho<DocGia>().Luu(new SinhVien("DG01", "SV01", "Nguyễn Văn An"));
            tx.Kho<DocGia>().Luu(new GiangVien("DG02", "GV01", "Trần Minh Anh"));
            tx.Kho<TheThuVien>().Luu(new TheThuVien("THE01", "DG01", ngay));
            tx.Kho<TheThuVien>().Luu(new TheThuVien("THE02", "DG02", ngay));
            tx.Kho<TaiKhoan>().Luu(new TaiKhoan("TK01", "sv01", "Demo123!", VaiTro.DocGia, maDocGia: "DG01"));
            tx.Kho<TaiKhoan>().Luu(new TaiKhoan("TK02", "gv01", "Demo123!", VaiTro.DocGia, maDocGia: "DG02"));
            tx.Kho<TacGia>().Luu(new TacGia("TG01", "Tác giả mẫu"));
            tx.Kho<TheLoai>().Luu(new TheLoai("TL01", "Tin học"));
            tx.Kho<KeSach>().Luu(new KeSach("KE01", new ViTriKe("A", "1", "1")));
            tx.Kho<DauSach>().Luu(new DauSach("DS01", "Lập trình hướng đối tượng", "1", "Tiếng Việt", new[] { "TG01" }, "TL01", giaBia: 100000));
            for (int i = 1; i <= 5; i++)
            {
                var cuon = new CuonSach($"C{i:00}", "DS01", 100000);
                cuon.ChuyenKe("KE01", null);
                tx.Kho<CuonSach>().Luu(cuon);
            }
            tx.Commit();
        }
        catch { tx.Rollback(); throw; }
    }
}