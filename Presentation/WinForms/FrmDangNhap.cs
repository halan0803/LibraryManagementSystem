using System.Drawing;
using System.Windows.Forms;
using LibraryManagementSystem.Domain.Exceptions;

namespace LibraryManagementSystem.WinForms;

public class FrmDangNhap : Form
{
    private readonly TextBox txtTenDangNhap = new();
    private readonly TextBox txtMatKhau = new();

    private readonly NghiepVuMuon nghiepVu;

    public FrmDangNhap(NghiepVuMuon nghiepVu)
    {
        this.nghiepVu = nghiepVu;
        Text = "Đăng nhập – Hệ thống quản lý thư viện";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(420, 250);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;

        var boCuc = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24),
            ColumnCount = 1,
            RowCount = 5
        };

        var lblTenDangNhap = new Label { Text = "Tên đăng nhập", AutoSize = true };
        var lblMatKhau = new Label { Text = "Mật khẩu", AutoSize = true };
        var btnDangNhap = new Button { Text = "Đăng nhập", AutoSize = true };

        txtTenDangNhap.Dock = DockStyle.Fill;
        txtMatKhau.Dock = DockStyle.Fill;
        txtMatKhau.UseSystemPasswordChar = true;

        boCuc.Controls.Add(lblTenDangNhap, 0, 0);
        boCuc.Controls.Add(txtTenDangNhap, 0, 1);
        boCuc.Controls.Add(lblMatKhau, 0, 2);
        boCuc.Controls.Add(txtMatKhau, 0, 3);
        boCuc.Controls.Add(btnDangNhap, 0, 4);
        Controls.Add(boCuc);

        AcceptButton = btnDangNhap;
        btnDangNhap.Click += KhiBamDangNhap;
        Shown += (_, _) => txtTenDangNhap.Focus();
    }

    private void KhiBamDangNhap(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtTenDangNhap.Text))
        {
            MessageBox.Show(this, "Vui lòng nhập tên đăng nhập.");
            txtTenDangNhap.Focus();
            return;
        }

        if (txtMatKhau.Text.Length == 0)
        {
            MessageBox.Show(this, "Vui lòng nhập mật khẩu.");
            txtMatKhau.Focus();
            return;
        }

        try
        {
            var phien = nghiepVu.TaiKhoan.DangNhap(
                txtTenDangNhap.Text.Trim(),
                txtMatKhau.Text);

            txtMatKhau.Clear();
            Hide();

            try
            {
                using var manHinhChinh = new Form1(nghiepVu, phien);
                manHinhChinh.Text = $"Quản lý thư viện – {phien.VaiTro}";
                manHinhChinh.StartPosition = FormStartPosition.CenterScreen;
                manHinhChinh.ShowDialog();
            }
            finally
            {
                nghiepVu.TaiKhoan.DangXuat(phien);
                Show();
                txtMatKhau.Focus();
            }
        }
        catch (NghiepVuException ex)
        {
            MessageBox.Show(this, ex.Message, "Đăng nhập thất bại",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);

            txtMatKhau.SelectAll();
            txtMatKhau.Focus();
        }
    }
}