using System.Text.Json;
using System.Text.RegularExpressions;

namespace LibraryManagementSystem.Infrastructure.Persistence;

// Chuẩn hóa một lần các mã cũ cho đồng nhất: tài khoản mã GUID (f458e0d6...) thành TK0003...,
// và mã ngắn TK01, DG01, THE01 thành TK0001, DG0001, THE0001.
// Chạy khi mở kho, lúc đã giữ khóa tệp nên không có tiến trình nào khác ghi cùng lúc.
// Thay thế trong toàn tệp nên cập nhật mọi chỗ tham chiếu: khóa của bảng, các thuộc tính mã,
// nhật ký thao tác, nội dung thông báo và kết quả lệnh đã lưu.
internal static class ChuyenDoiMaTaiKhoan
{
    private static readonly Regex LaGuid = new("^[0-9a-fA-F]{32}$", RegexOptions.Compiled);

    // Trả về số mã đã đổi (0 nếu không cần đổi).
    public static int ThucHien(string duongDan)
    {
        if (!File.Exists(duongDan)) return 0;
        var goc = File.ReadAllText(duongDan);
        if (goc.Length == 0) return 0;
        var moi = goc;
        int soDoi = 0;

        // Bước 1: mã ngắn đời đầu (TK01, DG01, THE01) đổi sang cùng độ dài 4 chữ số (TK0001...).
        // Mã ngắn có thể là tiền tố của mã khác (DG01 nằm trong DG0100) nên chỉ thay khi đứng riêng:
        // trước và sau không phải chữ/số; dấu ngoặc kép dạng " trong JSON lồng cũng tính là ranh giới.
        foreach (var (tenBang, tienTo) in new[] { ("TaiKhoan", "TK"), ("DocGia", "DG"), ("TheThuVien", "THE") })
        {
            var cacMa = CacKhoa(moi, tenBang);
            var mau = new Regex($"^{tienTo}(\\d{{1,3}})$");
            foreach (var ma in cacMa.Where(x => mau.IsMatch(x)).ToList())
            {
                var maMoi = $"{tienTo}{int.Parse(mau.Match(ma).Groups[1].Value):D4}";
                if (cacMa.Contains(maMoi)) continue; // đã có mã đó thì giữ nguyên để không trùng
                moi = Regex.Replace(moi, $"(?:(?<![A-Za-z0-9])|(?<=\\\\u0022)){ma}(?![A-Za-z0-9])", maMoi);
                cacMa.Add(maMoi);
                soDoi++;
            }
        }

        // Bước 2: tài khoản mã GUID đổi sang mã tuần tự kế tiếp.
        var canDoi = CacKhoa(moi, "TaiKhoan").Where(x => LaGuid.IsMatch(x)).ToList();
        var dangCo = CacKhoa(moi, "TaiKhoan").Where(x => !LaGuid.IsMatch(x)).ToList();
        foreach (var ma in canDoi)
        {
            var maMoi = Domain.Exceptions.KiemTra.MaTuanTu("TK", dangCo);
            dangCo.Add(maMoi);
            moi = moi.Replace(ma, maMoi, StringComparison.Ordinal);
            soDoi++;
        }
        if (soDoi == 0) return 0;

        // Kiểm tra kết quả còn đọc được và không sót mã cũ trước khi thay tệp.
        _ = JsonSerializer.Deserialize<AnhChup>(moi, JsonDataStore.Json) ?? throw new InvalidDataException("Chuyển đổi mã tài khoản lỗi.");
        if (canDoi.Any(x => moi.Contains(x, StringComparison.Ordinal)))
            throw new InvalidDataException("Chuyển đổi mã tài khoản còn sót mã cũ.");

        File.Copy(duongDan, $"{duongDan}.truoc-doi-ma-tk-{DateTime.Now:yyyyMMddHHmmss}.bak", overwrite: false);
        var tmp = duongDan + ".doi-ma.tmp";
        try
        {
            File.WriteAllText(tmp, moi);
            File.Replace(tmp, duongDan, null);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
        return soDoi;
    }

    private static HashSet<string> CacKhoa(string json, string tenBang)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty("Bang", out var bang) && bang.TryGetProperty(tenBang, out var t)
            ? t.EnumerateObject().Select(x => x.Name).ToHashSet(StringComparer.Ordinal) : new();
    }
}
