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
    private readonly List<Button> buttons = new();
    private readonly List<Panel> sections = new();
    private readonly Action<ChiSo> open;
    private (int Cards,int Panels,int Dpi) lastLayout;

    public Dashboard(NghiepVuMuon app, PhienLamViec session, DateOnly today, Action<ChiSo> open)
    {
        this.open = open;
        AutoScroll = true;
        DoubleBuffered = true;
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

        Add(ChiSo.DauSach,"Đầu sách",titles.Count,AppTheme.Side,"\uE8F1");
        Add(ChiSo.CuonSach,"Cuốn sách",copies.Count,AppTheme.Primary,"\uE736");
        Add(ChiSo.SanSang,"Có thể cho mượn",copies.Count(x => x.CoTheMuon()),AppTheme.Mint,"\uE73E");
        Add(ChiSo.DangMuon,reader ? "Sách tôi đang mượn" : "Cuốn đang mượn",
            reader ? loans.Length : copies.Count(x => x.TrangThaiLuuThong == TrangThaiCuonSach.DangMuon),AppTheme.Sand,"\uE8CB");
        Add(ChiSo.QuaHan,reader ? "Sách tôi quá hạn" : "Lượt mượn quá hạn",
            report?.QuaHan.Length ?? loans.Count(x => x.HanTra < today),AppTheme.Rose,"\uE7BA");
        Add(ChiSo.DangCho,reader ? "Tôi đang chờ" : "Đăng ký đang chờ",waiting,AppTheme.Sand,"\uE823");
        if (personal != null)
        {
            Add(ChiSo.CongNo,"Khoản tôi còn nợ",money,AppTheme.Side,"\uE8C7");
            var card = personal.The.OrderByDescending(x => x.TrangThai == TrangThaiThe.HienHanh)
                .ThenByDescending(x => x.NgayCap).FirstOrDefault();
            string state = card == null ? "Chưa có thẻ" :
                card.ConHieuLuc(today) ? "Còn hạn" :
                card.TrangThai != TrangThaiThe.HienHanh ? AppTheme.Caption(card.TrangThai.ToString()) :
                card.NgayHetHan < today ? "Hết hạn" : "Chưa hiệu lực";
            Add(ChiSo.The,"Thẻ của tôi",state,AppTheme.Mint,"\uE77B");
        }
        else
        {
            Add(ChiSo.DocGia,"Độc giả",app.HoSo.DanhSach(session).Count,AppTheme.Side,"\uE716");
            Add(ChiSo.The,"Thẻ còn hiệu lực",app.The.DanhSach(session).Count(x => x.ConHieuLuc(today)),AppTheme.Mint,"\uE77B");
        }

        var chart = new VongLuuThong(copies) { Dock = DockStyle.Fill };
        var circulation = Section("Lưu thông toàn thư viện",chart);
        if (!reader)
        {
            var amount = AppTheme.Button("Tổng phải thu · " + money,AppTheme.Side);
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
        Controls.Add(panels);
        Controls.Add(cards);
        Resize += (_,_) => Arrange();
        Arrange();
    }

    internal static ChiTietMuon[] MyLoans(NghiaVuDocGia data) =>
        data.LichSuMuon.Where(x => x.TrangThai == TrangThaiMuon.DangMuon).ToArray();

    private void Add(ChiSo id,string text,object value,Color color,string icon)
    {
        var button = new Button {
            Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            AccessibleName = $"{text} · {value}", Tag = id, BackColor = color, ForeColor = AppTheme.Ink,
            Margin = new Padding(6), UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(color,.04f);
        button.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(color,.12f);
        AppTheme.Round(button,12);
        button.Paint += (_,e) => {
            int inset = button.LogicalToDeviceUnits(10);
            var area = Rectangle.Inflate(button.ClientRectangle,-inset,-inset);
            const TextFormatFlags left = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
            void Draw(string label, Font font, TextFormatFlags flags) =>
                TextRenderer.DrawText(e.Graphics,label,font,area,AppTheme.Ink,flags);
            Draw(icon,AppTheme.Symbol,left | TextFormatFlags.Top);
            Draw("\uE72A",AppTheme.Symbol,TextFormatFlags.Right | TextFormatFlags.Top);
            string number = value.ToString()!;
            var font = TextRenderer.MeasureText(number,AppTheme.Heading).Width <= area.Width ? AppTheme.Heading : AppTheme.Section;
            Draw(number,font,left | TextFormatFlags.VerticalCenter);
            Draw(text,AppTheme.Body,left | TextFormatFlags.Bottom);
        };
        button.Click += (_,_) => open(id);
        buttons.Add(button);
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
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(6), Padding = new Padding(14) };
        AppTheme.Round(panel,12);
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
        int height = Math.Max(LogicalToDeviceUnits(112),AppTheme.Heading.Height + AppTheme.Symbol.Height + AppTheme.Body.Height + LogicalToDeviceUnits(32));
        LayoutRows(cards,buttons,n,height);
        LayoutRows(panels,sections,wide,LogicalToDeviceUnits(260));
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
                TrangThaiCuonSach.SanSang => Color.FromArgb(110,208,174),
                TrangThaiCuonSach.DangMuon => Color.FromArgb(122,169,231),
                TrangThaiCuonSach.ChoXetUuTien => Color.SandyBrown,
                TrangThaiCuonSach.DangGiuCho => Color.Plum,
                TrangThaiCuonSach.DangSua => Color.LightCoral,
                TrangThaiCuonSach.Mat => Color.RosyBrown,
                TrangThaiCuonSach.DaThanhLy => Color.Silver,
                _ => Color.LightSlateGray })).ToArray();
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
