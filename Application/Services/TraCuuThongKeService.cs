using System.Globalization;
using LibraryManagementSystem.Domain.Strategies;

namespace LibraryManagementSystem.Application.Services;

public sealed record CuonTraCuu(string MaCuon, string? MaKe, string? ViTri,
    TinhTrangSach TinhTrang, TrangThaiCuonSach TrangThai, bool SanSang);

public sealed record DauSachTraCuu(string MaDauSach, string TenSach, string[] TacGia,
    string NgonNgu, string PhienBan, CuonTraCuu[] Cuon);

public sealed record NghiaVuDocGia(string MaDocGia, TheThuVien[] The, ChiTietMuon[] LichSuMuon,
    DangKyCho[] HangCho, KhoanThu[] KhoanThu);

// Một lượt đang mượn kèm tên sách và độc giả, để màn hình hiển thị dễ đọc thay vì chỉ có mã.
public sealed record LuotDangMuon(string MaCuon, string TenSach, string MaDocGia, string MaTruong,
    string HoTen, DateOnly NgayMuon, DateOnly HanTra, int SoNgayQuaHan, bool DaGiaHan, string MaDong, string MaPhieu);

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
            // Tách từ khóa theo khoảng trắng: mọi từ đều phải xuất hiện (không cần đúng thứ tự,
            // nhiều dấu cách liền nhau cũng không sao).
            var tu = (tuKhoa ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (maTheLoai is not null)
            {
                // Mã thể loại không phân biệt hoa thường ("tl01" vẫn tìm ra "TL01").
                var ma = Chuoi(maTheLoai, nameof(maTheLoai)).Trim();
                maTheLoai = BatBuoc(b.TatCa<TheLoai>().FirstOrDefault(x =>
                    string.Equals(x.MaTheLoai, ma, StringComparison.OrdinalIgnoreCase)), "thể loại").MaTheLoai;
            }

            var tacGia = b.TatCa<TacGia>().ToDictionary(x => x.MaTacGia, x => x.HoTen);
            var viTriKe = b.TatCa<KeSach>().ToDictionary(x => x.MaKe, x => x.ViTri.ToString());
            var sach = b.TatCa<CuonSach>().ToLookup(x => x.MaDauSach);
            var ketQua = new List<DauSachTraCuu>();

            foreach (var dau in b.TatCa<DauSach>().Where(x => maTheLoai is null || x.MaTheLoai == maTheLoai))
            {
                var tenTacGia = dau.DanhSachMaTacGia.Select(x => tacGia[x]).ToArray();
                string[] truongDau = [dau.MaDauSach, dau.TenSach, .. tenTacGia];
                var khopDau = tu.All(t => truongDau.Any(f => Khop(f, t)));
                // Ẩn cuốn đã thanh lý và cuốn không còn thuộc thư viện (đã bồi thường, thuộc độc giả).
                var cacCuon = sach[dau.MaDauSach]
                    .Where(x => x.TrangThaiLuuThong != TrangThaiCuonSach.DaThanhLy
                        && x.QuyenSoHuu == QuyenSoHuuSach.ThuVien)
                    .Where(x => (khopDau || tu.All(t => truongDau.Append(x.MaCuon).Any(f => Khop(f, t))))
                        && (!chiSanSang || x.CoTheMuon()))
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

    // Độc giả chỉ thấy lượt của mình; thủ thư và quản lý thấy toàn bộ lượt đang mượn.
    public IReadOnlyList<LuotDangMuon> DanhSachDangMuon(PhienLamViec p) =>
        b.Doc(() =>
        {
            var taiKhoan = b.TaiKhoan.KiemTraQuyen(p)!;
            var homNay = b.DongHo.HomNay;
            var phieu = b.TatCa<PhieuMuon>().ToDictionary(x => x.MaPhieu, x => x.MaDocGia);
            var docGia = b.TatCa<DocGia>().ToDictionary(x => x.MaDocGia);
            var cuon = b.TatCa<CuonSach>().ToDictionary(x => x.MaCuon, x => x.MaDauSach);
            var tenSach = b.TatCa<DauSach>().ToDictionary(x => x.MaDauSach, x => x.TenSach);

            return b.TatCa<ChiTietMuon>()
                .Where(x => x.TrangThai == TrangThaiMuon.DangMuon && phieu.ContainsKey(x.MaPhieu))
                .Select(x => (Dong: x, MaDocGia: phieu[x.MaPhieu]))
                .Where(x => taiKhoan.VaiTro != VaiTro.DocGia || x.MaDocGia == taiKhoan.MaDocGia)
                .Select(x =>
                {
                    var dg = docGia.GetValueOrDefault(x.MaDocGia);
                    var ten = cuon.TryGetValue(x.Dong.MaCuon, out var dau) ? tenSach.GetValueOrDefault(dau) : null;
                    return new LuotDangMuon(x.Dong.MaCuon, ten ?? "", x.MaDocGia, dg?.MaTruong ?? "", dg?.HoTen ?? "",
                        x.Dong.NgayMuon, x.Dong.HanTra, Math.Max(0, homNay.DayNumber - x.Dong.HanTra.DayNumber),
                        x.Dong.DaGiaHan, x.Dong.MaDong, x.Dong.MaPhieu);
                })
                .OrderBy(x => x.HanTra).ThenBy(x => x.HoTen).ToArray();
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

    // Bỏ dấu khi so khớp; "đ" là chữ riêng (không phải "d" có dấu) nên phải đổi tay.
    private static bool Khop(string noiDung, string tuKhoa) =>
        CultureInfo.InvariantCulture.CompareInfo.IndexOf(BoD(noiDung), BoD(tuKhoa),
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    private static string BoD(string s) => s.Replace('đ', 'd').Replace('Đ', 'D');
}
