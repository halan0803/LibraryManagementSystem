using System.Data;
using LibraryManagementSystem.Domain.Exceptions;
using LibraryManagementSystem.Domain.Enums;

namespace LibraryManagementSystem.WinForms;

internal sealed partial class ThuVien
{
    private readonly DanhMucSach catalog;
    private readonly TreeNode home = new("Tổng quan");
    private readonly Panel body = new() { Dock = DockStyle.Fill, Padding = new Padding(20,16,20,16), BackColor = AppTheme.Canvas };
    private readonly KhungThe page = new() { Dock = DockStyle.Fill, Padding = new Padding(18,14,18,14) };
    private readonly Label description = AppTheme.Label("");
    private readonly Label crumb = AppTheme.Label("");
    private readonly Label status = AppTheme.Label("Sẵn sàng");
    private readonly FlowLayoutPanel search = new() { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0,8,0,8) };
    private readonly TextBox keyword = new() { Width = 280, PlaceholderText = "Nhập từ khóa", AccessibleName = "Từ khóa", Margin = new Padding(4,8,8,4) };
    private readonly CheckBox available = new() { Text = "Chỉ cuốn sẵn sàng", AutoSize = true, Margin = new Padding(4,11,10,3) };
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
        MinimumSize = new Size(860,520);
        ClientSize = new Size(1280,760);

        // ---------- Thanh menu bên trái (nền tối) ----------
        var side = new Panel { Dock = DockStyle.Left, Width = 264, Padding = new Padding(12,8,12,12), BackColor = AppTheme.Nav };
        var divider = new Splitter { Dock = DockStyle.Left, Width = 1, MinSize = 220, MinExtra = 480, BackColor = AppTheme.Nav };
        var brand = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = AppTheme.Nav };
        brand.Paint += (_,e) => {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int chip = brand.LogicalToDeviceUnits(40), x = brand.LogicalToDeviceUnits(6), y = (brand.Height - chip) / 2;
            using (var path = AppTheme.Bo(new Rectangle(x,y,chip,chip),brand.LogicalToDeviceUnits(10)))
            using (var b = new SolidBrush(AppTheme.Accent)) g.FillPath(b,path);
            TextRenderer.DrawText(g,"\uE8F1",AppTheme.Symbol,new Rectangle(x,y,chip,chip),Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            int tx = x + chip + brand.LogicalToDeviceUnits(12);
            var r = new Rectangle(tx,y - 2,brand.Width - tx,chip / 2 + 2);
            TextRenderer.DrawText(g,"Thư viện",AppTheme.Section,r,Color.White,TextFormatFlags.Bottom | TextFormatFlags.NoPadding);
            r.Y += chip / 2 + 2;
            TextRenderer.DrawText(g,"Quản lý đại học",AppTheme.Small,r,AppTheme.NavMuted,TextFormatFlags.Top | TextFormatFlags.NoPadding);
        };
        nav.BorderStyle = BorderStyle.None;
        nav.BackColor = AppTheme.Nav;
        nav.ForeColor = AppTheme.NavText;
        nav.Indent = 0;
        nav.ShowPlusMinus = false;
        nav.ShowRootLines = false;
        nav.FullRowSelect = true;
        nav.ShowNodeToolTips = true;
        nav.Nodes.Add(home);
        // Vẽ toàn bộ dòng (OwnerDrawAll) để màu chọn của hệ thống không lộ ra ở phần thụt lề.
        nav.DrawMode = TreeViewDrawMode.OwnerDrawAll;
        TreeNode? hover = null;
        nav.MouseMove += (_,e) => {
            var next = nav.GetNodeAt(e.Location);
            if (next != hover) { hover = next; nav.Invalidate(); }
        };
        nav.MouseLeave += (_,_) => { hover = null; nav.Invalidate(); };
        nav.DrawNode += (_,e) => {
            if (e.Node is not { } node || e.Bounds.Height < 4 || e.Bounds.Width < 4) return;
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var clear = new SolidBrush(AppTheme.Nav)) g.FillRectangle(clear,new Rectangle(0,e.Bounds.Y,nav.ClientSize.Width,e.Bounds.Height));
            int icon = nav.LogicalToDeviceUnits(30), pad = nav.LogicalToDeviceUnits(8);
            var row = new Rectangle(0,e.Bounds.Top + 2,Math.Max(1,nav.ClientSize.Width - 1),e.Bounds.Height - 4);
            const TextFormatFlags text = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            bool group = node.Tag == null && node != home && node != quay;
            if (group)
            {
                // Tiêu đề nhóm: chữ in hoa nhỏ, mũi tên thu gọn/mở rộng bên phải.
                var color = node == hover ? AppTheme.NavText : AppTheme.NavMuted;
                var label = new Rectangle(row.X + pad,row.Y + nav.LogicalToDeviceUnits(6),row.Width - pad - icon,row.Height - nav.LogicalToDeviceUnits(6));
                TextRenderer.DrawText(g,node.Text.ToUpperInvariant(),AppTheme.NavGroup,label,color,text);
                TextRenderer.DrawText(g,node.IsExpanded ? "\uE70D" : "\uE76C",AppTheme.SymbolSmall,
                    new Rectangle(row.Right - icon,label.Y,icon,label.Height),color,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                return;
            }
            bool selected = node == nav.SelectedNode;
            if (selected || node == hover)
            {
                using var path = AppTheme.Bo(row,nav.LogicalToDeviceUnits(8));
                using var brush = new SolidBrush(selected ? AppTheme.Accent : AppTheme.NavHover);
                g.FillPath(brush,path);
            }
            var fore = selected ? Color.White : AppTheme.NavText;
            int x = row.X + pad;
            if (node.Level == 0)
            {
                string glyph = node == quay ? "\uE8AB" : node.Text == "Của tôi" ? "\uE77B" : "\uE80F";
                TextRenderer.DrawText(g,glyph,AppTheme.SymbolSmall,new Rectangle(x,row.Y,icon,row.Height),fore,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            x += icon;
            TextRenderer.DrawText(g,node.Text,selected ? AppTheme.Strong : Font,new Rectangle(x,row.Y,Math.Max(1,row.Right - x - pad),row.Height),fore,text);
        };
        side.Controls.AddRange([nav,brand]);

        // ---------- Thanh tiêu đề ----------
        var main = new Panel { Dock = DockStyle.Fill };
        var header = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 5, Padding = new Padding(12,10,16,10), BackColor = AppTheme.Surface };
        AppTheme.Vien(header,duoi: true);
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var toggle = AppTheme.IconButton("\uE700","Ẩn hoặc hiện menu");
        toggle.Anchor = AnchorStyles.Left;
        toggle.Click += (_,_) => side.Visible = divider.Visible = !side.Visible;
        back.Anchor = AnchorStyles.Left;
        var names = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 1, Margin = new Padding(8,0,8,0) };
        crumb.ForeColor = AppTheme.Muted;
        crumb.Font = AppTheme.Small;
        crumb.Margin = new Padding(2,2,2,0);
        title.Font = AppTheme.Heading;
        title.Padding = Padding.Empty;
        title.Margin = new Padding(0,0,0,2);
        names.Controls.Add(crumb);
        names.Controls.Add(title);

        var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Right, Margin = new Padding(0,4,8,0) };
        // Thanh đi nhanh (giống thanh Check out / Check in / Search của Koha): các việc làm nhiều nhất, có phím tắt.
        if (session.VaiTro == Domain.Enums.VaiTro.ThuThu)
        {
            var nutQuay = AppTheme.Button("Mượn/Trả  F2", KieuNut.Chinh);
            nutQuay.Click += (_,_) => MoQuay();
            actions.Controls.Add(nutQuay);
        }
        var nutSach = AppTheme.Button("Sách  F3");
        nutSach.Click += (_,_) => DiNhanh("Cuốn sách");
        actions.Controls.Add(nutSach);
        if (session.VaiTro != Domain.Enums.VaiTro.DocGia)
        {
            var nutDocGia = AppTheme.Button("Độc giả  F4");
            nutDocGia.Click += (_,_) => DiNhanh("Danh sách độc giả");
            actions.Controls.Add(nutDocGia);
        }

        // Khối tài khoản: ảnh đại diện + tên + vai trò, kèm đổi mật khẩu / đăng xuất.
        var account = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Right, Margin = new Padding(8,0,0,0) };
        var who = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Margin = new Padding(0,4,8,0) };
        var userName = AppTheme.Label(username,AppTheme.Strong);
        var role = AppTheme.Label(AppTheme.Caption(session.VaiTro.ToString()!),AppTheme.Small);
        role.ForeColor = AppTheme.Muted;
        userName.Margin = role.Margin = new Padding(0);
        who.Controls.AddRange([userName,role]);
        var doiMatKhau = AppTheme.IconButton("\uE192","Đổi mật khẩu");
        var thoat = AppTheme.IconButton("\uE8AC","Đăng xuất");
        var tips = new ToolTip();
        tips.SetToolTip(doiMatKhau,"Đổi mật khẩu");
        tips.SetToolTip(thoat,"Đăng xuất");
        tips.SetToolTip(toggle,"Ẩn / hiện menu");
        tips.SetToolTip(back,"Quay lại (Alt + ←)");
        Disposed += (_,_) => tips.Dispose();
        doiMatKhau.Click += (_,_) => DoiMatKhau();
        thoat.Click += (_,_) => Close();
        account.Controls.AddRange([new AnhDaiDien(username),who,doiMatKhau,thoat]);

        KeyPreview = true;
        KeyDown += (_,e) => {
            if (e.KeyCode == Keys.F2 && session.VaiTro == Domain.Enums.VaiTro.ThuThu) { e.Handled = true; MoQuay(); }
            else if (e.KeyCode == Keys.F3) { e.Handled = true; DiNhanh("Cuốn sách"); }
            else if (e.KeyCode == Keys.F4 && session.VaiTro != Domain.Enums.VaiTro.DocGia) { e.Handled = true; DiNhanh("Danh sách độc giả"); }
            else if (e.KeyCode == Keys.Escape && custom is QuayLuuThong q) { e.Handled = true; q.KetThucLuot(); }
            else if (e.Control && e.KeyCode == Keys.F && search.Visible) { e.Handled = true; keyword.Focus(); keyword.SelectAll(); }
        };
        back.Enabled = false;
        back.AccessibleDescription = "Quay lại trang trước (Alt + Mũi tên trái)";
        back.Click += (_,_) => GoBack();
        header.Controls.AddRange([toggle,back,names,actions,account]);

        // ---------- Thanh trạng thái ----------
        status.AutoSize = false;
        status.Height = AppTheme.Small.Height + 14;
        status.Dock = DockStyle.Bottom;
        status.Font = AppTheme.Small;
        status.Padding = new Padding(16,6,8,4);
        status.BackColor = AppTheme.Surface;
        status.ForeColor = AppTheme.Muted;
        AppTheme.Vien(status,tren: true);
        main.Controls.AddRange([body,header,status]);
        Controls.AddRange([main,divider,side]);
        body.Controls.Add(page);

        // ---------- Vùng nội dung: mô tả, ô tìm kiếm, nút thao tác, bảng kết quả ----------
        description.Dock = DockStyle.Top;
        description.ForeColor = AppTheme.Muted;
        description.Padding = new Padding(0,0,0,4);
        keyword.BorderStyle = BorderStyle.FixedSingle;
        keyword.Font = new Font("Segoe UI",10.5f);
        var find = AppTheme.Button("Tìm kiếm",KieuNut.Chinh);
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
        bar.Padding = new Padding(0,2,0,8);
        result.Padding = new Point(14,6);
        page.Controls.AddRange([result,bar,search,description]);
        result.Deselecting += (_,_) => Remember();
        result.SelectedIndexChanged += (_,_) => {
            if (active?.Ten == "Danh mục dùng chung") BuildActions();
            UpdateCount();
            UpdateButtons();
        };
        void FitMenu()
        {
            int widest = tasks.Where(t => t.Menu != null).Select(t => TenHienThi(t.Ten)).Append("Báo cáo và thông báo")
                .Select(t => TextRenderer.MeasureText(t,AppTheme.Strong).Width).Max();
            divider.MinSize = Math.Max(LogicalToDeviceUnits(220),widest + LogicalToDeviceUnits(30 + 8 + 8 + 24 + 12));
            side.Width = Math.Max(side.Width,divider.MinSize);
            nav.ItemHeight = Math.Max(LogicalToDeviceUnits(38),Font.Height + LogicalToDeviceUnits(14));
            keyword.Width = LogicalToDeviceUnits(280);
        }
        Shown += (_,_) => FitMenu();
        DpiChanged += (_,_) => BeginInvoke(FitMenu);
    }

    // Trang riêng (Quầy lưu thông, Của tôi) thay cho bảng kết quả chung; bị bỏ khi chuyển trang.
    private Control? custom;

    // Quầy lưu thông là một trang trong cửa sổ chính (không còn là hộp thoại riêng),
    // nên thủ thư vẫn thấy menu và chuyển qua lại được. Có thể mở sẵn hồ sơ theo mã thẻ.
    private void MoQuay(string? maThe = null)
    {
        if (session.VaiTro != VaiTro.ThuThu) return;
        if (nav.SelectedNode != quay)
        {
            restoringSelection = true;
            try { nav.SelectedNode = quay; } finally { restoringSelection = false; }
            Remember();
        }
        active = null;
        receipt = null;
        conditions = null;
        ShowPage("Lưu thông","Quầy lưu thông");
        page.Visible = false;
        status.Text = "Quét hoặc gõ mã thẻ / tên độc giả để mượn; tab Trả sách để nhận trả. Esc: kết thúc lượt.";
        var form = new QuayLuuThong(nghiepVu, session, clock)
            { TopLevel = false, FormBorderStyle = FormBorderStyle.None, WindowState = FormWindowState.Normal, Dock = DockStyle.Fill };
        custom = form;
        body.Controls.Add(form);
        form.Show();
        form.BatDau(maThe);
    }

    private bool restoringSelection;

    // Đi nhanh tới trang tìm kiếm và đặt con trỏ vào ô tìm.
    private void DiNhanh(string ten)
    {
        if (!nodes.TryGetValue(ten, out var node)) return;
        if (nav.SelectedNode != node) nav.SelectedNode = node;
        keyword.Focus();
        keyword.SelectAll();
    }

    private void DoiMatKhau()
    {
        using var form = new Form { Text = "Đổi mật khẩu", Font = AppTheme.Body, BackColor = AppTheme.Surface,
            StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(24) };
        var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
        var cu = new TextBox { Width = 300, BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true };
        var moi = new TextBox { Width = 300, BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true, PlaceholderText = "Ít nhất 8 ký tự" };
        var lai = new TextBox { Width = 300, BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true };
        var ok = AppTheme.Button("Đổi mật khẩu", KieuNut.Chinh);
        layout.Controls.AddRange([AppTheme.Label("Mật khẩu hiện tại"), cu, AppTheme.Label("Mật khẩu mới"), moi,
            AppTheme.Label("Nhập lại mật khẩu mới"), lai, ok]);
        form.Controls.Add(layout);
        form.AcceptButton = ok;
        ok.Click += (_,_) => {
            if (moi.Text != lai.Text) { MessageBox.Show(form, "Hai lần nhập mật khẩu mới không khớp.", form.Text); lai.Focus(); return; }
            try
            {
                nghiepVu.TaiKhoan.DoiMatKhau(session, Guid.NewGuid().ToString(), cu.Text, moi.Text);
                form.DialogResult = DialogResult.OK;
            }
            catch (NghiepVuException ex) { MessageBox.Show(form, ex.Message, form.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        };
        if (form.ShowDialog(this) == DialogResult.OK) status.Text = "✓ Đã đổi mật khẩu.";
    }

    private void ShowPage(string group,string name)
    {
        dashboard?.Dispose();
        dashboard = null;
        custom?.Dispose();
        custom = null;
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
        ShowPage(home.Text,home.Text);
        crumb.Text = "Thư viện đại học";
        page.Visible = false;
        status.Text = $"Sẵn sàng   ·   {session.MaTaiKhoan}   ·   {clock.HomNay:dd/MM/yyyy}";
        try
        {
            // Độc giả: trang "Của tôi" gom sách đang mượn, đăng ký chờ, khoản phải trả, thông báo.
            if (session.VaiTro == VaiTro.DocGia)
            {
                var mine = new TrangCuaToi(nghiepVu, session, clock, () => DiNhanh("Cuốn sách"), s => status.Text = s) { Dock = DockStyle.Fill };
                custom = mine;
                body.Controls.Add(mine);
                return;
            }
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
