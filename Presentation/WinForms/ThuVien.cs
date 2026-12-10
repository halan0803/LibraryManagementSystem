using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Enums;
using LibraryManagementSystem.Domain.Exceptions;

namespace LibraryManagementSystem.WinForms;

internal sealed class ThuVien : Form
{
    private readonly NghiepVuMuon nghiepVu;
    private readonly PhienLamViec session;
    private readonly List<TacVu> tasks;
    private readonly TreeView nav = new() { Dock = DockStyle.Fill, HideSelection = false, ShowLines = false, ItemHeight = 27 };
    private readonly TabControl result = new() { Dock = DockStyle.Fill };
    private readonly Label title = new() { AutoSize = true, Padding = new Padding(6) };
    private readonly FlowLayoutPanel bar = new() { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(5) };
    private TacVu? active;
    private readonly Dictionary<string,TreeNode> nodes = new();

    public ThuVien(NghiepVuMuon app, PhienLamViec user)
    {
        nghiepVu = app;
        session = user;
        tasks = DanhSachTacVu.Tao(app, user);
        Text = "Quản lý thư viện";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(760, 500);
        ClientSize = new Size(1120, 700);
        Font = SystemFonts.MessageBoxFont!;
        var side = new Panel { Dock = DockStyle.Left, Width = 380, Padding = new Padding(8), BackColor = Color.FromArgb(225,239,236) };
        var account = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 55, TextAlign = ContentAlignment.MiddleLeft,
            Text = $"THƯ VIỆN\n{user.MaTaiKhoan}  •  {user.VaiTro switch { VaiTro.DocGia => "Độc giả", VaiTro.ThuThu => "Thủ thư", _ => "Quản lý" }}" };
        var logout = new Button { Dock = DockStyle.Bottom, Text = "Đăng xuất", Height = 36 };
        logout.Click += (_, _) => Close();
        side.Controls.Add(nav);
        side.Controls.Add(account);
        side.Controls.Add(logout);
        var main = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12), BackColor = Color.White };
        title.Dock = DockStyle.Top;
        title.Font = new Font(Font.FontFamily, 17, FontStyle.Bold);
        main.Controls.Add(result);
        main.Controls.Add(bar);
        main.Controls.Add(title);
        var thanhKeo = new Splitter
        {
            Dock = DockStyle.Left,
            Width = 6,
            MinSize = 180,       // Chiều rộng tối thiểu của menu
            MinExtra = 300,      // Phần dành cho nội dung bên phải
            BackColor = Color.Silver
        };

        Controls.Add(main);
        Controls.Add(thanhKeo);
        Controls.Add(side);
        foreach (var group in tasks.GroupBy(t => t.Nhom))
        {
            var node = nav.Nodes.Add(group.Key);
            foreach (var task in group)
            {
                var leaf = node.Nodes.Add(task.Ten);
                leaf.Tag = task;
                nodes.Add(task.Ten, leaf);
            }
        }
        nav.AfterSelect += (_, e) =>
        {
            if (e.Node?.Tag is TacVu task) SelectTask(task);
            else if (e.Node?.FirstNode is TreeNode leaf) { e.Node.Expand(); nav.SelectedNode = leaf; }
        };
        Shown += (_, _) => nav.SelectedNode = nodes["Đầu sách"];
    }
    private void SelectTask(TacVu task)
    {
        active = task;
        title.Text = task.Ten;
        while (result.TabPages.Count > 0) result.TabPages[0].Dispose();
        while (bar.Controls.Count > 0) bar.Controls[0].Dispose();
        void AddButton(string name, Action click)
        {
            var button = new Button { AutoSize = true, Text = name, Padding = new Padding(6,2,6,2) };
            button.Click += (_, _) => click();
            bar.Controls.Add(button);
        }
        AddButton(task.Ghi ? task.Ten : task.Truong.Length > 0 ? "Nhập điều kiện" : "Làm mới", () => Run(task, new()));
        string[] links = task.Ten switch {
            "Đầu sách" => ["Cuốn sách"], "Cuốn sách" => ["Lập phiếu mượn", "Gia hạn lượt mượn", "Nhận trả sách", "Đăng ký chờ", "Chuyển kệ"],
            "Lượt đang mượn" => ["Gia hạn lượt mượn", "Nhận trả sách", "Báo mất"],
            "Danh sách thẻ" => ["Lập phiếu mượn", "Lượt đang mượn"], "Danh sách độc giả" => ["Lịch sử và nghĩa vụ"],
            "Danh sách đăng ký" => ["Hủy đăng ký"], "Các đợt giữ chỗ" => ["Chuyển lượt"],
            "Xem sự cố" => ["Chốt bồi thường", "Chốt phạt mất"], _ => [] };
        foreach (var name in links.Where(nodes.ContainsKey))
            AddButton(name, () => FromRow(name));
        if (!task.Ghi && task.Truong.Length == 0) Run(task, new());
    }

    private void FromRow(string name)
    {
        var grid = result.SelectedTab?.Controls.OfType<DataGridView>().FirstOrDefault();
        if (grid?.CurrentRow == null) { MessageBox.Show(this, "Chọn một dòng dữ liệu trước."); return; }
        var values = new Dictionary<string,string>();
        foreach (DataGridViewCell cell in grid.CurrentRow.Cells)
            if (cell.OwningColumn is { } column) values[BangKetQua.Ten(column.Name)] = cell.Value?.ToString() ?? "";
        if (values.TryGetValue("Mã cuốn", out var copy))
        {
            values["Mã cuốn (cách nhau bằng dấu phẩy)"] = copy;
            if (active?.Ten == "Cuốn sách" && name is ("Gia hạn lượt mượn" or "Nhận trả sách"))
            {
                try
                {
                    var history = session.VaiTro == VaiTro.DocGia
                        ? nghiepVu.TraCuuThongKe.XemNghiaVu(session).LichSuMuon
                        : nghiepVu.TraCuuThongKe.ThongKe(session, DateOnly.MinValue, DateOnly.MaxValue).DangMuon;
                    var loan = history.FirstOrDefault(x => x.MaCuon == copy && x.TrangThai == TrangThaiMuon.DangMuon);
                    if (loan == null)
                    {
                        MessageBox.Show(this, "Không tìm thấy lượt đang mượn phù hợp với cuốn và tài khoản đã chọn.");
                        return;
                    }
                    values["Mã dòng mượn"] = loan.MaDong;
                }
                catch (NghiepVuException ex) { MessageBox.Show(this, ex.Message, name); return; }
            }
        }
        nav.SelectedNode = nodes[name];
        Run((TacVu)nodes[name].Tag!, values);
    }

    private void Run(TacVu task, Dictionary<string,string> initial)
    {
        try
        {
            object? value;
            if (!task.Ghi && task.Truong.Length == 0)
                value = task.Chay(new DuLieuNhap(new(), Guid.NewGuid().ToString()));
            else if (task.Ten == "Cuốn sách" && initial.TryGetValue("Mã đầu sách", out var ma))
            {
                using var field = new TextBox { Text = ma };
                value = task.Chay(new DuLieuNhap(new() { ["Mã đầu sách"] = field }, Guid.NewGuid().ToString()));
            }
            else
            {
                using var dialog = new NhapLieu(task, session, initial);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                value = dialog.KetQua;
            }
            BangKetQua.Hien(result, value, grid => { if (active?.Ten == "Đầu sách") FromRow("Cuốn sách"); });
        }
        catch (Exception ex) when (ex is NghiepVuException or IOException or ArgumentException or FormatException)
        { MessageBox.Show(this, ex.Message, task.Ten, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}