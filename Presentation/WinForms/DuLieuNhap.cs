using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Enums;
using System.Globalization;

namespace LibraryManagementSystem.WinForms;

internal sealed class DuLieuNhap(Dictionary<string, Control> controls, string id)
{
    public string Id => id;
    public string this[string key] => TuyChon(key) ?? throw new ArgumentException("Vui lòng nhập " + key.ToLower() + ".");
    public string? TuyChon(string key)
    {
        string? value = controls[key] switch {
            CheckBox check => check.Checked.ToString(),
            ComboBox combo => combo.SelectedItem?.ToString(),
            var control => control.Text.Trim()
        };
        return string.IsNullOrEmpty(value) ? null : value;
    }
    public bool Co(string key) => ((CheckBox)controls[key]).Checked;
    public DateOnly Ngay(string key) => DateOnly.FromDateTime(((DateTimePicker)controls[key]).Value);
    public TinhTrangSach TinhTrang() => Enum.Parse<TinhTrangSach>(this["Tình trạng"]);
    public string[] CacMa(string key) => this[key].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    public decimal SoTien(string key) => DocTien(this[key]);
    public decimal? GiaBia() => TuyChon("Giá bìa") is string value ? DocTien(value) : null;

    // Nhập tiền theo đơn vị đồng, dấu phẩy dùng cho phần thập phân.
    private static decimal DocTien(string value)
    {
        if (decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.GetCultureInfo("vi-VN"), out var amount))
            return amount;
        throw new ArgumentException("Số tiền phải là số không âm. Ví dụ: 15000.");
    }

    public TienThu[] CacKhoanThu() => this["Khoản thu và số tiền"]
        .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(item =>
        {
            var parts = item.Split('=', StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || parts[0].Length == 0)
                throw new ArgumentException("Nhập theo mẫu MA1=15000; MA2=10000.");
            return new TienThu(parts[0], DocTien(parts[1]));
        }).ToArray();

    public static Control TaoO(string name, PhienLamViec session)
    {
        if (name is "Ngày nhận" or "Từ ngày" or "Đến ngày")
            return new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy",
                Value = name == "Từ ngày" ? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1) : DateTime.Today };
        if (name is "Chỉ cuốn sẵn sàng" or "Hỏng đã có khi giao" or "Tiếp tục chờ")
            return new CheckBox { Text = "Có", AutoSize = true };
        string[] choices = name switch {
            "Loại độc giả" => Enum.GetNames<LoaiDocGia>(), "Tình trạng" => Enum.GetNames<TinhTrangSach>(),
            "Số ngày mở cửa" => ["3", "5", "7"], _ => []
        };
        if (choices.Length > 0)
        {
            var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            combo.FormattingEnabled = true;
            combo.Format += (_,e) => e.Value = AppTheme.Caption(e.ListItem?.ToString() ?? "");
            combo.Items.AddRange(choices);
            combo.SelectedIndex = 0;
            return combo;
        }
        var text = new TextBox();
        if (name == "Mã độc giả" && session.MaDocGia is string ma) { text.Text = ma; text.ReadOnly = true; }
        text.PlaceholderText = name switch {
            "Khoản thu và số tiền" => "MA1=15000; MA2=10000", "Mã thẻ" => "Ví dụ: THE01",
            "Mã độc giả" => "Ví dụ: DG01", "Mã cuốn (cách nhau bằng dấu phẩy)" => "C01, C02",
            "Mã dòng mượn" => "Chọn dòng trong Lượt đang mượn", _ => "" };
        return text;
    }
}