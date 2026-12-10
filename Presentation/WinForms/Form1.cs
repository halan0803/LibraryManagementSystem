using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Exceptions;
using LibraryManagementSystem.Domain.Enums;

namespace LibraryManagementSystem.WinForms;

public partial class Form1 : Form
{
    private readonly NghiepVuMuon nghiepVu;
    private readonly PhienLamViec phien;

    private readonly DataGridView bangDauSach = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        Visible = false
    };

    public Form1(NghiepVuMuon nghiepVu, PhienLamViec phien)
    {
        InitializeComponent();
        this.nghiepVu = nghiepVu;
        this.phien = phien;

        ClientSize = new Size(850, 450);

        var btnDanhMuc = new Button
        {
            Text = "Danh mục và vị trí",
            AutoSize = true
        };

        var btnDangXuat = new Button
        {
            Text = "Đăng xuất",
            AutoSize = true
        };

        var thanhChucNang = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(8)
        };

        thanhChucNang.Controls.Add(btnDanhMuc);
        thanhChucNang.Controls.Add(btnDangXuat);

        Controls.Add(bangDauSach);
        Controls.Add(thanhChucNang);

        btnDanhMuc.Click += (_, _) => HienDanhSachDauSach();
        bangDauSach.CellDoubleClick += KhiChonDauSach;
        btnDangXuat.Click += (_, _) => Close();
    }

    private void HienDanhSachDauSach()
    {
        try
        {
            var danhSach = nghiepVu.Sach.DanhSachDauSach(phien);

            bangDauSach.DataSource = danhSach.Select(sach => new
            {
                sach.MaDauSach,
                sach.TenSach,
                sach.PhienBan,
                sach.NgonNgu
            }).ToList();

            bangDauSach.Columns["MaDauSach"]!.HeaderText = "Mã đầu sách";
            bangDauSach.Columns["TenSach"]!.HeaderText = "Tên sách";
            bangDauSach.Columns["PhienBan"]!.HeaderText = "Phiên bản";
            bangDauSach.Columns["NgonNgu"]!.HeaderText = "Ngôn ngữ";
            bangDauSach.Columns["TenSach"]!.FillWeight = 220;
            bangDauSach.Visible = true;
        }
        catch (NghiepVuException ex)
        {
            MessageBox.Show(this, ex.Message, "Danh mục sách",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void KhiChonDauSach(object? sender, DataGridViewCellEventArgs e)
    {
        // Nhấp vào tiêu đề cột hoặc tiêu đề hàng thì bỏ qua.
        if (e.RowIndex < 0 || e.ColumnIndex < 0)
            return;

        var dong = bangDauSach.Rows[e.RowIndex];
        if (dong.Cells["MaDauSach"].Value is not string maDauSach)
            return;

        var tenSach = dong.Cells["TenSach"].Value?.ToString();

        try
        {
            var cacCuon = nghiepVu.Sach.DanhSachCuon(phien)
                .Where(cuon => cuon.MaDauSach == maDauSach)
                .OrderBy(cuon => cuon.MaCuon)
                .Select(cuon => new
                {
                    cuon.MaCuon,
                    cuon.PhienBanDuLieu,
                    cuon.TrangThaiLuuThong,
                    cuon.TinhTrangVatLy,
                    MaKe = cuon.MaKe ?? "Chưa xếp kệ"
                })
                .ToList();

            if (cacCuon.Count == 0)
            {
                MessageBox.Show(this, $"Đầu sách {maDauSach} chưa có cuốn nào.",
                    "Danh sách cuốn sách");
                return;
            }

            using var cuaSo = new Form
            {
                Text = $"{maDauSach} – {tenSach} ({cacCuon.Count} cuốn)",
                StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(700, 300)
            };

            var bangCuon = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            cuaSo.Controls.Add(bangCuon);
            bangCuon.DataSource = cacCuon;
            bangCuon.Columns["MaCuon"]!.HeaderText = "Mã cuốn";
            bangCuon.Columns["TrangThaiLuuThong"]!.HeaderText = "Trạng thái lưu thông";
            bangCuon.Columns["TinhTrangVatLy"]!.HeaderText = "Tình trạng vật lý";
            bangCuon.Columns["MaKe"]!.HeaderText = "Mã kệ";

            bangCuon.Columns["PhienBanDuLieu"]!.Visible = false;
            bangCuon.MultiSelect = false;

            if (phien.VaiTro == VaiTro.ThuThu)
            {
                var lblMaThe = new Label
                {
                    Text = "Mã thẻ thư viện",
                    AutoSize = true,
                    Anchor = AnchorStyles.Left
                };

                var txtMaThe = new TextBox
                {
                    Width = 125,
                    PlaceholderText = "Ví dụ: THE01"
                };

                var btnLapPhieu = new Button
                {
                    Text = "Lập phiếu mượn",
                    AutoSize = true
                };

                var thanhMuon = new FlowLayoutPanel
                {
                    Dock = DockStyle.Bottom,
                    AutoSize = true,
                    Padding = new Padding(8)
                };

                thanhMuon.Controls.Add(lblMaThe);
                thanhMuon.Controls.Add(txtMaThe);
                thanhMuon.Controls.Add(btnLapPhieu);
                cuaSo.Controls.Add(thanhMuon);

                btnLapPhieu.Click += (_, _) =>
                {
                    string maThe = txtMaThe.Text.Trim();

                    if (maThe.Length == 0)
                    {
                        MessageBox.Show(cuaSo, "Vui lòng nhập mã thẻ thư viện.");
                        txtMaThe.Focus();
                        return;
                    }

                    var dong = bangCuon.CurrentRow;
                    if (dong?.Cells["MaCuon"].Value is not string maCuon ||
                        dong.Cells["PhienBanDuLieu"].Value is not long phienBan)
                    {
                        MessageBox.Show(cuaSo, "Vui lòng chọn một cuốn sách trong bảng.");
                        return;
                    }

                    try
                    {
                        var bienNhan = nghiepVu.MuonTra.LapPhieuMuon(
                            phien,
                            Guid.NewGuid().ToString(),
                            maThe,
                            new[] { new CuonMuon(maCuon, phienBan) });

                        MessageBox.Show(cuaSo,
                            $"Đã cho mượn cuốn {maCuon}.\n" +
                            $"Mã phiếu: {bienNhan.MaPhieu}\n" +
                            $"Hạn trả: {bienNhan.HanTra:dd/MM/yyyy}",
                            "Lập phiếu thành công");

                        cuaSo.Close();
                    }
                    catch (NghiepVuException ex)
                    {
                        MessageBox.Show(cuaSo, ex.Message, "Không thể lập phiếu",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                };
            }

            if (phien.VaiTro is VaiTro.ThuThu or VaiTro.DocGia)
            {
                var btnGiaHan = new Button
                {
                    Text = "Gia hạn cuốn đang chọn",
                    Dock = DockStyle.Top,
                    AutoSize = true
                };

                cuaSo.Controls.Add(btnGiaHan);

                btnGiaHan.Click += (_, _) =>
                {
                    var dong = bangCuon.CurrentRow;

                    if (dong?.Cells["MaCuon"].Value is not string maCuon)
                    {
                        MessageBox.Show(cuaSo, "Vui lòng chọn một cuốn sách.");
                        return;
                    }

                    if (dong.Cells["TrangThaiLuuThong"].Value
                        is not TrangThaiCuonSach.DangMuon)
                    {
                        MessageBox.Show(cuaSo, $"Cuốn {maCuon} hiện không ở trạng thái đang mượn.");
                        return;
                    }

                    MoCuaSoGiaHan(cuaSo, maCuon);
                };
            }

            cuaSo.ShowDialog(this);
        }
        catch (NghiepVuException ex)
        {
            MessageBox.Show(this, ex.Message, "Danh sách cuốn sách",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void MoCuaSoGiaHan(Form cuaSoCha, string maCuon)
    {
        using var form = new Form
        {
            Text = $"Gia hạn cuốn {maCuon}",
            StartPosition = FormStartPosition.CenterParent,
            AutoSize = false,
            ClientSize = new Size(600, 360),
            MinimumSize = new Size(500, 320),
            FormBorderStyle = FormBorderStyle.Sizable,
            MaximizeBox = true,
            MinimizeBox = false
        };

        var boCuc = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(24)
        };

        var txtMaDocGia = new TextBox
        {
            Width = 210,
            PlaceholderText = "Ví dụ: DG01",
            Text = phien.MaDocGia ?? "",
            ReadOnly = phien.VaiTro == VaiTro.DocGia
        };

        var cboSoNgay = new ComboBox
        {
            Width = 100,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        cboSoNgay.Items.AddRange(new object[] { 3, 5, 7 });
        cboSoNgay.SelectedIndex = 0;

        var btnXacNhan = new Button { Text = "Xác nhận gia hạn", AutoSize = true };

        boCuc.Controls.Add(new Label { Text = "Mã độc giả", AutoSize = true });
        boCuc.Controls.Add(txtMaDocGia);
        boCuc.Controls.Add(new Label { Text = "Số ngày mở cửa được cộng thêm", AutoSize = true });
        boCuc.Controls.Add(cboSoNgay);
        var thanhNut = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(12)
        };

        btnXacNhan.Padding = new Padding(12, 4, 12, 4);
        thanhNut.Controls.Add(btnXacNhan);

        form.Controls.Add(boCuc);
        form.Controls.Add(thanhNut);
        form.AcceptButton = btnXacNhan;

        btnXacNhan.Click += (_, _) =>
        {
            string maDocGia = txtMaDocGia.Text.Trim();

            if (maDocGia.Length == 0)
            {
                MessageBox.Show(form, "Vui lòng nhập mã độc giả.");
                txtMaDocGia.Focus();
                return;
            }

            try
            {
                var nghiaVu = nghiepVu.TraCuuThongKe.XemNghiaVu(phien, maDocGia);
                var dongMuon = nghiaVu.LichSuMuon.FirstOrDefault(dong =>
                    dong.MaCuon == maCuon && dong.TrangThai == TrangThaiMuon.DangMuon);

                if (dongMuon is null)
                {
                    MessageBox.Show(form, $"Độc giả {maDocGia} không có lượt đang mượn cuốn {maCuon}.");
                    return;
                }

                int soNgay = (int)cboSoNgay.SelectedItem!;
                var hanCu = dongMuon.HanTra;
                var hanMoi = nghiepVu.GiaHan.GiaHan(
                    phien, Guid.NewGuid().ToString(), dongMuon.MaDong, soNgay);

                MessageBox.Show(form,
                    $"Đã gia hạn cuốn {maCuon} cho độc giả {maDocGia}.\n" +
                    $"Hạn cũ: {hanCu:dd/MM/yyyy}\n" +
                    $"Hạn mới: {hanMoi:dd/MM/yyyy}",
                    "Gia hạn thành công");

                form.Close();
            }
            catch (NghiepVuException ex)
            {
                MessageBox.Show(form, ex.Message, "Không thể gia hạn",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        form.ShowDialog(cuaSoCha);
    }
}