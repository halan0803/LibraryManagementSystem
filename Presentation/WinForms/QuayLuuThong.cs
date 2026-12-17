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

    private readonly TextBox oThe = new() { Width = 300, PlaceholderText = "Mã thẻ, mã độc giả, mã trường hoặc tên" };
    private readonly Label thongTin = new() { AutoSize = true, Font = AppTheme.Body, Padding = new Padding(4) };
    private readonly Label canhBao = new() { AutoSize = true, Font = AppTheme.Body, ForeColor = Color.FromArgb(153, 27, 27), Padding = new Padding(4) };
    private readonly Label trangThai = new() { Dock = DockStyle.Bottom, Height = 30, Padding = new Padding(10, 6, 6, 4), BackColor = AppTheme.Side };

    private readonly TextBox oCuonMuon = new() { Width = 220, PlaceholderText = "Mã cuốn rồi Enter" };
    private readonly DataGridView bangChoMuon = TaoBang();
    private readonly List<CuonSach> choMuon = new();

    private readonly TextBox oCuonTra = new() { Width = 220, PlaceholderText = "Mã cuốn rồi Enter" };
    private readonly ComboBox tinhTrangTra = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly TextBox minhChung = new() { Width = 260, PlaceholderText = "Minh chứng (bắt buộc nếu hư)" };

    private readonly DataGridView bangNo = TaoBang(false);
    private readonly TextBox canCuThu = new() { Width = 260, Text = "Thu tiền mặt tại quầy" };

    private readonly DataGridView bangDangMuon = TaoBang();
    private readonly ComboBox soNgayGiaHan = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 70 };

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
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        StartPosition = FormStartPosition.CenterParent;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(900, 600);
        KeyPreview = true;

        // Thanh trên: ô thẻ + nút kết thúc lượt.
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10), BackColor = Color.White };
        var tim = AppTheme.Button("Mở hồ sơ", AppTheme.Primary);
        var ketThuc = AppTheme.Button("Kết thúc lượt (Esc)");
        tim.Click += (_, _) => MoDocGia(oThe.Text);
        ketThuc.Click += (_, _) => KetThucLuot();
        oThe.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; MoDocGia(oThe.Text); } };
        top.Controls.AddRange([AppTheme.Label("Thẻ độc giả:"), oThe, tim, ketThuc]);

        // Khung thông tin độc giả và cảnh báo.
        var info = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(10, 4, 10, 4), BackColor = AppTheme.Side };
        info.Controls.AddRange([thongTin, canhBao]);

        var tabs = new TabControl { Dock = DockStyle.Top, Height = 290 };
        tabs.TabPages.Add(TaoTabMuon());
        tabs.TabPages.Add(TaoTabTra());
        tabs.TabPages.Add(TaoTabThu());

        // Phần dưới: các cuốn độc giả đang mượn (quá hạn tô đỏ) + gia hạn.
        var duoi = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
        var thanhGiaHan = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        soNgayGiaHan.Items.AddRange(["3", "5", "7"]);
        soNgayGiaHan.SelectedIndex = 2;
        var giaHan = AppTheme.Button("Gia hạn dòng đã chọn", AppTheme.Sand);
        giaHan.Click += (_, _) => GiaHan();
        thanhGiaHan.Controls.AddRange([AppTheme.Label("Đang mượn (dòng đỏ là quá hạn)", AppTheme.Body),
            AppTheme.Label("   Số ngày mở cửa:"), soNgayGiaHan, giaHan]);
        BangKetQua.ToQuaHan(bangDangMuon);
        duoi.Controls.Add(bangDangMuon);
        duoi.Controls.Add(thanhGiaHan);

        Controls.Add(duoi);
        Controls.Add(tabs);
        Controls.Add(info);
        Controls.Add(top);
        Controls.Add(trangThai);

        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) { e.Handled = true; KetThucLuot(); } };
        Shown += (_, _) => { KetThucLuot(); oThe.Focus(); };
    }

    private static DataGridView TaoBang(bool chiDoc = true)
    {
        var g = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White };
        AppTheme.Grid(g);
        g.ReadOnly = chiDoc;
        return g;
    }

    // ---------------- Tab Mượn ----------------
    private TabPage TaoTabMuon()
    {
        var tab = new TabPage("Mượn sách") { Padding = new Padding(8), BackColor = Color.White };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        var bo = AppTheme.Button("Bỏ cuốn đã chọn", AppTheme.Rose);
        var lap = AppTheme.Button("Lập phiếu mượn", AppTheme.Mint);
        oCuonMuon.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; ThemCuonMuon(); } };
        bo.Click += (_, _) =>
        {
            if (bangChoMuon.CurrentRow is { Index: >= 0 } r && r.Index < choMuon.Count) { choMuon.RemoveAt(r.Index); VeChoMuon(); }
        };
        lap.Click += (_, _) => LapPhieuMuon();
        bar.Controls.AddRange([AppTheme.Label("Mã cuốn:"), oCuonMuon, bo, lap]);
        tab.Controls.Add(bangChoMuon);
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
    private TabPage TaoTabTra()
    {
        var tab = new TabPage("Trả sách") { Padding = new Padding(8), BackColor = Color.White };
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoScroll = true };
        tinhTrangTra.FormattingEnabled = true;
        tinhTrangTra.Format += (_, e) => e.Value = AppTheme.Caption(e.ListItem?.ToString() ?? "");
        tinhTrangTra.Items.AddRange(Enum.GetNames<TinhTrangSach>());
        tinhTrangTra.SelectedIndex = 0;
        var nhan = AppTheme.Button("Nhận trả", AppTheme.Mint);
        nhan.Click += (_, _) => NhanTra();
        oCuonTra.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; NhanTra(); } };
        var dong1 = new FlowLayoutPanel { AutoSize = true };
        dong1.Controls.AddRange([AppTheme.Label("Mã cuốn:"), oCuonTra, AppTheme.Label("Tình trạng:"), tinhTrangTra, nhan]);
        var dong2 = new FlowLayoutPanel { AutoSize = true };
        dong2.Controls.AddRange([AppTheme.Label("Minh chứng:"), minhChung]);
        layout.Controls.AddRange([dong1, dong2,
            AppTheme.Label("Không cần mở hồ sơ trước: hệ thống tự tìm lượt đang mượn của cuốn sách. Ngày nhận là hôm nay.")]);
        tab.Controls.Add(layout);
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
    private TabPage TaoTabThu()
    {
        var tab = new TabPage("Thu tiền") { Padding = new Padding(8), BackColor = Color.White };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        var thu = AppTheme.Button("Xác nhận thu các khoản đã tích", AppTheme.Mint);
        thu.Click += (_, _) => ThuTien();
        bar.Controls.AddRange([AppTheme.Label("Căn cứ:"), canCuThu, thu,
            AppTheme.Label("Tích ô \"Thu\" và sửa số tiền nếu cần (ví dụ 15.000).")]);
        bangNo.ReadOnly = false;
        bangNo.EditMode = DataGridViewEditMode.EditOnEnter;
        tab.Controls.Add(bangNo);
        tab.Controls.Add(bar);
        return tab;
    }

    private void VeBangNo(IEnumerable<KhoanThu> khoan)
    {
        bangNo.Columns.Clear();
        bangNo.DataSource = null;
        bangNo.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Chon", HeaderText = "Thu", Width = 60, FillWeight = 30 });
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
        canhBao.ForeColor = chan.Count == 0 ? Color.FromArgb(22, 101, 52) : Color.FromArgb(153, 27, 27);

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
            Size = new Size(520, 380), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        var list = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
        list.Items.AddRange(ds.Select(x => (object)$"{x.HoTen}   ·   {x.MaDocGia}   ·   {x.MaTruong}").ToArray());
        list.SelectedIndex = 0;
        var chon = AppTheme.Button("Chọn", AppTheme.Primary);
        chon.Dock = DockStyle.Bottom;
        chon.Click += (_, _) => hop.DialogResult = DialogResult.OK;
        list.DoubleClick += (_, _) => hop.DialogResult = DialogResult.OK;
        hop.Controls.Add(list);
        hop.Controls.Add(chon);
        hop.Controls.Add(new Label { Dock = DockStyle.Top, Height = 30, Text = $"Có {ds.Length} độc giả trùng tên. Chọn đúng người:" });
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
        trangThai.Text = text;
        trangThai.BackColor = loi ? Color.FromArgb(254, 226, 226) : AppTheme.Side;
    }

    private void LuuBienNhan(string tenFile, string noiDung)
    {
        using var hop = new SaveFileDialog { FileName = tenFile, Filter = "Văn bản (*.txt)|*.txt" };
        if (hop.ShowDialog(this) != DialogResult.OK) return;
        File.WriteAllText(hop.FileName, noiDung, new System.Text.UTF8Encoding(true));
        Bao($"✓ Đã lưu biên nhận: {hop.FileName}");
    }
}
