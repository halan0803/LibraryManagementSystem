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
            new ThongTinTruong("SV03", "Phạm Minh Hà", LoaiDocGia.SinhVien, true),
            new ThongTinTruong("SV04", "Đỗ Thu Trang", LoaiDocGia.SinhVien, true),
            new ThongTinTruong("SV05", "Hoàng Đức Minh", LoaiDocGia.SinhVien, true),
            new ThongTinTruong("SV06", "Vũ Ngọc Lan", LoaiDocGia.SinhVien, true),
            new ThongTinTruong("SV07", "Bùi Quang Huy", LoaiDocGia.SinhVien, true),
            new ThongTinTruong("SV08", "Đặng Thảo Vy", LoaiDocGia.SinhVien, true),
            new ThongTinTruong("SV09", "Ngô Gia Bảo", LoaiDocGia.SinhVien, true),
            new ThongTinTruong("SV10", "Trịnh Hải Yến", LoaiDocGia.SinhVien, true),
            new ThongTinTruong("SV99", "Lý Văn Nghỉ", LoaiDocGia.SinhVien, false),
            new ThongTinTruong("GV02", "Phan Thị Hồng", LoaiDocGia.GiangVien, true),
            new ThongTinTruong("GV03", "Đinh Công Sơn", LoaiDocGia.GiangVien, true)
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
            tx.Kho<DocGia>().Luu(new SinhVien("DG0001", "SV01", "Nguyễn Văn An"));
            tx.Kho<DocGia>().Luu(new GiangVien("DG0002", "GV01", "Trần Minh Anh"));
            tx.Kho<TheThuVien>().Luu(new TheThuVien("THE0001", "DG0001", ngay));
            tx.Kho<TheThuVien>().Luu(new TheThuVien("THE0002", "DG0002", ngay));
            tx.Kho<TaiKhoan>().Luu(new TaiKhoan("TK0001", "sv01", "Demo123!", VaiTro.DocGia, maDocGia: "DG0001"));
            tx.Kho<TaiKhoan>().Luu(new TaiKhoan("TK0002", "gv01", "Demo123!", VaiTro.DocGia, maDocGia: "DG0002"));
            foreach (var (ma, ten) in new[] {
                ("TG01", "Tác giả mẫu"), ("TG02", "Robert C. Martin"), ("TG03", "Erich Gamma"),
                ("TG04", "Martin Fowler"), ("TG05", "Nguyễn Văn Ba"), ("TG06", "Andrew S. Tanenbaum"),
                ("TG07", "Thomas H. Cormen"), ("TG08", "Nguyễn Nhật Ánh") })
                tx.Kho<TacGia>().Luu(new TacGia(ma, ten));
            foreach (var (ma, ten) in new[] {
                ("TL01", "Tin học"), ("TL02", "Kỹ thuật phần mềm"), ("TL03", "Toán học"), ("TL04", "Văn học") })
                tx.Kho<TheLoai>().Luu(new TheLoai(ma, ten));
            foreach (var (ma, ten) in new[] {
                ("NXB01", "NXB Bách khoa Hà Nội"), ("NXB02", "Addison-Wesley"), ("NXB03", "NXB Trẻ") })
                tx.Kho<NhaXuatBan>().Luu(new NhaXuatBan(ma, ten));
            tx.Kho<KeSach>().Luu(new KeSach("KE01", new ViTriKe("A", "1", "1")));
            tx.Kho<KeSach>().Luu(new KeSach("KE02", new ViTriKe("A", "1", "2")));
            tx.Kho<KeSach>().Luu(new KeSach("KE03", new ViTriKe("B", "2", "1")));
            var dauSach = new (string Ma, string Ten, string[] TacGia, string TheLoai, string? Nxb, decimal Gia, string Ke, int SoCuon)[]
            {
                ("DS01", "Lập trình hướng đối tượng", ["TG01"], "TL01", null, 100000, "KE01", 5),
                ("DS02", "Clean Code", ["TG02"], "TL02", "NXB02", 350000, "KE02", 3),
                ("DS03", "Design Patterns", ["TG03"], "TL02", "NXB02", 420000, "KE02", 2),
                ("DS04", "Refactoring", ["TG04"], "TL02", "NXB02", 380000, "KE02", 2),
                ("DS05", "Cấu trúc dữ liệu và giải thuật", ["TG05"], "TL01", "NXB01", 90000, "KE01", 4),
                ("DS06", "Mạng máy tính", ["TG06"], "TL01", null, 250000, "KE01", 2),
                ("DS07", "Introduction to Algorithms", ["TG07"], "TL03", null, 600000, "KE03", 1),
                ("DS08", "Giải tích 1", ["TG05"], "TL03", "NXB01", 60000, "KE03", 3),
                ("DS09", "Cho tôi xin một vé đi tuổi thơ", ["TG08"], "TL04", "NXB03", 80000, "KE03", 2),
                ("DS10", "Kiến trúc sạch", ["TG02"], "TL02", null, 300000, "KE02", 1)
            };
            int soThuTu = 1;
            foreach (var d in dauSach)
            {
                tx.Kho<DauSach>().Luu(new DauSach(d.Ma, d.Ten, "1", d.Ma == "DS02" || d.Ma == "DS03" || d.Ma == "DS04" || d.Ma == "DS07" ? "Tiếng Anh" : "Tiếng Việt",
                    d.TacGia, d.TheLoai, d.Nxb, giaBia: d.Gia));
                for (int i = 0; i < d.SoCuon; i++)
                {
                    var cuon = new CuonSach($"C{soThuTu++:00}", d.Ma, d.Gia);
                    cuon.ChuyenKe(d.Ke, null);
                    tx.Kho<CuonSach>().Luu(cuon);
                }
            }
            tx.Commit();
        }
        catch { tx.Rollback(); throw; }
    }
}