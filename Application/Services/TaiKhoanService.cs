using LibraryManagementSystem.Domain.Entities;
namespace LibraryManagementSystem.Application.Services;

public sealed class PhienLamViec
{
    internal Guid Token { get; } = Guid.NewGuid(); public string? MaTaiKhoan
    {
        get;
    }
    public string? MaDocGia
    {
        get;
    }
    public VaiTro? VaiTro
    {
        get;
    }
    internal bool LaHeThong
    {
        get;
    }
    internal PhienLamViec(string? ma, string? docGia, VaiTro? vaiTro, bool heThong = false)
    {
        MaTaiKhoan = ma;
        MaDocGia = docGia;
        VaiTro = vaiTro;
        LaHeThong = heThong;
    }
}
public sealed record TaiKhoanTomTat(string MaTaiKhoan, string TenDangNhap, VaiTro VaiTro,
    TrangThaiTaiKhoan TrangThai, string? MaDocGia, string? MaNhanVien);

public sealed class TaiKhoanService
{
    private readonly ITransactionManager tx; private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, PhienLamViec> phien = new();
    internal PhienLamViec HeThong { get; } = new(null, null, null, true);
    public TaiKhoanService(ITransactionManager tx)
    {
        this.tx = tx;
    }
    public const int SoLanSaiToiDa = 5;
    public const string SaiThongTinDangNhap = "Tên đăng nhập hoặc mật khẩu không đúng.";
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> soLanSai = new(StringComparer.OrdinalIgnoreCase);
    // NghiepVuMuon gán sau khi tạo BoDieuPhoi, để các lệnh quản trị tài khoản đi qua cùng cơ chế giao dịch, nhật ký.
    internal BoDieuPhoi? DieuPhoi { get; set; }
    private BoDieuPhoi B => DieuPhoi ?? throw new InvalidOperationException("Chưa cấu hình bộ điều phối cho TaiKhoanService.");

    public PhienLamViec DangNhap(string ten, string matKhau)
    {
        tx.BatDau();
        try
        {
            var a = tx.Kho<TaiKhoan>().LayTatCa().SingleOrDefault(x => string.Equals(x.TenDangNhap, ten.Trim(), StringComparison.OrdinalIgnoreCase));
            // Mọi lần đăng nhập thất bại đều nhận cùng một câu, để người ngoài không dò được
            // tên đăng nhập nào có thật, tài khoản nào đang bị khóa hay còn bao nhiêu lần thử.
            if (a is null) TaiKhoan.BamGia(matKhau);
            bool dungMatKhau = a is not null && a.KhopMatKhau(matKhau);
            if (a is not null && dungMatKhau && a.TrangThai == TrangThaiTaiKhoan.BiKhoa)
                // Chỉ người gõ đúng mật khẩu (chủ tài khoản) mới được biết tài khoản đang bị khóa.
                throw new NghiepVuException("TAI_KHOAN_KHOA",
                    "Tài khoản đang bị khóa do nhập sai mật khẩu nhiều lần. Liên hệ quản lý thư viện để mở khóa.");
            if (a is not null && dungMatKhau && a.TrangThai != TrangThaiTaiKhoan.HoatDong)
                throw new NghiepVuException("DANG_NHAP", "Tài khoản không còn hoạt động. Liên hệ quản lý thư viện.");
            if (a is not null && a.TrangThai == TrangThaiTaiKhoan.HoatDong && !dungMatKhau)
            {
                int sai = soLanSai.AddOrUpdate(a.MaTaiKhoan, 1, (_, n) => n + 1);
                if (sai >= SoLanSaiToiDa)
                {
                    // Vẫn khóa sau 5 lần sai, nhưng không báo ra ngoài.
                    a.Khoa();
                    tx.Kho<TaiKhoan>().CapNhat(a);
                    tx.Commit();
                    soLanSai.TryRemove(a.MaTaiKhoan, out _);
                }
            }
            YeuCau(a != null && a.XacThuc(matKhau), "DANG_NHAP", SaiThongTinDangNhap);
            soLanSai.TryRemove(a!.MaTaiKhoan, out _);
            var p = new PhienLamViec(a.MaTaiKhoan, a.MaDocGia, a.VaiTro);
            phien[p.Token] = p;
            return p;
        }
        finally { tx.Rollback(); }
    }

    // Danh sách tài khoản cho quản lý (không trả mật khẩu băm).
    public IReadOnlyList<TaiKhoanTomTat> DanhSach(PhienLamViec p) => B.Doc(() =>
    {
        KiemTraQuyen(p, null, false, VaiTro.QuanLy, VaiTro.ThuThu);
        return tx.Kho<TaiKhoan>().LayTatCa()
            .Select(x => new TaiKhoanTomTat(x.MaTaiKhoan, x.TenDangNhap, x.VaiTro, x.TrangThai, x.MaDocGia, x.MaNhanVien))
            .ToArray();
    });

    // Cấp tài khoản đăng nhập cho độc giả đã có hồ sơ (thường làm ngay sau khi cấp thẻ).
    // Không đưa mật khẩu vào nội dung lệnh vì nội dung này được ghi vào nhật ký thao tác.
    public string TaoTaiKhoanDocGia(PhienLamViec p, string maYeuCau, string maDocGia, string tenDangNhap, string matKhau) =>
        B.Lenh(p, maYeuCau, nameof(TaoTaiKhoanDocGia), new { maDocGia, tenDangNhap },
            () => KiemTraQuyen(p, null, false, VaiTro.ThuThu, VaiTro.QuanLy), () =>
            {
                var ten = Chuoi(tenDangNhap, nameof(tenDangNhap)).Trim();
                var docGia = B.KiemTraQuyenSuDung(maDocGia);
                var kho = tx.Kho<TaiKhoan>();
                YeuCau(!kho.LayTatCa().Any(x => string.Equals(x.TenDangNhap, ten, StringComparison.OrdinalIgnoreCase)),
                    "TEN_TRUNG", "Tên đăng nhập đã tồn tại.");
                YeuCau(!kho.LayTatCa().Any(x => x.MaDocGia == docGia.MaDocGia && x.TrangThai != TrangThaiTaiKhoan.VoHieuHoa),
                    "DA_CO_TAI_KHOAN", "Độc giả đã có tài khoản đang dùng.");
                // Mã tài khoản dạng TK0003 thay vì GUID để thủ thư đọc, đối chiếu được.
                var taiKhoan = new TaiKhoan(MaTuanTu("TK", kho.LayTatCa().Select(x => x.MaTaiKhoan)), ten, matKhau, VaiTro.DocGia, maDocGia: docGia.MaDocGia);
                kho.Luu(taiKhoan);
                return taiKhoan.MaTaiKhoan;
            });

    // Người dùng tự đổi mật khẩu của mình.
    public string DoiMatKhau(PhienLamViec p, string maYeuCau, string matKhauCu, string matKhauMoi) =>
        B.Lenh(p, maYeuCau, nameof(DoiMatKhau), new { p.MaTaiKhoan },
            () => KiemTraQuyen(p), () =>
            {
                var a = BatBuoc(tx.Kho<TaiKhoan>().LayTheoMa(p.MaTaiKhoan!), "tài khoản");
                a.DoiMatKhau(matKhauCu, matKhauMoi);
                tx.Kho<TaiKhoan>().CapNhat(a);
                return a.MaTaiKhoan;
            });

    public string MoKhoa(PhienLamViec p, string maYeuCau, string maTaiKhoan) =>
        B.Lenh(p, maYeuCau, nameof(MoKhoa), new { maTaiKhoan },
            () => KiemTraQuyen(p, null, false, VaiTro.QuanLy), () =>
            {
                var a = BatBuoc(tx.Kho<TaiKhoan>().LayTheoMa(maTaiKhoan), "tài khoản");
                a.MoKhoa();
                tx.Kho<TaiKhoan>().CapNhat(a);
                return a.MaTaiKhoan;
            });

    public void DangXuat(PhienLamViec p) => phien.TryRemove(p.Token, out _);
    // Được gọi trong giao dịch để kiểm tra lại quyền hiện hành.
    public TaiKhoan? KiemTraQuyen(PhienLamViec p, string? chuHoSo = null, bool choHeThong = false, params VaiTro[] vaiTro)
    {
        if (ReferenceEquals(p, HeThong))
        {
            YeuCau(choHeThong, "QUYEN", "Tác vụ không dành cho hệ thống.");
            return null;
        }
        YeuCau(phien.TryGetValue(p.Token, out var stored) && ReferenceEquals(p, stored), "PHIEN", "Phiên đăng nhập không hợp lệ.");
        var a = BatBuoc(tx.Kho<TaiKhoan>().LayTheoMa(p.MaTaiKhoan!), "tài khoản");
        YeuCau(a.TrangThai == TrangThaiTaiKhoan.HoatDong, "TAI_KHOAN_KHOA", "Tài khoản không còn hoạt động.");
        if (a.VaiTro != VaiTro.DocGia)
        {
            var nv = BatBuoc(tx.Kho<NhanVien>().LayTheoMa(a.MaNhanVien!), "nhân viên");
            YeuCau(nv.VaiTro == a.VaiTro, "VAI_TRO", "Vai trò tài khoản và nhân viên không khớp.");
        }
        YeuCau(vaiTro.Length == 0 || vaiTro.Contains(a.VaiTro), "QUYEN", "Bạn không có quyền thực hiện thao tác này.");
        if (a.VaiTro == VaiTro.DocGia && chuHoSo != null)
            YeuCau(a.MaDocGia == chuHoSo, "CHU_HO_SO", "Không được thao tác trên hồ sơ người khác.");
        return a;
    }
    internal void VoHieuHoaTrongGiaoDich(string maDocGia)
    {
        var khoTaiKhoan = tx.Kho<TaiKhoan>();

        foreach (var taiKhoan in khoTaiKhoan.LayTatCa()
            .Where(x => x.MaDocGia == maDocGia)
            .ToArray())
        {
            taiKhoan.VoHieuHoa();
            khoTaiKhoan.CapNhat(taiKhoan);
        }
    }
    public string VoHieuHoa(PhienLamViec p, string maYeuCau, string maTaiKhoan, string lyDo, BoDieuPhoi dieuPhoi) => dieuPhoi.Lenh(p, maYeuCau, "VoHieuHoaTaiKhoan", new { maTaiKhoan, lyDo }, () => KiemTraQuyen(p, null, false, VaiTro.QuanLy), () => { Chuoi(lyDo, nameof(lyDo)); var a = BatBuoc(tx.Kho<TaiKhoan>().LayTheoMa(maTaiKhoan), "tài khoản"); YeuCau(a.MaTaiKhoan != p.MaTaiKhoan, "TU_KHOA", "Không tự vô hiệu hóa tài khoản đang đăng nhập."); a.VoHieuHoa(); tx.Kho<TaiKhoan>().CapNhat(a); return a.MaTaiKhoan; });
    public string VoHieuHoa(PhienLamViec p, string maYeuCau, string maTaiKhoan, string lyDo) => VoHieuHoa(p, maYeuCau, maTaiKhoan, lyDo, B);
}