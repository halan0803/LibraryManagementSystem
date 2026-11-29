using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Entities;
using LibraryManagementSystem.Domain.Enums;
using LibraryManagementSystem.Domain.Exceptions;
using LibraryManagementSystem.Domain.Services;
using LibraryManagementSystem.Domain.Strategies;
using LibraryManagementSystem.Domain.ValueObjects;
using LibraryManagementSystem.Infrastructure.Persistence;

namespace LibraryManagementSystem.Tests;

public static class KiemThuSuCoService
{
    public static int RunAll()
    {
        int soCaDat = 0;
        int soCaLoi = 0;

        void Chay(string ten, Action<DuLieuKiemThu> kiemThu)
        {
            try
            {
                using var duLieu = new DuLieuKiemThu();
                kiemThu(duLieu);
                soCaDat++;
                Console.WriteLine($"PASS: {ten}");
            }
            catch (Exception ex)
            {
                soCaLoi++;
                Console.WriteLine($"FAIL: {ten} — {ex.Message}");
            }
        }

        Chay("Báo mất và tất toán sau khi thu đủ bồi thường", f =>
        {
            var maSuCo = f.BaoMat();
            XacNhan(f.DocCuon().TrangThaiLuuThong == TrangThaiCuonSach.Mat
                && f.DocTatCa<ChiTietMuon>().Single().TrangThai == TrangThaiMuon.MatChoXuLy,
                "Cuốn sách và dòng mượn phải chuyển sang trạng thái mất.");

            var maKhoan = f.ChotBoiThuong(maSuCo);
            XacNhan(f.DocKhoan(maKhoan).SoTienConNo() == 50_000m,
                "Bồi thường sách mất phải bằng giá bìa.");
            MongDoiLoi("CHUA_TAT_TOAN", () =>
                f.SuCo.TatToanMat(f.ThuThu, "tat-toan-som", maSuCo));

            f.ThanhToan.XacNhanThu(f.ThuThu, "thu-boi-thuong",
                [new TienThu(maKhoan, 50_000m)], "Đã nhận đủ tiền");
            XacNhan(f.DocSuCo(maSuCo).TrangThai == TrangThaiSuCo.HoanTat
                && f.DocKhoan(maKhoan).SoTienConNo() == 0,
                "Sự cố phải hoàn tất sau khi đã thu đủ.");
        });

        Chay("Trả sách hư nhẹ và chốt bồi thường nửa giá bìa", f =>
        {
            var ketQua = f.Tra(TinhTrangSach.HuNhe, "Ảnh bìa bị rách");
            var maSuCo = ketQua.MaSuCo
                ?? throw new InvalidOperationException("Thiếu biên bản hư hỏng.");
            var maKhoan = f.ChotBoiThuong(maSuCo);

            XacNhan(f.DocSuCo(maSuCo).Loai == LoaiSuCo.Hong
                && f.DocKhoan(maKhoan).SoTienConNo() == 25_000m,
                "Hư nhẹ phải được ghi nhận và tính 50% giá bìa.");
        });

        Chay("Tìm lại sách mất và hủy khoản bồi thường chưa thu", f =>
        {
            var maSuCo = f.BaoMat();
            var maKhoan = f.ChotBoiThuong(maSuCo);

            f.Tra(TinhTrangSach.Tot);

            XacNhan(f.DocSuCo(maSuCo).DaTimLai
                && f.DocSuCo(maSuCo).TrangThai == TrangThaiSuCo.HoanTat
                && f.DocKhoan(maKhoan).TrangThai == TrangThaiKhoanThu.DaHuy,
                "Khoản chưa thu phải được hủy khi nhận lại sách.");
        });

        Chay("Nhận bản thay thế theo phê duyệt và tất toán bằng sách", f =>
        {
            var maSuCo = f.BaoMat();
            var maKhoan = f.ChotBoiThuong(maSuCo);
            var maDuyet = f.SuCo.DuyetBanThayThe(
                f.QuanLy, "duyet-thay-the", maSuCo, "DS01", "Cùng đầu sách");

            var maBienNhan = f.SuCo.NhanBanThayThe(f.ThuThu, "nhan-ban-moi",
                maSuCo, maDuyet, "CS02", "DS01", "KE01", TinhTrangSach.Tot);

            var bienNhan = f.DocTatCa<BienNhanThayThe>().Single(x => x.MaBienNhan == maBienNhan);
            XacNhan(bienNhan.MaCuonCu == "CS01" && bienNhan.MaCuonMoi == "CS02"
                && bienNhan.MaPheDuyet == maDuyet
                && f.DocKhoan(maKhoan).TrangThai == TrangThaiKhoanThu.DaTatToanBangSach,
                "Phải lưu biên nhận và tất toán khoản bồi thường bằng sách.");
        });

        Chay("Thanh lý sách hư nặng yêu cầu đúng phê duyệt", f =>
        {
            var ketQua = f.Tra(TinhTrangSach.HuNang, "Ảnh sách hư nặng");
            var maSuCo = ketQua.MaSuCo
                ?? throw new InvalidOperationException("Thiếu biên bản hư hỏng.");
            f.ChotBoiThuong(maSuCo);
            var saiLoai = f.SuCo.DuyetBanThayThe(
                f.QuanLy, "duyet-thay-the", maSuCo, "DS01", "Cùng đầu sách");

            MongDoiLoi("PHE_DUYET", () =>
                f.SuCo.ThanhLy(f.ThuThu, "thanh-ly-sai", "CS01", saiLoai, "Sách hư nặng"));
            XacNhan(f.DocCuon().TrangThaiLuuThong == TrangThaiCuonSach.DangSua
                && f.DocTatCa<BienBanThanhLy>().Count == 0,
                "Phê duyệt sai loại không được làm thay đổi sách hoặc tạo biên bản.");

            var maDuyet = f.SuCo.DuyetThanhLy(
                f.QuanLy, "duyet-thanh-ly", "CS01", "Sách không thể sửa");
            var maBienBan = f.SuCo.ThanhLy(
                f.ThuThu, "thanh-ly", "CS01", maDuyet, "Sách không thể sửa");

            XacNhan(f.DocCuon().TrangThaiLuuThong == TrangThaiCuonSach.DaThanhLy
                && f.DocTatCa<BienBanThanhLy>().Single().MaThanhLy == maBienBan,
                "Phải lưu biên bản và trạng thái đã thanh lý.");
        });

        Console.WriteLine($"Kiểm thử SuCoService: {soCaDat} PASS, {soCaLoi} FAIL");
        return soCaLoi;
    }

    private static void XacNhan(bool dieuKien, string thongBao)
    {
        if (!dieuKien)
        {
            throw new InvalidOperationException(thongBao);
        }
    }

    private static void MongDoiLoi(string maLoi, Action thaoTac)
    {
        try
        {
            thaoTac();
        }
        catch (NghiepVuException ex)
        {
            XacNhan(ex.MaLoi == maLoi, $"Mong lỗi {maLoi}, nhận được {ex.MaLoi}.");
            return;
        }

        throw new InvalidOperationException($"Mong lỗi {maLoi} nhưng thao tác đã thành công.");
    }

    private sealed class DuLieuKiemThu : IDisposable
    {
        private readonly string thuMuc = Path.Combine(Path.GetTempPath(), "kiem-thu-su-co-" + Guid.NewGuid());
        private readonly JsonDataStore khoDuLieu;
        public JsonTransactionManager Kho { get; }
        public PhienLamViec ThuThu { get; }
        public PhienLamViec QuanLy { get; }
        public SuCoService SuCo { get; }
        public ThanhToanService ThanhToan { get; }

        private readonly DongHoKiemThu dongHo = new();
        private readonly MuonTraService muonTra;

        public DuLieuKiemThu()
        {
            Directory.CreateDirectory(thuMuc);
            khoDuLieu = new JsonDataStore(Path.Combine(thuMuc, "thu-vien.json"));
            Kho = new JsonTransactionManager(khoDuLieu);
            const string matKhau = "MatKhauTest01";
            Kho.BatDau();
            Kho.Kho<NhanVien>().Luu(new NhanVien("NVTT01", "Thủ thư kiểm thử", VaiTro.ThuThu));
            Kho.Kho<NhanVien>().Luu(new NhanVien("NVQL01", "Quản lý kiểm thử", VaiTro.QuanLy));
            Kho.Kho<TaiKhoan>().Luu(new TaiKhoan("TKTT01", "thuthu", matKhau, VaiTro.ThuThu,
                maNhanVien: "NVTT01"));
            Kho.Kho<TaiKhoan>().Luu(new TaiKhoan("TKQL01", "quanly", matKhau, VaiTro.QuanLy,
                maNhanVien: "NVQL01"));
            Kho.Kho<DocGia>().Luu(new SinhVien("DG01", "SV01", "Nguyễn An"));
            Kho.Kho<TacGia>().Luu(new TacGia("TG01", "Tac gia kiem thu"));
            Kho.Kho<TheLoai>().Luu(new TheLoai("TL01", "Tin hoc"));
            Kho.Kho<DauSach>().Luu(new DauSach(
                "DS01", "Lập trình hướng đối tượng", "1", "Tiếng Việt", ["TG01"], "TL01", giaBia: 50_000m));
            Kho.Kho<KeSach>().Luu(new KeSach("KE01", new ViTriKe("A", "1", "1")));

            var cuon = new CuonSach("CS01", "DS01", 50_000m);
            cuon.ChuyenKe("KE01", null);
            cuon.DanhDauMuon();
            Kho.Kho<CuonSach>().Luu(cuon);

            var ngayMuon = dongHo.HomNay.AddDays(-2);
            Kho.Kho<PhieuMuon>().Luu(new PhieuMuon("PM01", "DG01", ngayMuon, "NVTT01", "muon-01"));
            Kho.Kho<ChiTietMuon>().Luu(new ChiTietMuon(
                "DM01", "PM01", "CS01", ngayMuon, dongHo.HomNay.AddDays(10),
                LoaiDocGia.SinhVien, TinhTrangSach.Tot.ToString()));
            Kho.Commit();

            var taiKhoan = new TaiKhoanService(Kho);
            ThuThu = taiKhoan.DangNhap("thuthu", matKhau);
            QuanLy = taiKhoan.DangNhap("quanly", matKhau);
            var dieuPhoi = new BoDieuPhoi(Kho, dongHo, taiKhoan);
            var lich = new LichMoCua();
            var hangCho = new HangChoService(dieuPhoi, lich);
            var khoSach = new KhoSachService(dieuPhoi, hangCho);
            var phat = new PhatTheoNgay(5_000m);

            muonTra = new MuonTraService(dieuPhoi, lich, khoSach, hangCho, phat);
            SuCo = new SuCoService(dieuPhoi, hangCho, lich, phat);
            ThanhToan = new ThanhToanService(dieuPhoi, lich, phat);
        }

        public string BaoMat() => SuCo.BaoMat(ThuThu, "bao-mat", "DM01", "Xác nhận mất sách");

        public string ChotBoiThuong(string maSuCo) =>
            SuCo.ChotBoiThuong(ThuThu, "chot-boi-thuong", maSuCo, "Đối chiếu giá bìa")
                ?? throw new InvalidOperationException("Thiếu khoản bồi thường.");

        public KetQuaTra Tra(TinhTrangSach tinhTrang, string? minhChung = null) =>
            muonTra.TraTungCuon(ThuThu, "tra-sach", "DM01", "CS01",
                DocCuon().PhienBanDuLieu, dongHo.HomNay, tinhTrang, minhChung);

        public IReadOnlyList<T> DocTatCa<T>() where T : class
        {
            Kho.BatDau();
            try
            {
                return Kho.Kho<T>().LayTatCa();
            }
            finally
            {
                Kho.Rollback();
            }
        }

        public void Dispose()
        {
            khoDuLieu.Dispose();
            foreach (var tep in Directory.EnumerateFiles(thuMuc))
            {
                File.Delete(tep);
            }

            Directory.Delete(thuMuc);
        }

        public CuonSach DocCuon() => DocTatCa<CuonSach>().Single(x => x.MaCuon == "CS01");

        public BienBanSuCo DocSuCo(string ma) =>
            DocTatCa<BienBanSuCo>().Single(x => x.MaSuCo == ma);

        public KhoanThu DocKhoan(string ma) =>
            DocTatCa<KhoanThu>().Single(x => x.MaKhoan == ma);
    }

    private sealed class DongHoKiemThu : IDongHo
    {
        public DateTimeOffset BayGio { get; } =
            new(2026, 11, 28, 10, 0, 0, TimeSpan.FromHours(7));

        public DateOnly HomNay => DateOnly.FromDateTime(BayGio.DateTime);
    }
}

