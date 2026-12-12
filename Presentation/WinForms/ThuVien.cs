using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Enums;
using LibraryManagementSystem.Domain.Exceptions;

namespace LibraryManagementSystem.WinForms;

internal sealed partial class ThuVien : Form
{
    private readonly LibraryManagementSystem.Application.Interfaces.IDongHo clock;
    private readonly NghiepVuMuon nghiepVu;
    private readonly PhienLamViec session;
    private readonly List<TacVu> tasks;
    private readonly TreeView nav = new() { Dock = DockStyle.Fill, HideSelection = false, ShowLines = false, ItemHeight = 27 };
    private readonly TabControl result = new() { Dock = DockStyle.Fill };
    private readonly Label title = new() { AutoSize = true, Padding = new Padding(6) };
    private readonly FlowLayoutPanel bar = new() { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(5) };
    private TacVu? active;
    private readonly Dictionary<string,TreeNode> nodes = new();

    public ThuVien(NghiepVuMuon app, PhienLamViec user, string? tenDangNhap = null, LibraryManagementSystem.Application.Interfaces.IDongHo? dongHo = null)
    {
        clock = dongHo ?? new Infrastructure.Configuration.DongHoHeThong();
        nghiepVu = app;
        session = user;
        tasks = DanhSachTacVu.Tao(app, user);
        catalog = new DanhMucSach(app,user);
        TaoBoCuc(tenDangNhap ?? user.MaTaiKhoan ?? "");
        foreach (var group in tasks.GroupBy(t => t.Nhom))
        {
            var node = nav.Nodes.Add(group.Key);
            node.ToolTipText = group.Key;
            foreach (var task in group)
            {
                var leaf = node.Nodes.Add(task.Ten);
                leaf.Tag = task;
                leaf.ToolTipText = task.Ten;
                nodes.Add(task.Ten, leaf);
            }
        }
        nav.AfterSelect += (_,e) =>
        {
            if (restoring) return;
            Remember();
            if (e.Node?.Tag is TacVu task) SelectTask(task, pendingKind, pendingRow);
            else if (e.Node == home) TongQuan();
        };
        nav.BeforeSelect += (_,e) => e.Cancel = e.Node != home && e.Node?.Tag == null;
        nav.NodeMouseClick += (_,e) => {
            if (e.Node is { Nodes.Count: > 0 } group && e.X >= group.Bounds.Left) group.Toggle();
        };
        Shown += (_,_) => nav.SelectedNode = home;
    }

    private void SelectTask(TacVu task, string? relation = null, Dictionary<string,string>? row = null, TrangDaXem? state = null)
    {
        active = task;
        ShowPage(task.Nhom,task.Ten);
        source = relation;
        filter = row ?? new();
        keyword.Text = state?.Keyword ?? "";
        conditions = state?.Conditions;
        receipt = state?.Receipt;
        available.Visible = Metric == null && task.Ten is ("Đầu sách" or "Cuốn sách");
        available.Checked = state?.Available ?? (source == "SanSang");
        search.Visible = !task.Ghi;
        description.Text = task.Ten switch {
            "Danh mục dùng chung" => "Nhấp đúp một dòng để xem sách liên quan.",
            "Đầu sách" => "Nhấp đúp đầu sách để xem các cuốn thuộc ấn bản này.",
            "Cuốn sách" => "Tra cứu từng bản sách, vị trí và tình trạng lưu thông.",
            _ when task.Ghi => "Chọn thao tác bên dưới để nhập thông tin và xác nhận.",
            _ when task.Truong.Length > 0 => "Nhập điều kiện để xem kết quả theo quyền tài khoản.",
            _ => "Chọn một dòng để sử dụng các thao tác liên quan."
        };
        if (Metric != null) description.Text = filter["Nhãn"];
        if (state != null) description.Text = state.Description;
        result.Visible = false;
        if (task.Ten is "Cuốn sách" or "Đầu sách" or "Danh mục dùng chung" || !task.Ghi && task.Truong.Length == 0 || state?.Tab != null || Metric != null)
        {
            Run(task,new());
            if (keyword.TextLength > 0 && !task.Ghi && task.Ten is not ("Đầu sách" or "Cuốn sách")) FilterGrid();
        }
        BuildActions();
    }

    private void BuildActions()
    {
        while (bar.Controls.Count > 0) bar.Controls[0].Dispose();
        if (active is not { } task) return;
        void AddButton(string name, Action click)
        {
            var button = AppTheme.Button(name, name.StartsWith("Sửa") ? AppTheme.Sand :
                name.StartsWith("Thêm") || name.StartsWith("Cấp") || name.StartsWith("Nhập") ? AppTheme.Mint :
                name.StartsWith("Ngừng") || name.StartsWith("Hủy") || name.StartsWith("Đóng") ? AppTheme.Rose : AppTheme.Primary);
            button.Click += (_,_) => click();
            bar.Controls.Add(button);
        }
        if (task.Ten == "Cuốn sách")
            AddButton("Lọc mã đầu sách", () => Run(task,new(),true));
        if (Metric != null) AddButton("Bỏ lọc tổng quan", () => SelectTask(task));
        if (Metric == null && (task.Ghi || task.Truong.Length > 0 && task.Ten != "Cuốn sách"))
            AddButton(task.Ghi ? task.Ten : "Nhập điều kiện", () => Run(task,new()));
        if (task.Ten == "Danh mục dùng chung")
        {
            string? name = result.SelectedTab?.Name switch {
                "TacGia" => "Lưu tác giả", "TheLoai" => "Lưu thể loại",
                "NhaXuatBan" => "Lưu nhà xuất bản", "KeSach" => "Lưu kệ sách", _ => null
            };
            if (name != null && nodes.ContainsKey(name))
            {
                AddButton("Thêm mới", () => Write(name,new()));
                AddButton("Sửa mục đã chọn", () => WithRow(row => Write(name,row)));
                if (name == "Lưu kệ sách" && nodes.ContainsKey("Ngừng dùng kệ"))
                    AddButton("Ngừng dùng kệ", () => WithRow(row => Write("Ngừng dùng kệ",row)));
            }
            return;
        }
        string[] create = task.Ten switch {
            "Đầu sách" => ["Thêm đầu sách"], "Cuốn sách" => ["Nhập cuốn"], "Danh sách thẻ" => ["Cấp thẻ"],
            "Danh sách đăng ký" => ["Đăng ký chờ"], _ => []
        };
        foreach (var name in create.Where(nodes.ContainsKey)) AddButton(name, () => Write(name,new()));
        string[] links = task.Ten switch {
            "Đầu sách" => ["Cuốn sách","Sửa đầu sách"], "Cuốn sách" => ["Lập phiếu mượn", "Gia hạn lượt mượn", "Nhận trả sách", "Đăng ký chờ", "Chuyển kệ"],
            "Lượt đang mượn" => ["Gia hạn lượt mượn", "Nhận trả sách", "Báo mất"],
            "Danh sách thẻ" => ["Lập phiếu mượn", "Lượt đang mượn", "Cấp lại thẻ", "Gia hạn thẻ", "Khôi phục thẻ"], "Danh sách độc giả" => ["Lịch sử và nghĩa vụ"],
            "Danh sách đăng ký" => ["Hủy đăng ký"], "Các đợt giữ chỗ" => ["Chuyển lượt"],
            "Xem sự cố" => ["Chốt bồi thường", "Chốt phạt mất"], _ => [] };
        foreach (var name in links.Where(nodes.ContainsKey))
            AddButton(name, () => FromRow(name));
    }

    private void WithRow(Action<Dictionary<string,string>> action)
    {
        var grid = Grid;
        if (grid?.CurrentRow == null) { MessageBox.Show(this,"Chọn một dòng dữ liệu trước."); return; }
        var row = new Dictionary<string,string>();
        foreach (DataGridViewCell cell in grid.CurrentRow.Cells)
            if (cell.OwningColumn is { } column) row[BangKetQua.Ten(column.Name)] = cell.Value?.ToString() ?? "";
        if (row.TryGetValue("Họ tên",out var author)) row["Tên tác giả"] = author;
        if (row.TryGetValue("Mã thẻ",out var card)) row["Mã thẻ cũ"] = card;
        action(row);
    }

    private void Write(string name,Dictionary<string,string> row)
    {
        if (row.Count > 0 && (name.StartsWith("Lưu ") || name == "Sửa đầu sách")) row["Khóa mã"] = "1";
        var task = (TacVu)nodes[name].Tag!;
        var table = Grid?.Tag as System.Data.DataTable;
        bool creating = name.StartsWith("Lưu ") && row.Count == 0;
        using var dialog = new NhapLieu(task,session,row,creating ? table : null);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var tab = result.SelectedTab?.Name;
        if (active != null) Run(active,new());
        if (keyword.TextLength > 0 && active?.Ten is not ("Đầu sách" or "Cuốn sách")) FilterGrid();
        if (tab != null && result.TabPages.ContainsKey(tab)) result.SelectedTab = result.TabPages[tab];
        MessageBox.Show(this,"Đã thực hiện thành công.",name);
    }

    private void FromRow(string name) => WithRow(values =>
    {
        if (name == "Cuốn sách") { Related("DauSach",values); return; }
        if (name is "Sửa đầu sách" or "Chuyển kệ" or "Cấp lại thẻ" or "Gia hạn thẻ" or "Khôi phục thẻ" or "Hủy đăng ký")
        {
            Write(name,values);
            return;
        }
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
        Run((TacVu)nodes[name].Tag!,values);
    });

    private string? pendingKind;
    private Dictionary<string,string>? pendingRow;

    private void Related(string kind, Dictionary<string,string> row)
    {
        var target = kind is "KeSach" or "ViTriKe" or "DauSach" ? "Cuốn sách" : "Đầu sách";
        pendingKind = kind;
        pendingRow = row;
        try { nav.SelectedNode = nodes[target]; }
        finally { pendingKind = null; pendingRow = null; }
        description.Text = kind == "ViTriKe" ? $"Khu {row["Khu"]} · Tầng {row["Tầng"]} · Dãy {row["Dãy"]}"
            : $"{BangKetQua.Ten(kind)} · {row.Values.First()}";
    }

    private void Run(TacVu task, Dictionary<string,string> initial, bool filterTitle = false)
    {
        try
        {
            object? value;
            if (filterTitle)
            {
                using var dialog = new NhapLieu(task,session,initial);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                source = dialog.MaDauSach == null ? null : "DauSach";
                filter.Clear();
                if (dialog.MaDauSach != null) filter["Mã đầu sách"] = dialog.MaDauSach;
                description.Text = dialog.MaDauSach == null ? "Tất cả cuốn sách" : $"Đầu sách · {dialog.MaDauSach}";
            }
            if (Metric is { } metric) value = MetricRows(metric);
            else if (task.Ten is "Đầu sách" or "Cuốn sách")
                value = catalog.Sach(task.Ten == "Cuốn sách", keyword.Text.Trim(), available.Checked, source,filter);
            else if (task.Ten == "Danh mục dùng chung") value = catalog.DanhMuc();
            else if (restoring && task.Ghi) value = receipt;
            else if (restoring && conditions != null) value = ReadAgain(task,conditions);
            else if (!task.Ghi && task.Truong.Length == 0)
                value = task.Chay(new DuLieuNhap(new(), Guid.NewGuid().ToString()));
            else
            {
                using var dialog = new NhapLieu(task, session, initial);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                value = dialog.KetQua;
                if (task.Ghi) receipt = value;
                else conditions = dialog.Conditions;
            }
            result.Visible = true;
            changingTabs = true;
            try
            {
                BangKetQua.Hien(result,value,grid => {
                if (task.Ten == "Đầu sách") FromRow("Cuốn sách");
                else if (task.Ten == "Danh mục dùng chung" && result.SelectedTab is { } tab)
                    WithRow(row => Related(tab.Name,row));
                });
            }
            finally { changingTabs = false; }
            UpdateCount();
        }
        catch (Exception ex) when (ex is NghiepVuException or IOException or ArgumentException or FormatException)
        { MessageBox.Show(this, ex.Message, task.Ten, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
