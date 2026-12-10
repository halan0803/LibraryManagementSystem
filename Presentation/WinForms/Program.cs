using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Exceptions;
using FormsApp = System.Windows.Forms.Application;

namespace LibraryManagementSystem.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        FormsApp.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        FormsApp.EnableVisualStyles();
        FormsApp.SetCompatibleTextRenderingDefault(false);
        try
        {
            var boot = new AppBootstrapper(AppContext.BaseDirectory);
            var path = Path.Combine(AppContext.BaseDirectory, "Data", "demo-thu-vien.json");
            using var app = KhoiTaoDemo.Mo(boot, path);
            while (true)
            {
                using var login = new DangNhap(app);
                if (login.ShowDialog() != DialogResult.OK || login.Phien is not { } session) break;
                try { using var main = new ThuVien(app, session); main.ShowDialog(); }
                finally { app.TaiKhoan.DangXuat(session); }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Không thể mở thư viện", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

internal sealed class DangNhap : Form
{
    public PhienLamViec? Phien { get; private set; }
    public DangNhap(NghiepVuMuon app)
    {
        Text = "Đăng nhập • Quản lý thư viện";
        Font = SystemFonts.MessageBoxFont!;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        var panel = new TableLayoutPanel { AutoSize = true, Padding = new Padding(32), ColumnCount = 1 };
        var user = new TextBox { Width = 320 };
        var password = new TextBox { Width = 320, UseSystemPasswordChar = true };
        var submit = new Button { Text = "Đăng nhập", AutoSize = true, Padding = new Padding(10, 4, 10, 4) };
        foreach (Control control in new Control[] {
            new Label { Text = "Quản lý thư viện", AutoSize = true, Font = new Font(Font.FontFamily, 18, FontStyle.Bold) },
            new Label { Text = "Tên đăng nhập", AutoSize = true }, user,
            new Label { Text = "Mật khẩu", AutoSize = true }, password, submit })
        {
            control.Margin = new Padding(4, 5, 4, 5);
            panel.Controls.Add(control);
        }
        Controls.Add(panel);
        AcceptButton = submit;
        Shown += (_, _) => user.Focus();
        submit.Click += (_, _) =>
        {
            try { Phien = app.TaiKhoan.DangNhap(user.Text.Trim(), password.Text); DialogResult = DialogResult.OK; }
            catch (NghiepVuException ex)
            {
                MessageBox.Show(this, ex.Message, "Đăng nhập", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                password.SelectAll();
                password.Focus();
            }
        };
    }
}