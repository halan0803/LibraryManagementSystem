using LibraryManagementSystem.Application.Interfaces;
using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Entities;
using LibraryManagementSystem.Domain.Enums;
using LibraryManagementSystem.Domain.Exceptions;

namespace LibraryManagementSystem.WinForms;

// Trang "Của tôi" cho độc giả (giống "Tài khoản của tôi" trong OPAC của Koha):
// một chỗ thấy sách đang mượn, đăng ký chờ, khoản phải trả, thông báo, và làm luôn trên từng dòng
// (gia hạn, hủy chờ) thay vì chọn tác vụ rồi gõ mã. Chỉ hiển thị và gọi Service có sẵn.
internal sealed class TrangCuaToi : UserControl
{
    private readonly NghiepVuMuon app;
    private readonly PhienLamViec session;
    private readonly IDongHo clock;
    private readonly Action<string> bao;

    private readonly Label chao = new() { AutoSize = true, Font = AppTheme.Heading, Padding = new Padding(4,0,4,0) };
    private readonly Label tomTat = new() { AutoSize = true, Font = AppTheme.Body, ForeColor = AppTheme.Muted, Padding = new Padding(4, 2, 4, 10) };
    private readonly KhuTab tabs = new() { Dock = DockStyle.Fill };
    private readonly DataGridView bangMuon = Bang(), bangCho = Bang(), bangNo = Bang(), bangThongBao = Bang();
    private readonly Button giaHan = AppTheme.Button("Gia hạn sách đã chọn", KieuNut.Chinh);
    private readonly ComboBox soNgay = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    private readonly Label lyDoMuon = AppTheme.Label("");
    private readonly Button huyCho = AppTheme.Button("Hủy đăng ký đã chọn", KieuNut.Nguy);
    private readonly Button choTiep = AppTheme.Button("Chọn: tiếp tục chờ bản thay thế?");
    private readonly Label lyDoCho = AppTheme.Label("");
    private ChiTietMuon[] dangMuon = [];
    private DangKyCho[] dangCho = [];

    public TrangCuaToi(NghiepVuMuon app, PhienLamViec session, IDongHo clock, Action timSach, Action<string> bao)
    {
        this.app = app;
        this.session = session;
        this.clock = clock;
        this.bao = bao;
        BackColor = AppTheme.Canvas;
        Padding = new Padding(U(20), U(16), U(20), U(16));

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, BackColor = AppTheme.Surface, Padding = new Padding(U(18), U(14), U(18), U(14)) };
        var tim = AppTheme.Button("Tìm sách để mượn hoặc đăng ký chờ (F3)", KieuNut.Chinh);
        tim.Click += (_, _) => timSach();
        top.Controls.AddRange([chao, tomTat, tim]);
        AppTheme.Round(top, 12);

        soNgay.Items.AddRange(["3", "5", "7"]);
        soNgay.FormattingEnabled = true;
        soNgay.Format += (_, e) => e.Value = $"Thêm {e.ListItem} ngày";
        soNgay.SelectedIndex = 2;
        soNgay.Width = U(140);
        giaHan.Click += (_, _) => GiaHan();
        huyCho.Click += (_, _) => HuyCho();
        choTiep.Click += (_, _) => ChonTiepTuc();
        lyDoMuon.ForeColor = lyDoCho.ForeColor = AppTheme.Muted;
                        BangKetQua.ToQuaHan(bangMuon);
        bangMuon.SelectionChanged += (_, _) => CapNhatNut();
        bangCho.SelectionChanged += (_, _) => CapNhatNut();

        tabs.Padding = new Padding(U(14), U(4), U(14), U(14));
        tabs.Them("Sách đang mượn", Tab(bangMuon, giaHan, soNgay, lyDoMuon));
        tabs.Them("Đang chờ", Tab(bangCho, huyCho, choTiep, lyDoCho));
        tabs.Them("Khoản phải trả", Tab(bangNo, AppTheme.Label("Thanh toán tại quầy thủ thư.")));
        tabs.Them("Thông báo", Tab(bangThongBao));

        var gap = new Panel { Dock = DockStyle.Top, Height = U(12) };
        Controls.Add(tabs);
        Controls.Add(gap);
        Controls.Add(top);
        TaiLai();
    }

    private static DataGridView Bang()
    {
        var g = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.None };
        AppTheme.Grid(g);
        g.DataBindingComplete += (_, _) =>
        {
            foreach (DataGridViewColumn c in g.Columns)
            {
                c.HeaderText = BangKetQua.Ten(c.Name);
                if (c.Name.StartsWith("Ma") && c.Name is "MaDong" or "MaDangKy") c.Visible = false;
            }
        };
        return g;
    }

    private int U(int value) => LogicalToDeviceUnits(value);

    // Một trang: bảng ở trên, hàng nút thao tác (căn giữa theo chiều dọc) ở dưới.
    private Control Tab(DataGridView bang, params Control[] nut)
    {
        var tab = new Panel { BackColor = AppTheme.Surface, Padding = new Padding(0, U(10), 0, 0) };
        if (nut.Length > 0)
        {
            var bar = AppTheme.Hang(U(10), nut);
            bar.Dock = DockStyle.Bottom;
            tab.Controls.Add(bar);
            tab.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = U(10) });
        }
        tab.Controls.Add(bang);
        bang.BringToFront();
        return tab;
    }

    private void TaiLai()
    {
        try
        {
            var homNay = clock.HomNay;
            var nv = app.TraCuuThongKe.XemNghiaVu(session);
            var tenSach = app.Sach.DanhSachDauSach(session).ToDictionary(x => x.MaDauSach, x => x.TenSach);
            var dauSachCua = app.Sach.DanhSachCuon(session).ToDictionary(x => x.MaCuon, x => x.MaDauSach);
            string Ten(string maCuon) => dauSachCua.TryGetValue(maCuon, out var ds) ? tenSach.GetValueOrDefault(ds, ds) : maCuon;

            dangMuon = nv.LichSuMuon.Where(x => x.TrangThai == TrangThaiMuon.DangMuon).OrderBy(x => x.HanTra).ToArray();
            dangCho = nv.HangCho.Where(x => x.ConHieuLuc()).ToArray();
            var no = nv.KhoanThu.Where(x => x.SoTienConNo() > 0).ToArray();
            var the = nv.The.OrderByDescending(x => x.TrangThai == TrangThaiThe.HienHanh).ThenByDescending(x => x.NgayCap).FirstOrDefault();
            var hoTen = TenDocGia(nv.MaDocGia);

            chao.Text = $"Xin chào, {hoTen}";
            int quaHan = dangMuon.Count(x => x.HanTra < homNay);
            var tinhTrangThe = the == null ? "chưa có thẻ" : the.ConHieuLuc(homNay) ? $"thẻ {the.MaThe} còn hạn đến {the.NgayHetHan:dd/MM/yyyy}" : $"thẻ {the.MaThe} không còn hiệu lực";
            tomTat.Text = $"Đang mượn {dangMuon.Length} cuốn" + (quaHan > 0 ? $" ({quaHan} quá hạn, cần mang trả)" : "") +
                $"   ·   Đang chờ {dangCho.Length}   ·   Còn nợ {no.Sum(x => x.SoTienConNo()):N0}đ   ·   {tinhTrangThe}";
            tomTat.ForeColor = quaHan > 0 || no.Length > 0 ? AppTheme.DangerInk : AppTheme.Muted;

            bangMuon.DataSource = dangMuon.Select(x => new
            {
                x.MaDong, x.MaCuon, TenSach = Ten(x.MaCuon), NgayMuon = x.NgayMuon.ToString("dd/MM/yyyy"),
                HanTra = x.HanTra.ToString("yyyy-MM-dd"),
                ConLai = x.HanTra < homNay ? $"Quá hạn {homNay.DayNumber - x.HanTra.DayNumber} ngày" : $"Còn {x.HanTra.DayNumber - homNay.DayNumber} ngày",
                DaGiaHan = x.DaGiaHan ? "Đã gia hạn" : "Chưa"
            }).ToList();
            bangCho.DataSource = dangCho.Select(x => new
            {
                x.MaDangKy, x.MaCuon, TenSach = Ten(x.MaCuon), NgayDangKy = x.NgayDangKy.ToLocalTime().ToString("dd/MM/yyyy"),
                x.ThuTu, TrangThai = AppTheme.Caption(x.TrangThai.ToString())
            }).ToList();
            bangNo.DataSource = no.Select(x => new
            {
                Loai = AppTheme.Caption(x.Loai.ToString()), SoTienConNo = $"{x.SoTienConNo():N0}đ", TrangThai = AppTheme.Caption(x.TrangThai.ToString())
            }).ToList();
            bangThongBao.DataSource = app.ThongBao.DanhSach(session).OrderByDescending(x => x.ThoiDiemTao)
                .Select(x => new { ThoiDiem = x.ThoiDiemTao.ToLocalTime().ToString("dd/MM/yyyy HH:mm"), x.NoiDung }).ToList();
            tabs.DatTen(0, $"Sách đang mượn ({dangMuon.Length})");
            tabs.DatTen(1, $"Đang chờ ({dangCho.Length})");
            tabs.DatTen(2, $"Khoản phải trả ({no.Length})");
            CapNhatNut();
        }
        catch (Exception ex) when (ex is NghiepVuException or IOException)
        {
            bao(GoiYLoi.MotDong(ex));
        }
    }

    private string TenDocGia(string maDocGia)
    {
        // Độc giả không được xem danh sách mọi độc giả; họ tên lấy từ lượt đang mượn của chính mình (nếu có).
        try { return app.TraCuuThongKe.DanhSachDangMuon(session).FirstOrDefault(x => x.MaDocGia == maDocGia)?.HoTen ?? maDocGia; }
        catch (NghiepVuException) { return maDocGia; }
    }

    private ChiTietMuon? MuonDangChon() =>
        bangMuon.CurrentRow?.Index is int i and >= 0 && i < dangMuon.Length ? dangMuon[i] : null;

    private DangKyCho? ChoDangChon() =>
        bangCho.CurrentRow?.Index is int i and >= 0 && i < dangCho.Length ? dangCho[i] : null;

    // Chỉ gợi ý trên giao diện; GiaHanService vẫn là nơi quyết định.
    private void CapNhatNut()
    {
        var m = MuonDangChon();
        string? lyDo = m == null ? "Chọn một cuốn trong bảng." :
            m.DaGiaHan ? "Cuốn này đã gia hạn một lần." :
            m.HanTra < clock.HomNay ? "Sách đã quá hạn: mang đến quầy để trả." : null;
        giaHan.Enabled = lyDo == null;
        lyDoMuon.Text = lyDo ?? "";
        var c = ChoDangChon();
        huyCho.Enabled = c != null;
        choTiep.Enabled = c?.TrangThai == TrangThaiDangKyCho.TamDung;
        lyDoCho.Text = c == null ? "Chọn một đăng ký trong bảng." : "";
    }

    private void GiaHan()
    {
        if (MuonDangChon() is not { } m) return;
        try
        {
            var han = app.GiaHan.GiaHan(session, Guid.NewGuid().ToString(), m.MaDong, int.Parse(soNgay.SelectedItem!.ToString()!));
            TaiLai();
            bao($"✓ Đã gia hạn cuốn {m.MaCuon}. Hạn trả mới: {han:dd/MM/yyyy}.");
        }
        catch (NghiepVuException ex) { GoiYLoi.Hien(this, ex, "Gia hạn"); }
    }

    // Hàng chờ tạm dừng vì cuốn mất/hỏng: độc giả chọn tiếp tục chờ bản thay thế hay rời hàng chờ.
    private void ChonTiepTuc()
    {
        if (ChoDangChon() is not { } c) return;
        var tl = MessageBox.Show(this, $"Cuốn {c.MaCuon} đang chờ bản thay thế.\r\nYes: tiếp tục chờ · No: rời hàng chờ.",
            "Chờ bản thay thế", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (tl == DialogResult.Cancel) return;
        try
        {
            app.HangCho.ChonTiepTuc(session, Guid.NewGuid().ToString(), c.MaDangKy, tl == DialogResult.Yes);
            TaiLai();
            bao(tl == DialogResult.Yes ? "✓ Đã chọn tiếp tục chờ bản thay thế." : "✓ Đã rời hàng chờ.");
        }
        catch (NghiepVuException ex) { GoiYLoi.Hien(this, ex, "Chờ bản thay thế"); }
    }

    private void HuyCho()
    {
        if (ChoDangChon() is not { } c) return;
        if (MessageBox.Show(this, $"Hủy đăng ký chờ cuốn {c.MaCuon}? Bạn sẽ mất vị trí trong hàng chờ.", "Hủy đăng ký",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        try
        {
            app.HangCho.HuyDangKy(session, Guid.NewGuid().ToString(), c.MaDangKy, "Độc giả tự hủy");
            TaiLai();
            bao($"✓ Đã hủy đăng ký chờ cuốn {c.MaCuon}.");
        }
        catch (NghiepVuException ex) { GoiYLoi.Hien(this, ex, "Hủy đăng ký"); }
    }
}
