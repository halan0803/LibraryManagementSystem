using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Enums;
using System.Globalization;

namespace LibraryManagementSystem.WinForms;

// Một mục trong ô chọn: hiển thị "Mã · Tên" nhưng giá trị gửi cho Service vẫn là mã.
internal sealed record LuaChon(string Ma, string Ten)
{
    public override string ToString() => Ten.Length == 0 || Ten == Ma ? Ma : $"{Ma} · {Ten}";
}

internal sealed class DuLieuNhap(Dictionary<string, Control> controls, string id)
{
    public string Id => id;
    public string this[string key] => TuyChon(key) ?? throw new ArgumentException("Vui lòng nhập " + key.ToLower() + ".");
    public string? TuyChon(string key)
    {
        string? value = controls[key] switch {
            CheckBox check => check.Checked.ToString(),
            CheckedListBox list => string.Join(",", list.CheckedItems.OfType<LuaChon>().Select(x => x.Ma)),
            ComboBox { DropDownStyle: ComboBoxStyle.DropDown } combo => MaTuO(combo),
            ComboBox combo => combo.SelectedItem?.ToString(),
            var control => control.Text.Trim()
        };
        return string.IsNullOrEmpty(value) ? null : value;
    }

    // Ô chọn cho phép gõ: nhận mục đã chọn, hoặc chữ trùng một mục, hoặc mã gõ tay (quét mã vạch).
    public static string MaTuO(ComboBox combo)
    {
        if (combo.SelectedItem is LuaChon chon && combo.Text == chon.ToString()) return chon.Ma;
        var text = combo.Text.Trim();
        if (combo.Tag is LuaChon[] tatCa && tatCa.FirstOrDefault(x => x.ToString() == text) is { } khop) return khop.Ma;
        return text;
    }

    // Form chính cung cấp danh sách để chọn theo tên trường (lấy từ các Service có sẵn).
    public static Func<string, IReadOnlyList<LuaChon>>? NguonLuaChon { get; set; }
    public bool Co(string key) => ((CheckBox)controls[key]).Checked;
    public DateOnly Ngay(string key) => DateOnly.FromDateTime(((DateTimePicker)controls[key]).Value);
    public TinhTrangSach TinhTrang() => Enum.Parse<TinhTrangSach>(this["Tình trạng"]);
    public string[] CacMa(string key) => this[key].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    public decimal SoTien(string key) => DocTien(this[key]);
    public decimal? GiaBia() => TuyChon("Giá bìa") is string value ? DocTien(value) : null;

    // Nhập tiền theo đơn vị đồng: chấp nhận "15000", "15.000" (dấu chấm phân cách nghìn) và "15.000đ".
    // Dấu phẩy dùng cho phần thập phân theo cách viết của Việt Nam.
    public static decimal DocTien(string value)
    {
        var text = value.Trim().TrimEnd('đ', 'Đ', ' ').Replace(" ", "");
        if (decimal.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands,
                CultureInfo.GetCultureInfo("vi-VN"), out var amount) && amount >= 0)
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

    // Form chính gán hàm này từ IDongHo để mọi ô ngày dùng cùng đồng hồ với tầng nghiệp vụ.
    public static Func<DateOnly>? HomNay { get; set; }

    // Câu giải thích ngắn hiện dưới các ô có tên khó hiểu với người mới.
    public static string? GoiY(string name) => name switch
    {
        "Số ngày mở cửa" => "Số ngày thư viện mở cửa được cộng thêm vào hạn trả (mỗi lượt chỉ gia hạn một lần).",
        "Căn cứ" => "Ghi ngắn lý do hoặc chứng từ, ví dụ: \"Thu tiền mặt tại quầy\", \"Biên bản số 12\".",
        "Minh chứng" or "Minh chứng nếu hỏng" or "Bằng chứng" => "Mô tả tình trạng hoặc số chứng từ để đối chiếu về sau.",
        "Khoản thu và số tiền" => "Đã điền sẵn khoản và số còn nợ. Có thể sửa số tiền; nhiều khoản cách nhau bằng dấu chấm phẩy.",
        "Mã cuốn (cách nhau bằng dấu phẩy)" => "Mẹo: dùng Quầy lưu thông (F2) để quét từng cuốn thay vì gõ.",
        "Hỏng đã có khi giao" => "Tích nếu hư hỏng đã ghi nhận từ lúc cho mượn (độc giả không phải bồi thường).",
        "Tiếp tục chờ" => "Tích để tiếp tục chờ bản sách thay thế; bỏ tích để rời hàng chờ.",
        "Mã phê duyệt" or "Mã duyệt thanh lý" => "Mã do quản lý nhận được khi duyệt (hiện ở thanh trạng thái sau khi duyệt).",
        _ => null
    };

    public static Control TaoO(string name, PhienLamViec session, DateOnly? homNay = null, bool chon = true)
    {
        homNay ??= HomNay?.Invoke();
        // Chọn từ danh sách thay vì gõ mã (trừ khi độc giả tự thao tác trên hồ sơ của mình).
        if (chon && !(name == "Mã độc giả" && session.MaDocGia != null)
            && NguonLuaChon?.Invoke(name) is { Count: > 0 } items)
            return name.Contains("cách nhau bằng dấu phẩy") ? TaoDanhSachTich(items) : TaoOChon(items);
        if (name is "Ngày nhận" or "Từ ngày" or "Đến ngày")
        {
            // Lấy ngày từ IDongHo của hệ thống (truyền từ form chính), chỉ dùng giờ máy khi không có.
            var today = (homNay ?? DateOnly.FromDateTime(DateTime.Today)).ToDateTime(TimeOnly.MinValue);
            return new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy",
                Value = name == "Từ ngày" ? new DateTime(today.Year, today.Month, 1) : today };
        }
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
            combo.Format += (_,e) => e.Value = name == "Số ngày mở cửa" ? $"{e.ListItem} ngày" : AppTheme.Caption(e.ListItem?.ToString() ?? "");
            combo.Items.AddRange(choices);
            combo.SelectedIndex = 0;
            return combo;
        }
        var text = new TextBox { UseSystemPasswordChar = name.StartsWith("Mật khẩu") };
        if (name == "Mã độc giả" && session.MaDocGia is string ma) { text.Text = ma; text.ReadOnly = true; }
        text.PlaceholderText = name switch {
            "Khoản thu và số tiền" => "MA1=15000; MA2=10000", "Mã thẻ" => "Ví dụ: THE0001",
            "Mã độc giả" => "Ví dụ: DG0001", "Mã cuốn (cách nhau bằng dấu phẩy)" => "C01, C02",
            "Mã dòng mượn" => "Chọn dòng trong Lượt đang mượn", "Mật khẩu" => "Ít nhất 8 ký tự",
            "Giá định" or "Giá bìa" => "Ví dụ: 150.000", _ => "" };
        return text;
    }

    // Ô chọn có gõ để lọc: gõ một phần mã hoặc tên, danh sách chỉ còn các mục chứa chữ đó.
    private static ComboBox TaoOChon(IReadOnlyList<LuaChon> items)
    {
        var all = items.ToArray();
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, Tag = all, MaxDropDownItems = 12 };
        combo.Items.AddRange(all);
        bool dangLoc = false;
        combo.TextUpdate += (_, _) =>
        {
            if (dangLoc) return;
            dangLoc = true;
            try
            {
                var text = combo.Text;
                var khop = all.Where(x => x.ToString().Contains(text.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToArray();
                combo.BeginUpdate();
                combo.Items.Clear();
                combo.Items.AddRange(khop.Length > 0 ? khop : all);
                combo.EndUpdate();
                combo.DroppedDown = text.Length > 0 && khop.Length > 0;
                combo.Text = text;
                combo.SelectionStart = text.Length;
                Cursor.Current = Cursors.Default;
            }
            finally { dangLoc = false; }
        };
        return combo;
    }

    private static CheckedListBox TaoDanhSachTich(IReadOnlyList<LuaChon> items)
    {
        var list = new CheckedListBox { CheckOnClick = true, Height = 150, IntegralHeight = false };
        list.Items.AddRange(items.ToArray());
        return list;
    }

    // Điền sẵn giá trị (thường lấy từ dòng đang chọn) vào ô, đúng theo loại ô.
    public static void DienSan(Control c, string value)
    {
        switch (c)
        {
            case CheckedListBox list:
                var ma = value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < list.Items.Count; i++)
                    if (list.Items[i] is LuaChon x && ma.Contains(x.Ma)) list.SetItemChecked(i, true);
                break;
            case ComboBox { DropDownStyle: ComboBoxStyle.DropDown } combo:
                var item = combo.Items.OfType<LuaChon>().FirstOrDefault(x => string.Equals(x.Ma, value, StringComparison.OrdinalIgnoreCase));
                if (item != null) combo.SelectedItem = item; else combo.Text = value;
                break;
            case ComboBox combo when combo.Items.Contains(value):
                combo.SelectedItem = value;
                break;
            case TextBox { ReadOnly: false } text:
                text.Text = value;
                break;
        }
    }

    // Chữ hiển thị của một ô, dùng cho câu xác nhận tóm tắt.
    public static string HienThi(Control c) => c switch
    {
        CheckBox check => check.Checked ? "Có" : "Không",
        CheckedListBox list => string.Join(", ", list.CheckedItems.OfType<LuaChon>().Select(x => x.ToString())),
        DateTimePicker date => date.Value.ToString("dd/MM/yyyy"),
        TextBox { UseSystemPasswordChar: true } => "••••••••",
        ComboBox { DropDownStyle: ComboBoxStyle.DropDownList } combo => AppTheme.Caption(combo.SelectedItem?.ToString() ?? ""),
        _ => c.Text.Trim()
    };
}