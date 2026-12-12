using System.Data;
using LibraryManagementSystem.Domain.Exceptions;

namespace LibraryManagementSystem.WinForms;

internal sealed partial class ThuVien
{
    private readonly DanhMucSach catalog;
    private readonly TreeNode home = new("Tổng quan");
    private readonly Panel body = new() { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = AppTheme.Canvas };
    private readonly Panel page = new() { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16) };
    private readonly Label description = AppTheme.Label("");
    private readonly Label crumb = AppTheme.Label("");
    private readonly Label status = AppTheme.Label("Sẵn sàng");
    private readonly FlowLayoutPanel search = new() { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0,8,0,8) };
    private readonly TextBox keyword = new() { Width = 230, PlaceholderText = "Nhập từ khóa", AccessibleName = "Từ khóa", Margin = new Padding(4,9,6,3) };
    private readonly CheckBox available = new() { Text = "Chỉ cuốn sẵn sàng", AutoSize = true, Margin = new Padding(4,10,6,3) };
    private Dictionary<string,string> filter = new();
    private string? source;
    private Dashboard? dashboard;
    private DataGridView? Grid => result.SelectedTab?.Controls.OfType<DataGridView>().FirstOrDefault();

    private void TaoBoCuc(string username)
    {
        Text = "QUẢN LÝ THƯ VIỆN ĐẠI HỌC";
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96,96);
        Font = AppTheme.Body;
        ForeColor = AppTheme.Ink;
        BackColor = AppTheme.Canvas;
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(720,460);
        ClientSize = new Size(1240,700);
        var side = new Panel { Dock = DockStyle.Left, Width = 280, Padding = new Padding(10), BackColor = AppTheme.Side };
        var divider = new Splitter { Dock = DockStyle.Left, Width = 5, MinSize = 250, MinExtra = 450, BackColor = AppTheme.Line };
        var brand = new Label { Text = "QUẢN LÝ\nTHƯ VIỆN\nĐẠI HỌC", Font = new Font("Segoe UI",20,FontStyle.Bold),
            AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(10,5,0,14) };
        var logo = AppTheme.Label("\uE8F1",AppTheme.Symbol);
        logo.Dock = DockStyle.Top;
        nav.BorderStyle = BorderStyle.None;
        nav.BackColor = AppTheme.Side;
        nav.ForeColor = AppTheme.Ink;
        nav.ItemHeight = Math.Max(39,Font.Height+14);
        nav.Indent = 15;
        nav.FullRowSelect = true;
        nav.ShowNodeToolTips = true;
        nav.Nodes.Add(home);
        nav.DrawMode = TreeViewDrawMode.OwnerDrawText;
        TreeNode? hover = null;
        nav.MouseMove += (_,e) => {
            var next = nav.GetNodeAt(e.Location);
            if (next != hover) { hover = next; nav.Invalidate(); }
        };
        nav.MouseLeave += (_,_) => { hover = null; nav.Invalidate(); };
        nav.DrawNode += (_,e) => {
            if (e.Node is not { } node || e.Bounds.Height < 4) return;
            var rect = new Rectangle(e.Bounds.Left,e.Bounds.Top+2,Math.Max(1,nav.ClientSize.Width-e.Bounds.Left-2),e.Bounds.Height-4);
            using var brush = new SolidBrush(node == nav.SelectedNode ? AppTheme.Selected : node == hover ? AppTheme.Line : AppTheme.Side);
            e.Graphics.FillRoundedRectangle(brush,rect,new Size(8,8));
            string glyph = node.Text switch {
                "Tổng quan" => "\uE80F", "Danh mục và vị trí" => "\uE8F1", "Thẻ thư viện" => "\uE8C7",
                "Mượn và gia hạn" => "\uE8CB", "Trả sách và thu tiền" => "\uE8C7", "Hàng chờ và giữ chỗ" => "\uE823",
                "Sự cố và bồi thường" => "\uE7BA", "Hồ sơ độc giả" => "\uE77B", "Tra cứu và thống kê" => "\uE9D9",
                "Thông báo" => "\uE715", _ => node.Tag is TacVu { Ghi:true } ? "\uE70F" : "\uE8A5" };
            int width = LogicalToDeviceUnits(30);
            TextRenderer.DrawText(e.Graphics,glyph,AppTheme.Symbol,new Rectangle(rect.X,rect.Y,width,rect.Height),
                AppTheme.Ink,TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            rect.X += width;
            rect.Width = Math.Max(1,rect.Width-width);
            TextRenderer.DrawText(e.Graphics,node.Text,Font,rect,AppTheme.Ink,TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        side.Controls.AddRange([nav,brand,logo]);
        var main = new Panel { Dock = DockStyle.Fill };
        var header = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 5, Padding = new Padding(12,8,12,8), BackColor = Color.White };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var toggle = AppTheme.Button("\uE700",AppTheme.Side);
        toggle.Font = AppTheme.Symbol;
        toggle.AccessibleName = "Ẩn hoặc hiện menu";
        toggle.Click += (_,_) => side.Visible = divider.Visible = !side.Visible;
        var names = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 1 };
        crumb.ForeColor = AppTheme.Muted;
        title.Font = AppTheme.Heading;
        title.Padding = Padding.Empty;
        names.Controls.Add(crumb);
        names.Controls.Add(title);
        var account = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        account.Controls.AddRange([AppTheme.Label("\uE77B",AppTheme.Symbol),
            AppTheme.Label($"{username}\n{AppTheme.Caption(session.VaiTro.ToString()!)}")]);
        var logout = AppTheme.Button("Đăng xuất");
        logout.Click += (_,_) => Close();
        back.Enabled = false;
        back.AccessibleDescription = "Quay lại trang trước (Alt + Mũi tên trái)";
        back.Click += (_,_) => GoBack();
        header.Controls.AddRange([toggle,back,names,account,logout]);
        status.AutoSize = false;
        status.Height = AppTheme.Body.Height + 16;
        status.Dock = DockStyle.Bottom;
        status.Padding = new Padding(16,5,8,6);
        status.BackColor = AppTheme.Side;
        main.Controls.AddRange([body,header,status]);
        Controls.AddRange([main,divider,side]);
        AppTheme.Round(page,12);
        body.Controls.Add(page);
        description.Dock = DockStyle.Top;
        description.ForeColor = AppTheme.Muted;
        var find = AppTheme.Button("Tìm kiếm",Color.FromArgb(219,234,254));
        var reset = AppTheme.Button("Làm mới");
        find.Click += (_,_) => Search();
        keyword.KeyDown += (_,e) => {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Search(); }
        };
        available.Click += (_,_) => Search();
        reset.Click += (_,_) => {
            if (active is not { } task) return;
            keyword.Clear();
            if (Metric != null) SelectTask(task,source,new(filter));
            else if (task.Truong.Length > 0 && task.Ten != "Cuốn sách") FilterGrid();
            else SelectTask(task);
        };
        search.Controls.AddRange([keyword,available,find,reset]);
        bar.MaximumSize = new Size(0,150);
        bar.AutoScroll = true;
        page.Controls.AddRange([result,bar,search,description]);
        result.Deselecting += (_,_) => Remember();
        result.SelectedIndexChanged += (_,_) => {
            if (active?.Ten == "Danh mục dùng chung") BuildActions();
            UpdateCount();
        };
        void FitMenu()
        {
            int widest = tasks.Select(t => TextRenderer.MeasureText(t.Ten,Font).Width).Max();
            divider.MinSize = Math.Max(LogicalToDeviceUnits(250),widest + LogicalToDeviceUnits(77));
            side.Width = Math.Max(side.Width,divider.MinSize);
            nav.ItemHeight = Math.Max(LogicalToDeviceUnits(40),Font.Height + 10);
            keyword.Width = LogicalToDeviceUnits(230);
        }
        Shown += (_,_) => FitMenu();
        DpiChanged += (_,_) => BeginInvoke(FitMenu);
    }

    private void ShowPage(string group,string name)
    {
        dashboard?.Dispose();
        dashboard = null;
        page.Visible = true;
        title.Text = name;
        crumb.Text = "Thư viện   /   " + group;
        status.Text = "Sẵn sàng   ·   " + name;
        changingTabs = true;
        try { while (result.TabPages.Count > 0) result.TabPages[0].Dispose(); }
        finally { changingTabs = false; }
    }

    private void TongQuan()
    {
        active = null;
        receipt = null;
        conditions = null;
        ShowPage("Tổng quan","Tổng quan");
        crumb.Text = "Thư viện đại học";
        page.Visible = false;
        status.Text = $"Sẵn sàng   ·   {session.MaTaiKhoan}   ·   {clock.HomNay:dd/MM/yyyy}";
        try
        {
            dashboard = new Dashboard(nghiepVu,session,clock.HomNay,OpenMetric) { Dock = DockStyle.Fill };
            body.Controls.Add(dashboard);
        }
        catch (Exception ex) when (ex is NghiepVuException or IOException)
        {
            status.Text = "Chưa tải được tổng quan";
            MessageBox.Show(this,ex.Message,Text);
        }
    }

    private void Search()
    {
        if (active is not { } task) return;
        if (task.Ten is "Đầu sách" or "Cuốn sách") Run(task,new());
        else FilterGrid();
    }

    private void FilterGrid()
    {
        foreach (TabPage tab in result.TabPages)
        {
            var grid = tab.Controls.OfType<DataGridView>().FirstOrDefault();
            if (grid?.Tag is not DataTable table) continue;
            var query = keyword.Text.Trim();
            var view = table.AsEnumerable().Where(row => row.ItemArray.Any(item =>
                (item?.ToString() ?? "").Contains(query,StringComparison.CurrentCultureIgnoreCase) ||
                AppTheme.Caption(item?.ToString() ?? "").Contains(query,StringComparison.CurrentCultureIgnoreCase))).AsDataView();
            grid.DataSource = view;
            foreach (DataGridViewColumn column in grid.Columns) column.HeaderText = BangKetQua.Ten(column.Name);
            tab.Text = $"{BangKetQua.Ten(tab.Name)} ({view.Count})";
        }
        UpdateCount();
    }

    private void UpdateCount()
    {
        if (active == null || result.SelectedTab == null) return;
        int rows = Grid?.Rows.Count ?? 0;
        status.Text = $"Sẵn sàng   ·   {session.MaTaiKhoan}   ·   " + (rows == 0 ? "Không có kết quả" : $"{rows:N0} bản ghi");
    }
}
