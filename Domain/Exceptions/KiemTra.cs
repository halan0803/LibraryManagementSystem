namespace LibraryManagementSystem.Domain.Exceptions;

internal static class KiemTra
{
    public static void YeuCau(
        bool dieuKien,
        string maLoi,
        string thongBao)
    {
        if (!dieuKien)
        {
            throw new NghiepVuException(maLoi, thongBao);
        }
    }

    public static string Chuoi(string? giaTri, string ten)
    {
        YeuCau(
            !string.IsNullOrWhiteSpace(giaTri),
            "DU_LIEU",
            $"{ten} không được để trống.");

        return giaTri!.Trim();
    }

    public static T BatBuoc<T>(T? giaTri, string ten)
        where T : class
    {
        if (giaTri is null)
        {
            throw new NghiepVuException(
                "KHONG_TIM_THAY",
                $"Không tìm thấy {ten}.");
        }

        return giaTri;
    }

    // Mã ngắn, đọc được, tăng dần theo tiền tố (TK0003, TK0004...): lấy số lớn nhất đang có
    // của các mã dạng <tiền tố><số> rồi cộng 1, nên mã cũ như TK01, TK02 vẫn được tính.
    public static string MaTuanTu(string tienTo, IEnumerable<string> dangCo)
    {
        var tatCa = dangCo.ToHashSet(StringComparer.OrdinalIgnoreCase);
        int so = tatCa
            .Where(x => x.Length > tienTo.Length && x.StartsWith(tienTo, StringComparison.OrdinalIgnoreCase))
            .Select(x => int.TryParse(x.AsSpan(tienTo.Length), System.Globalization.NumberStyles.None, null, out var n) ? n : 0)
            .DefaultIfEmpty(0).Max() + 1;
        while (tatCa.Contains($"{tienTo}{so:D4}")) so++;
        return $"{tienTo}{so:D4}";
    }

    public static string MaMoi()
    {
        return Guid.NewGuid().ToString("N");
    }
}