using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Exceptions;

namespace LibraryManagementSystem.WinForms;

internal sealed class NhapLieu : Form
{
    public object? KetQua { get; private set; }
    public NhapLieu(TacVu task, PhienLamViec session, Dictionary<string,string> initial)
    {
        Text = task.Ten;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(480, 300);
        ClientSize = new Size(570, Math.Clamp(task.Truong.Length * 62 + 120, 250, 560));
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(10),
            FlowDirection = FlowDirection.RightToLeft };
        var ok = new Button { AutoSize = true, Text = task.Ghi ? "Xác nhận" : "Xem kết quả", Padding = new Padding(8,3,8,3) };
        var cancel = new Button { AutoSize = true, Text = "Hủy", DialogResult = DialogResult.Cancel, Padding = ok.Padding };
        footer.Controls.Add(ok);
        footer.Controls.Add(cancel);
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Padding = new Padding(18) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var controls = new Dictionary<string,Control>();
        foreach (var spec in task.Truong)
        {
            var name = spec.TrimStart('?');
            layout.Controls.Add(new Label { Text = spec.StartsWith('?') ? name + " (tùy chọn)" : name,
                AutoSize = true, Margin = new Padding(3,8,3,3) });
            var c = DuLieuNhap.TaoO(name, session);
            if (initial.TryGetValue(name, out var value) && c is TextBox { ReadOnly: false }) c.Text = value;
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
        ok.Click += (_, _) =>
        {
            try
            {
                var f = new DuLieuNhap(controls, Guid.NewGuid().ToString());
                foreach (var spec in task.Truong.Where(s => !s.StartsWith('?'))) _ = f[spec];
                KetQua = task.Chay(f);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) when (ex is NghiepVuException or ArgumentException or FormatException or OverflowException or IOException)
            {
                MessageBox.Show(this, ex.Message, task.Ten, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
    }
}