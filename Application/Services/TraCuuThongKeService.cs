using System.Globalization;
using LibraryManagementSystem.Domain.Strategies;

namespace LibraryManagementSystem.Application.Services;

public sealed record CuonTraCuu(string MaCuon, string? MaKe, string? ViTri,
    TinhTrangSach TinhTrang, TrangThaiCuonSach TrangThai, bool SanSang);

public sealed record DauSachTraCuu(string MaDauSach, string TenSach, string[] TacGia,
    string NgonNgu, string PhienBan, CuonTraCuu[] Cuon);

public sealed record NghiaVuDocGia(string MaDocGia, TheThuVien[] The, ChiTietMuon[] LichSuMuon,
    DangKyCho[] HangCho, KhoanThu[] KhoanThu);

public sealed record DongQuaHan(string MaDong, DateOnly HanTra, decimal PhatDuKien);

public sealed record BaoCaoThuVien(ChiTietMuon[] DangMuon, DongQuaHan[] QuaHan,
    KhoanThu[] ChuaThu, PhieuThu[] PhieuDaThu)
{
    public decimal TongThucThu => PhieuDaThu.Sum(x => x.TongTien);
    public decimal TongPhaiThu => ChuaThu.Sum(x => x.SoTienConNo());
}

public sealed class TraCuuThongKeService(BoDieuPhoi b, ILichMoCua lich, IChinhSachPhat phat)
{
    public IReadOnlyList<DauSachTraCuu> TraCuu(PhienLamViec p, string tuKhoa = "",
        string? maTheLoai = null, bool chiSanSang = false) =>
        b.Doc(() =>
        {
            b.TaiKhoan.KiemTraQuyen(p);
            var tuKhoaTim = tuKhoa?.Trim() ?? string.Empty;
            if (maTheLoai is not null)
                maTheLoai = b.Lay<TheLoai>(Chuoi(maTheLoai, nameof(maTheLoai))).MaTheLoai;

            var tacGia = b.TatCa<TacGia>().ToDictionary(x => x.MaTacGia, x => x.HoTen);
            var viTriKe = b.TatCa<KeSach>().ToDictionary(x => x.MaKe, x => x.ViTri.ToString());
            var sach = b.TatCa<CuonSach>().ToLookup(x => x.MaDauSach);
            var ketQua = new List<DauSachTraCuu>();

            foreach (var dau in b.TatCa<DauSach>().Where(x => maTheLoai is null || x.MaTheLoai == maTheLoai))
            {
                var tenTacGia = dau.DanhSachMaTacGia.Select(x => tacGia[x]).ToArray();
                var khopDau = Khop(dau.MaDauSach, tuKhoaTim)
                    || Khop(dau.TenSach, tuKhoaTim)
                    || tenTacGia.Any(x => Khop(x, tuKhoaTim));
                var cacCuon = sach[dau.MaDauSach]
                    .Where(x => (khopDau || Khop(x.MaCuon, tuKhoaTim)) && (!chiSanSang || x.CoTheMuon()))
                    .Select(x => new CuonTraCuu(x.MaCuon, x.MaKe,
                        x.ViTriChiTiet ?? (x.MaKe is { } maKe ? viTriKe[maKe] : null),
                        x.TinhTrangVatLy, x.TrangThaiLuuThong, x.CoTheMuon()))
                    .ToArray();

                if (cacCuon.Length > 0 || (khopDau && !chiSanSang))
                    ketQua.Add(new DauSachTraCuu(dau.MaDauSach, dau.TenSach, tenTacGia,
                        dau.NgonNgu, dau.PhienBan, cacCuon));
            }

            return ketQua.OrderBy(x => x.TenSach).ThenBy(x => x.MaDauSach).ToArray();
        });

    public NghiaVuDocGia XemNghiaVu(PhienLamViec p, string? maDocGia = null) =>
        b.Doc(() =>
        {
            var taiKhoan = b.TaiKhoan.KiemTraQuyen(p)!;
            var ma = Chuoi(maDocGia ?? taiKhoan.MaDocGia, nameof(maDocGia));
            b.TaiKhoan.KiemTraQuyen(p, ma);

            return new NghiaVuDocGia(ma,
                b.TatCa<TheThuVien>().Where(x => x.MaDocGia == ma).ToArray(),
                LichSuMuonCua(ma).OrderByDescending(x => x.NgayMuon).ToArray(),
                b.TatCa<DangKyCho>().Where(x => x.MaDocGia == ma)
                    .OrderByDescending(x => x.NgayDangKy).ToArray(),
                b.TatCa<KhoanThu>().Where(x => x.MaDocGia == ma).ToArray());
        });

    public IReadOnlyList<BienBanSuCo> XemSuCo(PhienLamViec p, string maDocGia) =>
        b.Doc(() =>
        {
            b.TaiKhoan.KiemTraQuyen(p, null, false, VaiTro.ThuThu, VaiTro.QuanLy);
            var ma = Chuoi(maDocGia, nameof(maDocGia));
            var maDong = LichSuMuonCua(ma).Select(x => x.MaDong).ToHashSet();

            return b.TatCa<BienBanSuCo>().Where(x => maDong.Contains(x.MaDongMuon))
                .OrderByDescending(x => x.NgayLap).ToArray();
        });

    public BaoCaoThuVien ThongKe(PhienLamViec p, DateOnly tuNgay, DateOnly denNgay) =>
        b.Doc(() =>
        {
            b.TaiKhoan.KiemTraQuyen(p, null, false, VaiTro.ThuThu, VaiTro.QuanLy);
            YeuCau(tuNgay <= denNgay, "KHOANG_NGAY", "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");

            var homNay = b.DongHo.HomNay;
            var dongTrongKy = b.TatCa<ChiTietMuon>()
                .Where(x => x.NgayMuon >= tuNgay && x.NgayMuon <= denNgay).ToArray();
            var maDongTrongKy = dongTrongKy.Select(x => x.MaDong).ToHashSet();

            var dangMuon = dongTrongKy.Where(x => x.NgayNhan is null && x.NgayKetThucNghiaVu is null)
                .ToArray();
            var quaHan = dangMuon.Where(x => x.HanTra < homNay)
                .Select(x => new DongQuaHan(x.MaDong, x.HanTra, phat.TinhPhat(x.TinhNgayTre(homNay, lich))))
                .ToArray();
            var khoan = b.TatCa<KhoanThu>()
                .Where(x => maDongTrongKy.Contains(x.MaDongMuon)
                    && (x.SoTienConNo() > 0 || x.TrangThai == TrangThaiKhoanThu.ChoDoiSoat))
                .ToArray();
            var phieuThu = b.TatCa<PhieuThu>()
                .Where(x => x.TrangThai == TrangThaiPhieuThu.DaXacNhan
                    && x.NgayThu >= tuNgay && x.NgayThu <= denNgay)
                .ToArray();

            return new BaoCaoThuVien(dangMuon, quaHan, khoan, phieuThu);
        });

    private IEnumerable<ChiTietMuon> LichSuMuonCua(string maDocGia)
    {
        b.Lay<DocGia>(maDocGia);
        var maPhieu = b.TatCa<PhieuMuon>().Where(x => x.MaDocGia == maDocGia)
            .Select(x => x.MaPhieu).ToHashSet();
        return b.TatCa<ChiTietMuon>().Where(x => maPhieu.Contains(x.MaPhieu));
    }

    private static bool Khop(string noiDung, string tuKhoa) =>
        CultureInfo.InvariantCulture.CompareInfo.IndexOf(noiDung, tuKhoa,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
