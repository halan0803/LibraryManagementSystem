using LibraryManagementSystem.Application.Interfaces;
using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Entities;
using LibraryManagementSystem.Domain.Enums;
using LibraryManagementSystem.Domain.Exceptions;

namespace LibraryManagementSystem.WinForms;

// Màn hình quầy lưu thông lấy độc giả làm trung tâm (theo cách Koha, Evergreen, FOLIO tổ chức quầy):
// quét/gõ thẻ -> thấy ngay hồ sơ, cảnh báo -> quét từng cuốn để mượn hoặc trả -> thu tiền bằng cách tích chọn.
// Form chỉ hiển thị và gọi Service có sẵn; mọi quy tắc nghiệp vụ vẫn do tầng Business kiểm tra.
internal sealed class QuayLuuThong : Form
{
    private readonly NghiepVuMuon app;
    private readonly PhienLamViec session;
    private readonly IDongHo clock;

    private readonly TextBox oThe = new() { PlaceholderText = "Mã thẻ, mã độc giả, mã trường hoặc tên" };
    private readonly Label thongTin = new() { AutoSize = true, Font = AppTheme.Strong };
    private readonly Label canhBao = new() { AutoSize = true, Font = AppTheme.Body, ForeColor = AppTheme.DangerInk };
    // Dòng báo kết quả thao tác (thành công / lỗi): nằm ngay dưới thông tin độc giả, cao tự giãn theo nội dung.
    private readonly Label trangThai = new() { AutoSize = true, Dock = DockStyle.Fill, BackColor = AppTheme.Surface, ForeColor = AppTheme.Muted };

    private readonly TextBox oCuonMuon = new() { PlaceholderText = "Quét hoặc gõ mã cuốn rồi Enter" };
    private readonly DataGridView bangChoMuon = TaoBang();
    private readonly List<CuonSach> choMuon = new();

    private readonly TextBox oCuonTra = new() { PlaceholderText = "Quét hoặc gõ mã cuốn rồi Enter" };
    private readonly ComboBox tinhTrangTra = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox minhChung = new() { PlaceholderText = "Mô tả hư hỏng / số biên bản (bắt buộc nếu hư)" };

    private readonly DataGridView bangNo = TaoBang(false);
    private readonly TextBox canCuThu = new() { Text = "Thu tiền mặt tại quầy" };

    private readonly DataGridView bangDangMuon = TaoBang();
    private readonly ComboBox soNgayGiaHan = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly KhuTab tabs = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };

    private DocGia? docGia;
    private TheThuVien? the;
    private Dictionary<string, string> tenSach = new();

    public QuayLuuThong(NghiepVuMuon app, PhienLamViec session, IDongHo clock)
    {
        this.app = app;
        this.session = session;
        this.clock = clock;
        Text = "Quầy lưu thông";
        Font = AppTheme.Body;
        BackColor = AppTheme.Canvas;
        ForeColor = AppTheme.Ink;
        // Kích thước tự tính theo DPI (U), không dựa vào cơ chế tự phóng của form nhúng.
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.CenterParent;
        WindowState = FormWindowState.Maximized;
        KeyPreview = true;

        // ---- Thanh trên: ô thẻ + nút ----
        var oTheField = new OTruong("\uE8D4", "Thẻ độc giả", new Font("Segoe UI", 11), hop: oThe) { Rong = 340 };
        var tim = AppTheme.Button("Mở hồ sơ", KieuNut.Chinh);
        var ketThuc = AppTheme.Button("Kết thúc lượt (Esc)");
        tim.Click += (_, _) => MoDocGia(oThe.Text);
        ketThuc.Click += (_, _) => KetThucLuot();
        oThe.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; MoDocGia(oThe.Text); } };
        var top = AppTheme.Hang(U(10), AppTheme.Label("Thẻ độc giả", AppTheme.Strong), oTheField, tim, ketThuc);

        // ---- Thẻ thông tin độc giả và cảnh báo: nền nhạt bo góc, vạch màu nhấn bên trái ----
        var info = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            Padding = new Padding(U(20), U(12), U(16), U(12)), Margin = new Padding(0, U(12), 0, U(8)), BackColor = AppTheme.AccentSoft };
        info.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.Clear(AppTheme.NenCha(info));
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var path = AppTheme.Bo(new Rectangle(0, 0, info.Width - 1, info.Height - 1), U(10)))
            using (var nen = new SolidBrush(AppTheme.AccentSoft)) g.FillPath(nen, path);
            using var vach = new SolidBrush(AppTheme.Accent);
            g.FillRectangle(vach, 0, U(10), U(4), Math.Max(0, info.Height - U(20)));
        };
        info.Resize += (_, _) => info.Invalidate();
        thongTin.Margin = new Padding(0, 0, 0, U(4));
        canhBao.Margin = Padding.Empty;
        info.Controls.AddRange([thongTin, canhBao]);

        trangThai.Padding = new Padding(U(14), U(8), U(14), U(8));
        trangThai.Margin = new Padding(0, 0, 0, U(10));

        // ---- Các tab thao tác ----
        tabs.Padding = new Padding(U(14), U(4), U(14), U(14));
        tabs.Margin = Padding.Empty;
        tabs.Them("Mượn sách", TaoTabMuon());
        tabs.Them("Trả sách", TaoTabTra());
        tabs.Them("Thu tiền", TaoTabThu());

        // ---- Phần dưới: các cuốn độc giả đang mượn (quá hạn tô đỏ) + gia hạn ----
        var duoi = new KhungThe { Dock = DockStyle.Fill, Padding = new Padding(U(16), U(10), U(16), U(14)), Margin = new Padding(0, U(12), 0, 0) };
        soNgayGiaHan.Items.AddRange(["3", "5", "7"]);
        soNgayGiaHan.SelectedIndex = 2;
        soNgayGiaHan.Width = U(72);
        var giaHan = AppTheme.Button("Gia hạn dòng đã chọn");
        giaHan.Click += (_, _) => GiaHan();
        var thanhGiaHan = AppTheme.Hang(U(10), AppTheme.Label("Sách đang mượn", AppTheme.Section), AppTheme.Hint("dòng đỏ là quá hạn"),
            AppTheme.Label("Số ngày mở cửa"), soNgayGiaHan, giaHan);
        thanhGiaHan.Dock = DockStyle.Top;
        var cachDuoi = new Panel { Dock = DockStyle.Top, Height = U(8) };
        BangKetQua.ToQuaHan(bangDangMuon);
        AppTheme.ChuKhiTrong(bangDangMuon, () => docGia is null ? "Chưa mở hồ sơ độc giả." : "Độc giả không có sách đang mượn.");
        duoi.Controls.Add(bangDangMuon);
        duoi.Controls.Add(cachDuoi);
        duoi.Controls.Add(thanhGiaHan);

        // ---- Bố cục: tab thao tác và bảng đang mượn chia đôi phần còn lại ----
        // Cửa sổ nhỏ hơn kích thước tối thiểu thì cả trang cuộn được (lăn chuột) thay vì bị bóp méo.
        layout.Padding = new Padding(U(20), U(16), U(20), U(16));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        layout.Controls.Add(top, 0, 0);
        layout.Controls.Add(info, 0, 1);
        layout.Controls.Add(trangThai, 0, 2);
        layout.Controls.Add(tabs, 0, 3);
        layout.Controls.Add(duoi, 0, 4);
        // Nhãn dài tự xuống dòng theo bề rộng trang.
        layout.Resize += (_, _) =>
        {
            int w = Math.Max(U(200), layout.ClientSize.Width - layout.Padding.Horizontal);
            thongTin.MaximumSize = canhBao.MaximumSize = new Size(w - info.Padding.Horizontal, 0);
            trangThai.MaximumSize = new Size(w, 0);
        };
        var cuon = new Panel { Dock = DockStyle.Fill, AutoScroll = true, AutoScrollMinSize = new Size(U(760), U(720)) };
        cuon.Controls.Add(layout);
        Controls.Add(cuon);

        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) { e.Handled = true; KetThucLuot(); } };
        Shown += (_, _) => { KetThucLuot(); oThe.Focus(); };
    }

    private static DataGridView TaoBang(bool chiDoc = true)
    {
        var g = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White };
        AppTheme.Grid(g);
        // AppTheme.Grid đặt cột theo nội dung; ở quầy cho cột giãn đầy bảng.
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.ReadOnly = chiDoc;
        return g;
    }

    // ---------------- Tab Mượn ----------------
    private Control TaoTabMuon()
    {
        var tab = new Panel { BackColor = AppTheme.Surface, Padding = new Padding(0, U(12), 0, 0) };
        var bo = AppTheme.Button("Bỏ cuốn đã chọn", KieuNut.Nguy);
        var lap = AppTheme.Button("Lập phiếu mượn", KieuNut.Chinh);
        oCuonMuon.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; ThemCuonMuon(); } };
        bo.Click += (_, _) =>
        {
            if (bangChoMuon.CurrentRow is { Index: >= 0 } r && r.Index < choMuon.Count) { choMuon.RemoveAt(r.Index); VeChoMuon(); }
        };
        lap.Click += (_, _) => LapPhieuMuon();
        var bar = AppTheme.Hang(U(10), AppTheme.Label("Mã cuốn"), new OTruong("\uE8F1", "Mã cuốn mượn", AppTheme.Body, hop: oCuonMuon) { Rong = 300 }, lap, bo);
        bar.Dock = DockStyle.Top;
        AppTheme.ChuKhiTrong(bangChoMuon, () => docGia is null
            ? "Mở hồ sơ độc giả trước, sau đó quét từng cuốn để thêm vào phiếu mượn."
            : "Quét hoặc gõ mã cuốn rồi nhấn Enter để thêm vào phiếu mượn.");
        tab.Controls.Add(bangChoMuon);
        tab.Controls.Add(new Panel { Dock = DockStyle.Top, Height = U(10) });
        tab.Controls.Add(bar);
        return tab;
    }

    private void ThemCuonMuon()
    {
        var ma = oCuonMuon.Text.Trim();
        oCuonMuon.Clear();
        if (ma.Length == 0) return;
        if (docGia is null) { Bao("Hãy mở hồ sơ độc giả trước khi quét sách.", true); oThe.Focus(); return; }
        if (choMuon.Any(x => string.Equals(x.MaCuon, ma, StringComparison.OrdinalIgnoreCase))) { Bao($"Cuốn {ma} đã có trong danh sách.", true); return; }
        try
        {
            var cuon = app.KhoSach.TimCuon(session, ma);
            if (cuon is null) { Bao($"Không tìm thấy cuốn {ma}.", true); return; }
            // Cảnh báo sớm (giống cảnh báo vàng của Koha); quyết định cuối vẫn ở MuonTraService.
            if (!cuon.CoTheMuon())
                Bao($"Lưu ý: cuốn {ma} đang ở trạng thái {AppTheme.Caption(cuon.TrangThaiLuuThong.ToString())}, có thể không mượn được.", true);
            else Bao($"Đã thêm {ma} · {TenSach(cuon.MaDauSach)}");
            choMuon.Add(cuon);
            VeChoMuon();
        }
        catch (NghiepVuException ex) { Bao(GoiYLoi.MotDong(ex), true); }
    }

    private void VeChoMuon() => bangChoMuon.DataSource = choMuon.Select(c => new
    {
        MaCuon = c.MaCuon, TenSach = TenSach(c.MaDauSach),
        TrangThai = AppTheme.Caption(c.TrangThaiLuuThong.ToString()), TinhTrang = AppTheme.Caption(c.TinhTrangVatLy.ToString())
    }).ToList();

    private void LapPhieuMuon()
    {
        if (the is null || docGia is null) { Bao("Chưa mở hồ sơ độc giả.", true); return; }
        if (choMuon.Count == 0) { Bao("Chưa có cuốn nào trong danh sách mượn.", true); oCuonMuon.Focus(); return; }
        try
        {
            // Đọc lại phiên bản dữ liệu ngay trước khi lập phiếu để tránh xung đột.
            var ds = choMuon.Select(c => new CuonMuon(c.MaCuon, app.KhoSach.TimCuon(session, c.MaCuon)!.PhienBanDuLieu)).ToArray();
            var bienNhan = app.MuonTra.LapPhieuMuon(session, Guid.NewGuid().ToString(), the.MaThe, ds);
            var sach = string.Join(", ", choMuon.Select(c => $"{c.MaCuon} ({TenSach(c.MaDauSach)})"));
            var noiDung = $"BIÊN NHẬN MƯỢN SÁCH\r\nPhiếu: {bienNhan.MaPhieu}\r\nĐộc giả: {docGia.HoTen} ({docGia.MaDocGia}) · Thẻ {the.MaThe}\r\n" +
                $"Ngày mượn: {clock.HomNay:dd/MM/yyyy}\r\nHạn trả: {bienNhan.HanTra:dd/MM/yyyy}\r\nSách: {sach}\r\n";
            choMuon.Clear();
            VeChoMuon();
            TaiLai();
            Bao($"✓ Đã mượn. Hạn trả {bienNhan.HanTra:dd/MM/yyyy}.");
            if (MessageBox.Show(this, noiDung + "\r\nLưu biên nhận ra file?", "Lập phiếu thành công",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Information, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                LuuBienNhan($"bien-nhan-muon-{clock.HomNay:yyyyMMdd}.txt", noiDung);
        }
        catch (Exception ex) when (ex is NghiepVuException or IOException or ArgumentException)
        { Bao(GoiYLoi.MotDong(ex), true); }
    }

    // ---------------- Tab Trả ----------------
    private Control TaoTabTra()
    {
        var tab = new Panel { BackColor = AppTheme.Surface, Padding = new Padding(0, U(12), 0, 0), AutoScroll = true };
        tinhTrangTra.FormattingEnabled = true;
        tinhTrangTra.Format += (_, e) => e.Value = AppTheme.Caption(e.ListItem?.ToString() ?? "");
        tinhTrangTra.Items.AddRange(Enum.GetNames<TinhTrangSach>());
        tinhTrangTra.SelectedIndex = 0;
        tinhTrangTra.Width = U(170);
        var nhan = AppTheme.Button("Nhận trả", KieuNut.ThanhCong);
        nhan.Click += (_, _) => NhanTra();
        oCuonTra.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; NhanTra(); } };
        // Hai hàng cùng cột nhãn rộng bằng nhau để ô nhập thẳng mép.
        var luoi = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, RowCount = 3, Dock = DockStyle.Top, Margin = Padding.Empty };
        luoi.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        luoi.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        Label Nhan(string t) { var l = AppTheme.Label(t); l.Anchor = AnchorStyles.Left; l.Margin = new Padding(0, U(4), U(12), U(4)); return l; }
        var hang1 = AppTheme.Hang(U(10), new OTruong("\uE8F1", "Mã cuốn trả", AppTheme.Body, hop: oCuonTra) { Rong = 300 },
            AppTheme.Label("Tình trạng"), tinhTrangTra, nhan);
        var hang2 = AppTheme.Hang(U(10), new OTruong("\uE70F", "Minh chứng", AppTheme.Body, hop: minhChung) { Rong = 560 });
        hang1.Anchor = hang2.Anchor = AnchorStyles.Left;
        hang1.Margin = hang2.Margin = new Padding(0, U(4), 0, U(4));
        luoi.Controls.Add(Nhan("Mã cuốn"), 0, 0);
        luoi.Controls.Add(hang1, 1, 0);
        luoi.Controls.Add(Nhan("Minh chứng"), 0, 1);
        luoi.Controls.Add(hang2, 1, 1);
        var goiY = AppTheme.Hint("Không cần mở hồ sơ trước: hệ thống tự tìm lượt đang mượn của cuốn sách. Ngày nhận là hôm nay.");
        goiY.Margin = new Padding(0, U(10), 0, 0);
        luoi.Controls.Add(new Label { AutoSize = true }, 0, 2);
        luoi.Controls.Add(goiY, 1, 2);
        tab.Controls.Add(luoi);
        return tab;
    }

    private void NhanTra()
    {
        var ma = oCuonTra.Text.Trim();
        if (ma.Length == 0) { oCuonTra.Focus(); return; }
        try
        {
            var cuon = app.KhoSach.TimCuon(session, ma);
            if (cuon is null) { Bao($"Không tìm thấy cuốn {ma}.", true); return; }
            // Tìm dòng mượn đang mở của cuốn này (cùng cách ThuVien.FromRow đang làm), không bắt gõ mã dòng mượn.
            var dong = app.TraCuuThongKe.ThongKe(session, DateOnly.MinValue, DateOnly.MaxValue).DangMuon
                .FirstOrDefault(x => string.Equals(x.MaCuon, cuon.MaCuon, StringComparison.OrdinalIgnoreCase) && x.TrangThai is TrangThaiMuon.DangMuon or TrangThaiMuon.MatChoXuLy);
            if (dong is null) { Bao($"Cuốn {ma} không có lượt đang mượn.", true); return; }
            var tinhTrang = Enum.Parse<TinhTrangSach>(tinhTrangTra.SelectedItem!.ToString()!);
            var kq = app.MuonTra.TraTungCuon(session, Guid.NewGuid().ToString(), dong.MaDong, cuon.MaCuon,
                cuon.PhienBanDuLieu, clock.HomNay, tinhTrang, string.IsNullOrWhiteSpace(minhChung.Text) ? null : minhChung.Text.Trim());
            oCuonTra.Clear();
            minhChung.Clear();
            tinhTrangTra.SelectedIndex = 0;
            var thongBao = $"✓ Đã nhận {cuon.MaCuon} · {TenSach(cuon.MaDauSach)}.";
            if (kq.TienPhat > 0) thongBao += $" Phạt quá hạn {kq.TienPhat:N0}đ (xem tab Thu tiền).";
            if (kq.MaSuCo is not null) thongBao += " Đã lập biên bản hư hỏng.";
            // Mở luôn hồ sơ của người vừa trả để thu tiền nếu có.
            var maDocGia = app.TraCuuThongKe.ThongKe(session, DateOnly.MinValue, DateOnly.MaxValue).ChuaThu
                .FirstOrDefault(x => x.MaDongMuon == dong.MaDong)?.MaDocGia;
            if (maDocGia is not null && docGia?.MaDocGia != maDocGia) MoDocGia(maDocGia);
            else TaiLai();
            Bao(thongBao, kq.TienPhat > 0 || kq.MaSuCo is not null);
            oCuonTra.Focus();
        }
        catch (Exception ex) when (ex is NghiepVuException or ArgumentException)
        { Bao(GoiYLoi.MotDong(ex), true); }
    }

    // ---------------- Tab Thu tiền ----------------
    private Control TaoTabThu()
    {
        var tab = new Panel { BackColor = AppTheme.Surface, Padding = new Padding(0, U(12), 0, 0) };
        var thu = AppTheme.Button("Xác nhận thu các khoản đã tích", KieuNut.ThanhCong);
        thu.Click += (_, _) => ThuTien();
        var bar = AppTheme.Hang(U(10), AppTheme.Label("Căn cứ"), new OTruong("\uE8A5", "Căn cứ thu", AppTheme.Body, hop: canCuThu) { Rong = 300 }, thu);
        bar.Dock = DockStyle.Top;
        var goiY = AppTheme.Hint("Tích ô \"Thu\" ở các khoản cần thu; có thể sửa số tiền ở cột Số thu (ví dụ 15.000).");
        goiY.Dock = DockStyle.Top;
        goiY.Padding = new Padding(0, U(6), 0, U(8));
        bangNo.ReadOnly = false;
        bangNo.EditMode = DataGridViewEditMode.EditOnEnter;
        AppTheme.ChuKhiTrong(bangNo, () => docGia is null ? "Chưa mở hồ sơ độc giả." : "Độc giả không có khoản nào cần thu.");
        tab.Controls.Add(bangNo);
        tab.Controls.Add(goiY);
        tab.Controls.Add(bar);
        return tab;
    }

    private int U(int value) => LogicalToDeviceUnits(value);

    // Ctrl+Tab / Ctrl+Shift+Tab chuyển giữa các tab Mượn – Trả – Thu tiền.
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Tab)) { tabs.ChonTrang(tabs.Chon + 1); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.Tab)) { tabs.ChonTrang(tabs.Chon - 1); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void VeBangNo(IEnumerable<KhoanThu> khoan)
    {
        bangNo.Columns.Clear();
        bangNo.DataSource = null;
        bangNo.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Chon", HeaderText = "Thu", Width = U(60), FillWeight = 30 });
        foreach (var (ten, tieuDe) in new[] { ("MaKhoan", "Mã khoản"), ("Loai", "Loại"), ("ConNo", "Còn nợ"), ("SoThu", "Số thu") })
            bangNo.Columns.Add(new DataGridViewTextBoxColumn { Name = ten, HeaderText = tieuDe, ReadOnly = ten != "SoThu" });
        foreach (var k in khoan)
            bangNo.Rows.Add(true, k.MaKhoan, AppTheme.Caption(k.Loai.ToString()), $"{k.SoTienConNo():N0}", $"{k.SoTienConNo():0}");
    }

    private void ThuTien()
    {
        bangNo.EndEdit();
        try
        {
            var chon = bangNo.Rows.Cast<DataGridViewRow>().Where(r => r.Cells["Chon"].Value is true)
                .Select(r => new TienThu(r.Cells["MaKhoan"].Value!.ToString()!, DuLieuNhap.DocTien(r.Cells["SoThu"].Value?.ToString() ?? "")))
                .ToArray();
            if (chon.Length == 0) { Bao("Chưa tích khoản nào.", true); return; }
            if (MessageBox.Show(this, $"Thu {chon.Sum(x => x.SoTien):N0}đ cho {chon.Length} khoản?", "Xác nhận thu tiền",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            var phieu = app.ThanhToan.XacNhanThu(session, Guid.NewGuid().ToString(), chon, canCuThu.Text);
            TaiLai();
            Bao($"✓ Đã thu {phieu.TongTien:N0}đ. Phiếu thu {phieu.MaPhieuThu}.");
        }
        catch (Exception ex) when (ex is NghiepVuException or ArgumentException)
        { Bao(GoiYLoi.MotDong(ex), true); }
    }

    // ---------------- Hồ sơ độc giả ----------------
    private void MoDocGia(string ma)
    {
        ma = ma.Trim();
        if (ma.Length == 0) { oThe.Focus(); return; }
        try
        {
            var cacThe = app.The.DanhSach(session);
            var dsDocGia = app.HoSo.DanhSach(session);
            var theTim = cacThe.FirstOrDefault(x => string.Equals(x.MaThe, ma, StringComparison.OrdinalIgnoreCase));
            var dg = theTim is not null
                ? dsDocGia.FirstOrDefault(x => x.MaDocGia == theTim.MaDocGia)
                : dsDocGia.FirstOrDefault(x => string.Equals(x.MaDocGia, ma, StringComparison.OrdinalIgnoreCase)
                                            || string.Equals(x.MaTruong, ma, StringComparison.OrdinalIgnoreCase));
            // Không khớp mã: tìm theo tên (không phân biệt dấu, hoa thường), nhiều người trùng thì cho chọn.
            if (dg is null)
            {
                var so = System.Globalization.CultureInfo.CurrentCulture.CompareInfo;
                var theoTen = dsDocGia.Where(x => so.IndexOf(x.HoTen, ma,
                    System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0).ToArray();
                dg = theoTen.Length == 1 ? theoTen[0] : theoTen.Length > 1 ? ChonDocGia(theoTen) : null;
                if (dg is null && theoTen.Length > 1) return;
            }
            if (dg is null) { Bao($"Không tìm thấy thẻ, mã độc giả, mã trường hoặc tên \"{ma}\".", true); return; }
            docGia = dg;
            // Ưu tiên thẻ hiện hành của độc giả; nếu quét thẻ cũ thì vẫn báo.
            the = cacThe.FirstOrDefault(x => x.MaDocGia == dg.MaDocGia && x.TrangThai == TrangThaiThe.HienHanh) ?? theTim;
            oThe.Text = the?.MaThe ?? dg.MaDocGia;
            TaiLai();
            oCuonMuon.Focus();
        }
        catch (NghiepVuException ex) { Bao(GoiYLoi.MotDong(ex), true); }
    }

    private void TaiLai()
    {
        if (docGia is null) return;
        var homNay = clock.HomNay;
        var nv = app.TraCuuThongKe.XemNghiaVu(session, docGia.MaDocGia);
        tenSach = app.Sach.DanhSachDauSach(session).ToDictionary(x => x.MaDauSach, x => x.TenSach);
        var dangMuon = nv.LichSuMuon.Where(x => x.NgayKetThucNghiaVu is null && x.NgayNhan is null).ToArray();
        var no = nv.KhoanThu.Where(x => x.SoTienConNo() > 0 && x.TrangThai != TrangThaiKhoanThu.ChoDoiSoat).ToArray();
        var choDoiSoat = nv.KhoanThu.Count(x => x.TrangThai == TrangThaiKhoanThu.ChoDoiSoat);
        int soNghiaVu = nv.LichSuMuon.Count(x => x.NgayKetThucNghiaVu is null);
        int quaHan = dangMuon.Count(x => x.HanTra < homNay);

        thongTin.Text = $"{docGia.HoTen}   ·   {AppTheme.Caption(docGia.LoaiDocGia.ToString())}   ·   Mã độc giả {docGia.MaDocGia}   ·   Mã trường {docGia.MaTruong}\r\n" +
            $"Thẻ {the?.MaThe ?? "(chưa có)"} hết hạn {the?.NgayHetHan:dd/MM/yyyy}   ·   Đang mượn {dangMuon.Length}/{docGia.GioiHanCuon()} cuốn" +
            $" ({docGia.SoNgayMuon()} ngày/lượt)   ·   Quá hạn {quaHan}   ·   Còn nợ {no.Sum(x => x.SoTienConNo()):N0}đ";

        // Khối "chặn" giống Patron blocks của FOLIO: hiện trước khi thủ thư bấm lập phiếu.
        var chan = new List<string>();
        if (!docGia.DuocSuDung()) chan.Add("Độc giả không còn quyền sử dụng dịch vụ");
        if (the is null || !the.ConHieuLuc(homNay)) chan.Add("Thẻ không còn hiệu lực");
        if (no.Length > 0) chan.Add($"Còn nợ {no.Sum(x => x.SoTienConNo()):N0}đ, cần thu trước khi mượn");
        if (choDoiSoat > 0) chan.Add($"{choDoiSoat} khoản đang chờ đối soát");
        if (soNghiaVu >= docGia.GioiHanCuon()) chan.Add("Đã đủ hạn mức mượn");
        if (quaHan > 0) chan.Add($"{quaHan} cuốn quá hạn");
        canhBao.Text = chan.Count == 0 ? "✓ Có thể mượn sách." : "⚠ " + string.Join("   ·   ", chan);
        canhBao.ForeColor = chan.Count == 0 ? AppTheme.SuccessInk : AppTheme.DangerInk;

        bangDangMuon.DataSource = dangMuon.Select(x => new
        {
            x.MaDong, x.MaCuon, TenSach = TenSachCuaCuon(x.MaCuon), NgayMuon = x.NgayMuon.ToString("yyyy-MM-dd"),
            HanTra = x.HanTra.ToString("yyyy-MM-dd"), DaGiaHan = x.DaGiaHan ? "Có" : "Không", TrangThai = x.TrangThai.ToString()
        }).ToList();
        if (bangDangMuon.Columns.Contains("MaDong")) bangDangMuon.Columns["MaDong"]!.Visible = false;
        foreach (DataGridViewColumn c in bangDangMuon.Columns) c.HeaderText = BangKetQua.Ten(c.Name);
        VeBangNo(no);
    }

    private void GiaHan()
    {
        if (bangDangMuon.CurrentRow?.Cells["MaDong"].Value is not string maDong) { Bao("Chọn một dòng đang mượn.", true); return; }
        try
        {
            var han = app.GiaHan.GiaHan(session, Guid.NewGuid().ToString(), maDong, int.Parse(soNgayGiaHan.SelectedItem!.ToString()!));
            TaiLai();
            Bao($"✓ Đã gia hạn đến {han:dd/MM/yyyy}.");
        }
        catch (NghiepVuException ex) { Bao(GoiYLoi.MotDong(ex), true); }
    }

    // Gọi khi Quầy được nhúng làm một trang trong cửa sổ chính; có thể mở sẵn hồ sơ theo mã thẻ.
    internal void BatDau(string? maThe)
    {
        KetThucLuot();
        if (!string.IsNullOrWhiteSpace(maThe)) MoDocGia(maThe);
        else BeginInvoke(() => oThe.Focus());
    }

    private DocGia? ChonDocGia(DocGia[] ds)
    {
        using var hop = new Form { Text = "Chọn độc giả", Font = AppTheme.Body, StartPosition = FormStartPosition.CenterParent,
            Size = new Size(U(520), U(380)), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        var list = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
        list.Items.AddRange(ds.Select(x => (object)$"{x.HoTen}   ·   {x.MaDocGia}   ·   {x.MaTruong}").ToArray());
        list.SelectedIndex = 0;
        var chon = AppTheme.Button("Chọn", KieuNut.Chinh);
        chon.Dock = DockStyle.Bottom;
        chon.Click += (_, _) => hop.DialogResult = DialogResult.OK;
        list.DoubleClick += (_, _) => hop.DialogResult = DialogResult.OK;
        hop.Controls.Add(list);
        hop.Controls.Add(chon);
        hop.Controls.Add(new Label { Dock = DockStyle.Top, Height = U(34), Padding = new Padding(U(8), U(8), U(8), 0), Text = $"Có {ds.Length} độc giả trùng tên. Chọn đúng người:" });
        hop.AcceptButton = chon;
        return hop.ShowDialog(this) == DialogResult.OK && list.SelectedIndex >= 0 ? ds[list.SelectedIndex] : null;
    }

    internal void KetThucLuot()
    {
        docGia = null;
        the = null;
        choMuon.Clear();
        VeChoMuon();
        oThe.Clear();
        thongTin.Text = "Chưa mở hồ sơ. Quét thẻ độc giả để bắt đầu, hoặc chuyển sang tab Trả sách để nhận trả.";
        canhBao.Text = "";
        bangDangMuon.DataSource = null;
        VeBangNo([]);
        Bao("Sẵn sàng cho lượt mới.");
        oThe.Focus();
    }

    private string TenSach(string maDauSach)
    {
        if (tenSach.Count == 0)
            tenSach = app.Sach.DanhSachDauSach(session).ToDictionary(x => x.MaDauSach, x => x.TenSach);
        return tenSach.GetValueOrDefault(maDauSach, maDauSach);
    }

    private string TenSachCuaCuon(string maCuon) =>
        app.KhoSach.TimCuon(session, maCuon) is { } c ? TenSach(c.MaDauSach) : maCuon;

    private void Bao(string text, bool loi = false)
    {
        bool ok = text.StartsWith('✓');
        trangThai.Text = (loi ? "\u26A0  " : ok ? "" : "\u2139  ") + text;
        trangThai.BackColor = loi ? AppTheme.DangerSoft : ok ? AppTheme.SuccessSoft : AppTheme.Surface;
        trangThai.ForeColor = loi ? AppTheme.DangerInk : ok ? AppTheme.SuccessInk : AppTheme.Muted;
    }

    private void LuuBienNhan(string tenFile, string noiDung)
    {
        using var hop = new SaveFileDialog { FileName = tenFile, Filter = "Văn bản (*.txt)|*.txt" };
        if (hop.ShowDialog(this) != DialogResult.OK) return;
        File.WriteAllText(hop.FileName, noiDung, new System.Text.UTF8Encoding(true));
        Bao($"✓ Đã lưu biên nhận: {hop.FileName}");
    }
}
