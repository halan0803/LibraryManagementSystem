using System.Drawing.Drawing2D;
using System.Globalization;
using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Entities;
using LibraryManagementSystem.Domain.Enums;

namespace LibraryManagementSystem.WinForms;

internal enum ChiSo { DauSach, CuonSach, SanSang, DangMuon, QuaHan, DangCho, CongNo, The, DocGia }

internal sealed class Dashboard : UserControl
{
    private readonly TableLayoutPanel cards = new() { Dock = DockStyle.Top, AutoSize = true };
    private readonly TableLayoutPanel panels = new() { Dock = DockStyle.Top, AutoSize = true };
    private readonly List<Control> buttons = new();
    private readonly List<Panel> sections = new();
    private readonly Label greeting = new() { AutoSize = true, Font = AppTheme.Heading, ForeColor = AppTheme.Ink, Margin = new Padding(6,4,6,0) };
    private readonly Label sub = new() { AutoSize = true, Font = AppTheme.Body, ForeColor = AppTheme.Muted, Margin = new Padding(6,2,6,10) };
    private readonly Action<ChiSo> open;
    private (int Cards,int Panels,int Dpi) lastLayout;

    public Dashboard(NghiepVuMuon app, PhienLamViec session, DateOnly today, Action<ChiSo> open)
    {
        this.open = open;
        AutoScroll = true;
        DoubleBuffered = true;
        Padding = new Padding(10,6,10,10);
        BackColor = AppTheme.Canvas;
        var copies = app.Sach.DanhSachCuon(session);
        var titles = app.Sach.DanhSachDauSach(session);
        var reader = session.VaiTro == VaiTro.DocGia;
        var waiting = app.HangCho.DanhSach(session).Count(x => x.TrangThai == TrangThaiDangKyCho.DangCho);
        var personal = reader ? app.TraCuuThongKe.XemNghiaVu(session) : null;
        var report = reader ? null : app.TraCuuThongKe.ThongKe(session,DateOnly.MinValue,today);
        var loans = personal != null ? MyLoans(personal) : report!.DangMuon;
        var debt = personal != null ? personal.KhoanThu.Sum(x => x.SoTienConNo()) : report!.TongPhaiThu;
        string money = debt.ToString("N0",CultureInfo.GetCultureInfo("vi-VN")) + " đ";

        Add(ChiSo.DauSach,"Đầu sách",titles.Count,AppTheme.Accent,AppTheme.AccentSoft,"\uE8F1");
        Add(ChiSo.CuonSach,"Cuốn sách",copies.Count,AppTheme.Info,AppTheme.InfoSoft,"\uE736");
        Add(ChiSo.SanSang,"Có thể cho mượn",copies.Count(x => x.CoTheMuon()),AppTheme.Success,AppTheme.SuccessSoft,"\uE73E");
        Add(ChiSo.DangMuon,reader ? "Sách tôi đang mượn" : "Cuốn đang mượn",
            reader ? loans.Length : copies.Count(x => x.TrangThaiLuuThong == TrangThaiCuonSach.DangMuon),AppTheme.Info,AppTheme.InfoSoft,"\uE8CB");
        Add(ChiSo.QuaHan,reader ? "Sách tôi quá hạn" : "Lượt mượn quá hạn",
            report?.QuaHan.Length ?? loans.Count(x => x.HanTra < today),AppTheme.Danger,AppTheme.DangerSoft,"\uE7BA");
        Add(ChiSo.DangCho,reader ? "Tôi đang chờ" : "Đăng ký đang chờ",waiting,AppTheme.Warning,AppTheme.WarningSoft,"\uE823");
        if (personal != null)
        {
            Add(ChiSo.CongNo,"Khoản tôi còn nợ",money,AppTheme.Warning,AppTheme.WarningSoft,"\uE8C7");
            var card = personal.The.OrderByDescending(x => x.TrangThai == TrangThaiThe.HienHanh)
                .ThenByDescending(x => x.NgayCap).FirstOrDefault();
            string state = card == null ? "Chưa có thẻ" :
                card.ConHieuLuc(today) ? "Còn hạn" :
                card.TrangThai != TrangThaiThe.HienHanh ? AppTheme.Caption(card.TrangThai.ToString()) :
                card.NgayHetHan < today ? "Hết hạn" : "Chưa hiệu lực";
            Add(ChiSo.The,"Thẻ của tôi",state,AppTheme.Success,AppTheme.SuccessSoft,"\uE77B");
        }
        else
        {
            Add(ChiSo.DocGia,"Độc giả",app.HoSo.DanhSach(session).Count,AppTheme.Accent,AppTheme.AccentSoft,"\uE716");
            Add(ChiSo.The,"Thẻ còn hiệu lực",app.The.DanhSach(session).Count(x => x.ConHieuLuc(today)),AppTheme.Success,AppTheme.SuccessSoft,"\uE77B");
        }

        var chart = new VongLuuThong(copies) { Dock = DockStyle.Fill };
        var circulation = Section("Lưu thông toàn thư viện",chart);
        if (!reader)
        {
            var amount = AppTheme.Button("Tổng phải thu · " + money);
            amount.Dock = DockStyle.Bottom;
            amount.Click += (_,_) => open(ChiSo.CongNo);
            circulation.Controls.Add(amount);
            amount.SendToBack();
        }
        var names = titles.ToDictionary(x => x.MaDauSach,x => x.TenSach);
        var books = copies.ToDictionary(x => x.MaCuon,x => names.GetValueOrDefault(x.MaDauSach,x.MaDauSach));
        var due = loans.Where(x => x.HanTra >= today && x.HanTra <= today.AddDays(6))
            .OrderBy(x => x.HanTra).Select(x => new { HanTra = x.HanTra.ToString("dd/MM/yyyy"),
                x.MaCuon, TenSach = books.GetValueOrDefault(x.MaCuon,x.MaCuon) }).ToList();
        var notices = app.ThongBao.DanhSach(session).OrderByDescending(x => x.ThoiDiemTao).Take(10)
            .Select(x => new { ThoiDiemTao = x.ThoiDiemTao.ToString("dd/MM HH:mm"),x.NoiDung,x.TrangThai }).ToList();
        Section("Hạn trả trong 7 ngày tới",ListOrEmpty(due,"Không có sách sắp đến hạn."));
        Section("Thông báo gần đây",ListOrEmpty(notices,"Chưa có thông báo."));
        greeting.Text = reader ? "Tổng quan của tôi" : "Tổng quan thư viện";
        sub.Text = $"Hôm nay {today:dd/MM/yyyy}  ·  bấm vào một thẻ để xem danh sách chi tiết";
        var head = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        head.Controls.AddRange([greeting, sub]);
        Controls.Add(panels);
        Controls.Add(cards);
        Controls.Add(head);
        Resize += (_,_) => Arrange();
        Arrange();
    }

    internal static ChiTietMuon[] MyLoans(NghiaVuDocGia data) =>
        data.LichSuMuon.Where(x => x.TrangThai == TrangThaiMuon.DangMuon).ToArray();

    private void Add(ChiSo id,string text,object value,Color color,Color soft,string icon)
    {
        var card = new TheChiSo(text,value.ToString()!,icon,color,soft) { Dock = DockStyle.Fill, Tag = id };
        card.Click += (_,_) => open(id);
        buttons.Add(card);
    }

    private static Control ListOrEmpty<T>(List<T> rows,string empty)
    {
        if (rows.Count == 0) return new Label { Text = empty, ForeColor = AppTheme.Muted,
            TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Fill, Font = AppTheme.Body };
        var grid = new DataGridView { Dock = DockStyle.Fill };
        AppTheme.Grid(grid);
        grid.DataSource = rows;
        return grid;
    }

    private Panel Section(string text,Control content)
    {
        var panel = new KhungThe { Dock = DockStyle.Fill, Margin = new Padding(6), Padding = new Padding(16,14,16,14) };
        var label = AppTheme.Label(text,AppTheme.Section);
        label.Dock = DockStyle.Top;
        label.Padding = new Padding(0,0,0,10);
        panel.Controls.Add(content);
        panel.Controls.Add(label);
        sections.Add(panel);
        return panel;
    }

    private void Arrange()
    {
        int n = ClientSize.Width >= LogicalToDeviceUnits(680) ? 4 : ClientSize.Width >= LogicalToDeviceUnits(390) ? 2 : 1;
        int wide = ClientSize.Width >= LogicalToDeviceUnits(710) ? 3 : 1;
        if (lastLayout == (n,wide,DeviceDpi)) return;
        lastLayout = (n,wide,DeviceDpi);
        int height = Math.Max(LogicalToDeviceUnits(132),AppTheme.Number.Height + AppTheme.Small.Height + LogicalToDeviceUnits(38 + 16*2 + 10));
        LayoutRows(cards,buttons,n,height);
        LayoutRows(panels,sections,wide,LogicalToDeviceUnits(280));
    }

    private static void LayoutRows(TableLayoutPanel layout,IEnumerable<Control> items,int count,int height)
    {
        layout.SuspendLayout();
        layout.Controls.Clear();
        layout.ColumnStyles.Clear();
        layout.RowStyles.Clear();
        layout.ColumnCount = count;
        layout.RowCount = (items.Count()+count-1)/count;
        for (int i=0;i<count;i++) layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/count));
        for (int i=0;i<layout.RowCount;i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute,height));
        int index = 0;
        foreach (var item in items)
        {
            layout.Controls.Add(item,index%count,index/count);
            index++;
        }
        layout.ResumeLayout();
    }
}

internal sealed class VongLuuThong : Control
{
    private readonly (string Label,int Count,Color Color)[] groups;
    private readonly int total;

    public VongLuuThong(IReadOnlyList<CuonSach> copies)
    {
        DoubleBuffered = true;
        total = copies.Count;
        groups = copies.GroupBy(x => x.TrangThaiLuuThong).OrderBy(x => x.Key)
            .Select(g => (AppTheme.Caption(g.Key.ToString()),g.Count(),g.Key switch {
                TrangThaiCuonSach.SanSang => Color.FromArgb(16,185,129),
                TrangThaiCuonSach.DangMuon => Color.FromArgb(59,130,246),
                TrangThaiCuonSach.ChoXetUuTien => Color.FromArgb(245,158,11),
                TrangThaiCuonSach.DangGiuCho => Color.FromArgb(139,92,246),
                TrangThaiCuonSach.DangSua => Color.FromArgb(249,115,22),
                TrangThaiCuonSach.Mat => Color.FromArgb(239,68,68),
                TrangThaiCuonSach.DaThanhLy => Color.FromArgb(148,163,184),
                _ => Color.FromArgb(203,213,225) })).ToArray();
        AccessibleName = string.Join(", ",groups.Select(g => $"{g.Label} {g.Count}"));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        int size = Math.Min(Width*2/5,Height-4);
        if (size < 12) return;
        var ring = new Rectangle(0,(Height-size)/2,size,size);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float start = -90;
        int line = AppTheme.Body.Height+4;
        int y = Math.Max(0,(Height-line*groups.Length)/2);
        foreach (var item in groups)
        {
            using var brush = new SolidBrush(item.Color);
            float sweep = 360f*item.Count/total;
            g.FillPie(brush,ring,start,sweep);
            start += sweep;
            g.FillEllipse(brush,size+8,y+line/2-5,10,10);
            TextRenderer.DrawText(g,$"{item.Label} · {item.Count}",AppTheme.Body,
                new Rectangle(size+23,y,Width-size-23,line),AppTheme.Ink,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            y += line;
        }
        ring.Inflate(-size/6,-size/6);
        g.FillEllipse(Brushes.White,ring);
        TextRenderer.DrawText(g,total.ToString(),AppTheme.Section,ring,AppTheme.Ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
