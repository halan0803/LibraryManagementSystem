using System.Security.Cryptography;
namespace LibraryManagementSystem.Domain.Entities;

public class TaiKhoan
{
    [JsonInclude] public string MaTaiKhoan { get; private set; } = null!;
    [JsonInclude] public string TenDangNhap { get; private set; } = null!;
    [JsonInclude] public string MatKhauBam { get; private set; } = null!;
    [JsonInclude]
    public VaiTro VaiTro
    {
        get; private set;
    }
    [JsonInclude]
    public TrangThaiTaiKhoan TrangThai
    {
        get; private set;
    }
    [JsonInclude]
    public string? MaDocGia
    {
        get; private set;
    }
    [JsonInclude]
    public string? MaNhanVien
    {
        get; private set;
    }
    [JsonConstructor]
    internal TaiKhoan()
    {
    }
    public TaiKhoan(string ma, string ten, string matKhau, VaiTro vaiTro, string? maDocGia = null, string? maNhanVien = null)
    {
        MaTaiKhoan = Chuoi(ma, nameof(ma));
        TenDangNhap = Chuoi(ten, nameof(ten));
        YeuCau(Enum.IsDefined(vaiTro), "VAI_TRO", "Vai trò không hợp lệ.");
        YeuCau(vaiTro == VaiTro.DocGia ? !string.IsNullOrWhiteSpace(maDocGia) && maNhanVien is null : !string.IsNullOrWhiteSpace(maNhanVien) && maDocGia is null, "CHU_TAI_KHOAN", "Tài khoản phải có đúng một chủ sở hữu phù hợp vai trò.");
        YeuCau(!string.IsNullOrWhiteSpace(matKhau) && matKhau.Length >= 8, "MAT_KHAU", "Mật khẩu có ít nhất 8 ký tự.");
        VaiTro = vaiTro;
        MaDocGia = maDocGia;
        MaNhanVien = maNhanVien;
        TrangThai = TrangThaiTaiKhoan.HoatDong;
        MatKhauBam = Bam(matKhau);
    }
    // Băm một lần với chi phí như mật khẩu thật khi tên đăng nhập không tồn tại,
    // để thời gian phản hồi không cho biết tài khoản có tồn tại hay không.
    public static void BamGia(string? matKhau) =>
        Rfc2898DeriveBytes.Pbkdf2(matKhau ?? "", new byte[16], 210000, HashAlgorithmName.SHA256, 32);
    private static string Bam(string matKhau)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        const int rounds = 210000;
        var hash = Rfc2898DeriveBytes.Pbkdf2(matKhau, salt, rounds, HashAlgorithmName.SHA256, 32);
        return $"PBKDF2-SHA256${rounds}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }
    // Đổi mật khẩu: phải đúng mật khẩu cũ, mật khẩu mới tối thiểu 8 ký tự.
    public void DoiMatKhau(string matKhauCu, string matKhauMoi)
    {
        YeuCau(XacThuc(matKhauCu), "MAT_KHAU_CU", "Mật khẩu hiện tại không đúng.");
        YeuCau(!string.IsNullOrWhiteSpace(matKhauMoi) && matKhauMoi.Length >= 8, "MAT_KHAU", "Mật khẩu có ít nhất 8 ký tự.");
        YeuCau(matKhauMoi != matKhauCu, "MAT_KHAU", "Mật khẩu mới phải khác mật khẩu hiện tại.");
        MatKhauBam = Bam(matKhauMoi);
    }
    public bool XacThuc(string matKhau) => TrangThai == TrangThaiTaiKhoan.HoatDong && KhopMatKhau(matKhau);

    // So khớp mật khẩu, không xét trạng thái: dùng để chỉ cho người đã gõ đúng mật khẩu biết tài khoản đang bị khóa.
    public bool KhopMatKhau(string matKhau)
    {
        if (matKhau is null)
            return false;
        try
        {
            var p = MatKhauBam.Split('$');
            if (p.Length != 4 || p[0] != "PBKDF2-SHA256")
                return false;
            if (!int.TryParse(p[1], out int rounds) || rounds < 100000 || rounds > 1000000)
                return false;
            var expected = Convert.FromBase64String(p[3]);
            if (expected.Length != 32)
                return false;
            return CryptographicOperations.FixedTimeEquals(expected, Rfc2898DeriveBytes.Pbkdf2(matKhau, Convert.FromBase64String(p[2]), rounds, HashAlgorithmName.SHA256, 32));
        }
        catch (FormatException) { return false; }
    }
    public void VoHieuHoa() => TrangThai = TrangThaiTaiKhoan.VoHieuHoa;
    public void Khoa() => TrangThai = TrangThaiTaiKhoan.BiKhoa;
    public void MoKhoa()
    {
        YeuCau(TrangThai == TrangThaiTaiKhoan.BiKhoa, "TAI_KHOAN", "Tài khoản không ở trạng thái bị khóa.");
        TrangThai = TrangThaiTaiKhoan.HoatDong;
    }
}