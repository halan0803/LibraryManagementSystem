using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Exceptions;

namespace LibraryManagementSystem.WinForms;

internal sealed class NhapLieu : Form
{
    public string? MaDauSach { get; private set; }
    public Dictionary<string,object>? Conditions { get; private set; }
    public object? KetQua { get; private set; }
    public NhapLieu(TacVu task, PhienLamViec session, Dictionary<string,string> initial, System.Data.DataTable? existing = null)
    {
        Text = task.Ten;
        Font = AppTheme.Body;
        ForeColor = AppTheme.Ink;
        BackColor = AppTheme.Surface;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96,96);
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(480, 300);
        ClientSize = new Size(570, Math.Clamp(task.Truong.Length * 62 + 120, 250, 560));
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(14,10,14,10),
            FlowDirection = FlowDirection.RightToLeft, BackColor = Color.FromArgb(248,250,252) };
        AppTheme.Vien(footer, tren: true);
        var ok = AppTheme.Button(task.Ghi ? "Xác nhận" : "Xem kết quả", KieuNut.Chinh);
        var cancel = AppTheme.Button("Hủy");
        cancel.DialogResult = DialogResult.Cancel;
        footer.Controls.Add(ok);
        footer.Controls.Add(cancel);
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Padding = new Padding(24,16,24,16) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var controls = new Dictionary<string,Control>();
        foreach (var spec in task.Truong)
        {
            var name = spec.TrimStart('?');
            layout.Controls.Add(new Label { Text = spec.StartsWith('?') ? name + " (tùy chọn)" : name + " *",
                AutoSize = true, Font = AppTheme.Strong, Margin = new Padding(3,12,3,4) });
            // Ô đầu của tác vụ tạo mới là mã của chính đối tượng mới: phải gõ, không chọn từ danh sách.
            bool maMoi = spec == task.Truong[0] && (task.Ten.StartsWith("Lưu ") || task.Ten is "Thêm đầu sách" or "Nhập cuốn" or "Sửa đầu sách");
            var c = DuLieuNhap.TaoO(name, session, chon: !maMoi);
            bool coSan = initial.TryGetValue(name, out var value) && value.Length > 0;
            if (coSan) DuLieuNhap.DienSan(c, value!);
            c.AccessibleName = name;
            if (initial.ContainsKey("Khóa mã") && spec == task.Truong[0] && c is TextBox code)
                code.ReadOnly = true;
            // Mã lấy từ dòng đang chọn chỉ để xem, không cho sửa nhầm.
            if (coSan && MaTheoDong.Contains(name))
            {
                if (c is TextBox box) box.ReadOnly = true; else c.Enabled = false;
            }
            c.Dock = DockStyle.Top;
            if (c is TextBox tb) tb.BorderStyle = BorderStyle.FixedSingle;
            controls.Add(name, c);
            layout.Controls.Add(c);
            if (DuLieuNhap.GoiY(name) is { } goiY)
                layout.Controls.Add(new Label { Text = goiY, AutoSize = true, ForeColor = AppTheme.Muted, Font = AppTheme.Small,
                    MaximumSize = new Size(500, 0), Margin = new Padding(3, 2, 3, 4) });
        }
        if (controls.Count == 0) layout.Controls.Add(new Label { AutoSize = true, Text = task.Ten + "?" });
        scroll.Controls.Add(layout);
        Controls.Add(scroll);
        Controls.Add(footer);
        AcceptButton = ok;
        CancelButton = cancel;
        var errors = new ErrorProvider(this) { BlinkStyle = ErrorBlinkStyle.NeverBlink };
        Disposed += (_,_) => errors.Dispose();
        ok.Click += (_, _) =>
        {
            try
            {
                var f = new DuLieuNhap(controls, Guid.NewGuid().ToString());
                errors.Clear();
                foreach (var spec in task.Truong.Where(s => !s.StartsWith('?')))
                {
                    if (f.TuyChon(spec) != null) continue;
                    errors.SetError(controls[spec], "Vui lòng nhập " + spec.ToLowerInvariant());
                    controls[spec].Focus();
                    return;
                }
                if (existing != null && existing.Rows.Cast<System.Data.DataRow>().Any(r =>
                    string.Equals(r[0].ToString(),f[task.Truong[0]],StringComparison.OrdinalIgnoreCase)))
                    throw new ArgumentException("Mã này đã tồn tại. Hãy chọn dòng và dùng chức năng sửa.");
                if (task.Ten == "Cuốn sách") MaDauSach = f.TuyChon("Mã đầu sách");
                // Chỉ hỏi lại với thao tác khó hoàn tác (tiền, mất sách, khóa, đóng hồ sơ...), và nói rõ sẽ làm gì.
                if (task.Ghi && !KhongCanHoi.Contains(task.Ten) && !task.Ten.StartsWith("Lưu ") &&
                    MessageBox.Show(this, TomTat(task, controls), "Xác nhận",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                KetQua = task.Chay(f);
                if (!task.Ghi)
                    Conditions = controls.ToDictionary(pair => pair.Key,pair => pair.Value switch {
                        DateTimePicker date => (object)date.Value,
                        CheckBox check => check.Checked,
                        _ => f.TuyChon(pair.Key) ?? ""
                    });
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) when (ex is NghiepVuException or ArgumentException or FormatException or OverflowException or IOException)
            {
                GoiYLoi.Hien(this, ex, task.Ten);
            }
        };
    }

    private static readonly HashSet<string> MaTheoDong = ["Mã dòng mượn", "Mã sự cố", "Mã đợt", "Mã đăng ký", "Mã khoản",
        "Mã thông báo", "Mã tài khoản", "Mã thẻ cũ", "Mã thẻ", "Mã cuốn", "Mã độc giả", "Mã dòng nguồn"];

    private static readonly HashSet<string> KhongCanHoi = ["Thêm đầu sách", "Sửa đầu sách", "Nhập cuốn", "Chuyển kệ",
        "Đăng ký chờ", "Gia hạn lượt mượn", "Gửi lại thông báo", "Nhắc quá hạn", "Xét lượt hết hạn", "Cấp thẻ"];

    private static string TomTat(TacVu task, Dictionary<string,Control> controls)
    {
        var dong = controls
            .Select(x => (Ten: x.Key, GiaTri: DuLieuNhap.HienThi(x.Value)))
            .Where(x => x.GiaTri.Length > 0)
            .Select(x => $"   • {x.Ten.Replace(" (cách nhau bằng dấu phẩy)", "")}: {x.GiaTri}");
        return $"Bạn sắp thực hiện: {task.Ten}\r\n\r\n{string.Join("\r\n", dong)}\r\n\r\nThao tác này được ghi nhật ký và có thể không hoàn tác được. Tiếp tục?";
    }
}