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
        BackColor = AppTheme.Canvas;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96,96);
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(480, 300);
        ClientSize = new Size(570, Math.Clamp(task.Truong.Length * 62 + 120, 250, 560));
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(10),
            FlowDirection = FlowDirection.RightToLeft };
        var ok = AppTheme.Button(task.Ghi ? "Xác nhận" : "Xem kết quả", AppTheme.Primary);
        var cancel = AppTheme.Button("Hủy");
        cancel.DialogResult = DialogResult.Cancel;
        footer.Controls.Add(ok);
        footer.Controls.Add(cancel);
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Padding = new Padding(18) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var controls = new Dictionary<string,Control>();
        foreach (var spec in task.Truong)
        {
            var name = spec.TrimStart('?');
            layout.Controls.Add(new Label { Text = spec.StartsWith('?') ? name + " (tùy chọn)" : name + " *",
                AutoSize = true, Margin = new Padding(3,8,3,3) });
            var c = DuLieuNhap.TaoO(name, session);
            if (initial.TryGetValue(name, out var value) && c is TextBox { ReadOnly: false }) c.Text = value;
            c.AccessibleName = name;
            if (initial.ContainsKey("Khóa mã") && spec == task.Truong[0] && c is TextBox code)
                code.ReadOnly = true;
            c.Dock = DockStyle.Top;
            controls.Add(name, c);
            layout.Controls.Add(c);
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
                if (task.Ghi && MessageBox.Show(this, $"Xác nhận thao tác “{task.Ten}”?", "Xác nhận",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                KetQua = task.Chay(f);
                if (!task.Ghi)
                    Conditions = controls.ToDictionary(pair => pair.Key,pair => pair.Value switch {
                        DateTimePicker date => (object)date.Value,
                        CheckBox check => check.Checked,
                        var input => input.Text
                    });
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) when (ex is NghiepVuException or ArgumentException or FormatException or OverflowException or IOException)
            {
                MessageBox.Show(this, ex.Message, task.Ten, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
    }
}