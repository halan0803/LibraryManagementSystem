using System.Drawing.Drawing2D;

namespace LibraryManagementSystem.WinForms;

// Kiểu nút theo mức độ quan trọng: mỗi vùng chỉ nên có một nút Chính.
internal enum KieuNut
{
    Chinh,      // hành động chính: nền màu nhấn, chữ trắng
    Phu,        // hành động thường: nền trắng, có viền
    ThanhCong,  // xác nhận việc thu/nhận: nền xanh lá
    CanhBao,    // cần chú ý: nền vàng nhạt
    Nguy,       // khó hoàn tác (hủy, khóa, thanh lý...): nền đỏ nhạt
    Nen         // nút chìm (biểu tượng, đổi mật khẩu...): không nền, không viền
}

internal static class AppTheme
{
    // ---- Nền, chữ, viền ----
    public static readonly Color Canvas = Color.FromArgb(241,245,249), Surface = Color.White,
        Line = Color.FromArgb(226,232,240), LineStrong = Color.FromArgb(203,213,225),
        Ink = Color.FromArgb(30,41,59), Muted = Color.FromArgb(100,116,139), Faint = Color.FromArgb(148,163,184);

    // ---- Thanh menu bên trái (nền tối) ----
    public static readonly Color Nav = Color.FromArgb(15,23,42), NavHover = Color.FromArgb(30,41,59),
        NavText = Color.FromArgb(203,213,225), NavMuted = Color.FromArgb(100,116,139);

    // ---- Màu nhấn và màu trạng thái (đậm để vẽ chữ/biểu tượng, nhạt để tô nền) ----
    public static readonly Color Accent = Color.FromArgb(79,70,229), AccentDark = Color.FromArgb(67,56,202),
        AccentSoft = Color.FromArgb(238,242,255),
        Info = Color.FromArgb(37,99,235), InfoSoft = Color.FromArgb(219,234,254), InfoInk = Color.FromArgb(30,64,175),
        Success = Color.FromArgb(4,120,87), SuccessSoft = Color.FromArgb(209,250,229), SuccessInk = Color.FromArgb(6,95,70),
        Warning = Color.FromArgb(217,119,6), WarningSoft = Color.FromArgb(254,243,199), WarningInk = Color.FromArgb(146,64,14),
        Danger = Color.FromArgb(220,38,38), DangerSoft = Color.FromArgb(254,226,226), DangerInk = Color.FromArgb(153,27,27);

    // ---- Chữ ----
    public static readonly Font Body = new("Segoe UI", 10), Small = new("Segoe UI", 9),
        Strong = new("Segoe UI Semibold", 10), Heading = new("Segoe UI Semibold", 17),
        Number = new("Segoe UI Semibold", 20), Section = new("Segoe UI Semibold", 12),
        NavGroup = new("Segoe UI Semibold", 8.5f), Symbol = new("Segoe MDL2 Assets", 14),
        SymbolSmall = new("Segoe MDL2 Assets", 11);

    public static Label Label(string text, Font? font = null) => new() { Text = text, AutoSize = true, Font = font ?? Body,
        ForeColor = Ink, BackColor = Color.Transparent, Margin = new Padding(4,4,4,6) };

    // Căn nhãn/ô nhập cho thẳng hàng với nút cao 38px khi đặt chung một thanh ngang.
    public static Label NhanDong(string text) { var l = Label(text); l.Margin = new Padding(4,11,4,4); return l; }
    public static T CanDong<T>(T c) where T : Control
    {
        c.Margin = new Padding(4,8,8,4);
        if (c is TextBox t) t.BorderStyle = BorderStyle.FixedSingle;
        return c;
    }

    // Một hàng ngang các control, tất cả căn giữa theo chiều dọc (FlowLayoutPanel chỉ căn theo mép trên nên dễ lệch).
    // khoangCach là khoảng trống giữa các control, tính sẵn theo DPI (device pixel).
    public static TableLayoutPanel Hang(int khoangCach, params Control[] items)
    {
        var row = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, RowCount = 1,
            ColumnCount = items.Length, Margin = Padding.Empty, Padding = Padding.Empty };
        row.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        for (int i = 0; i < items.Length; i++)
        {
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            items[i].Anchor = AnchorStyles.Left;
            items[i].Margin = new Padding(0, khoangCach / 3, i == items.Length - 1 ? 0 : khoangCach, khoangCach / 3);
            row.Controls.Add(items[i], i, 0);
        }
        return row;
    }

    // Chữ gợi ý hiện giữa bảng khi bảng chưa có dòng nào.
    public static void ChuKhiTrong(DataGridView grid, Func<string> text)
    {
        grid.Paint += (_, e) =>
        {
            if (grid.Rows.Count > 0) return;
            int top = grid.ColumnHeadersVisible && grid.Columns.Count > 0 ? grid.ColumnHeadersHeight : 0;
            var r = new Rectangle(0, top, grid.ClientSize.Width, Math.Max(0, grid.ClientSize.Height - top));
            TextRenderer.DrawText(e.Graphics, text(), Body, r, Faint,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        };
        grid.Resize += (_, _) => grid.Invalidate();
    }

    // Nhãn phụ (giải thích, gợi ý): chữ xám, nhỏ hơn.
    public static Label Hint(string text) { var l = Label(text, Small); l.ForeColor = Muted; return l; }

    // Màu nền thật phía sau một control (bỏ qua các lớp nền trong suốt).
    public static Color NenCha(Control c)
    {
        for (var p = c.Parent; p != null; p = p.Parent)
            if (p.BackColor.A == 255) return p.BackColor;
        return Canvas;
    }

    public static GraphicsPath Bo(Rectangle r, int radius)
    {
        int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    // Cắt góc bo cho control không tự vẽ được (giữ cho tương thích; khung mới dùng KhungThe).
    public static void Round(Control c, int radius)
    {
        void Shape()
        {
            if (c.Width <= 0 || c.Height <= 0) return;
            using var path = Bo(new Rectangle(0,0,c.Width,c.Height), radius * c.DeviceDpi / 96);
            var old = c.Region;
            c.Region = new Region(path);
            old?.Dispose();
        }
        c.SizeChanged += (_,_) => Shape();
        Shape();
    }

    // Kẻ một đường mảnh ở cạnh trên/dưới của vùng (header, footer, thanh trạng thái).
    public static void Vien(Control c, bool tren = false, bool duoi = false)
    {
        c.Paint += (_,e) => {
            using var pen = new Pen(Line);
            if (tren) e.Graphics.DrawLine(pen,0,0,c.Width,0);
            if (duoi) e.Graphics.DrawLine(pen,0,c.Height-1,c.Width,c.Height-1);
        };
        c.Resize += (_,_) => c.Invalidate();
    }

    public static (Color Nen, Color Chu, Color Vien) MauNut(KieuNut kieu, bool enabled, bool hover, bool down)
    {
        if (!enabled) return (Canvas, Faint, kieu is KieuNut.Nen ? Color.Empty : Line);
        Color Dam(Color c) => down ? ControlPaint.Dark(c, .12f) : hover ? ControlPaint.Dark(c, .05f) : c;
        return kieu switch
        {
            KieuNut.Chinh => (down ? ControlPaint.Dark(AccentDark,.1f) : hover ? AccentDark : Accent, Color.White, Color.Empty),
            KieuNut.ThanhCong => (Dam(Success), Color.White, Color.Empty),
            KieuNut.CanhBao => (Dam(WarningSoft), WarningInk, Color.FromArgb(253,230,138)),
            KieuNut.Nguy => (Dam(DangerSoft), DangerInk, Color.FromArgb(254,202,202)),
            KieuNut.Nen => (down ? Line : hover ? Canvas : Color.Empty, Ink, Color.Empty),
            _ => (down ? Line : hover ? Color.FromArgb(248,250,252) : Surface, Ink, LineStrong)
        };
    }

    // Biểu tượng đi kèm nút, chọn theo động từ đầu câu.
    private static string? GlyphCho(string title) => title switch
    {
        "Quay lại" => "\uE72B",
        "Đăng xuất" => "\uE8AC", "Đăng nhập" => "\uE8D7", "Tìm kiếm" => "\uE721", "Làm mới" => "\uE72C",
        "Đổi mật khẩu" => "\uE192",
        _ when title.StartsWith("Mượn/Trả") => "\uE8AB",
        _ when title.StartsWith("Sách ") => "\uE8F1",
        _ when title.StartsWith("Độc giả ") => "\uE716",
        _ when title.StartsWith("Thêm") || title.StartsWith("Nhập") || title.StartsWith("Cấp") || title.StartsWith("Lập") => "\uE710",
        _ when title.StartsWith("Sửa") || title.StartsWith("Lưu") => "\uE70F",
        _ when title.StartsWith("Xem") || title.StartsWith("Mở") => "\uE890",
        _ when title.StartsWith("Hủy") || title.StartsWith("Bỏ") => "\uE711",
        _ when title.StartsWith("Gia hạn") => "\uE787",
        _ when title.StartsWith("Xác nhận") || title.StartsWith("Nhận") || title.StartsWith("Chọn") => "\uE73E",
        _ when title.StartsWith("Lọc") => "\uE71C",
        _ => null
    };

    public static NutBo Button(string title, KieuNut kieu = KieuNut.Phu) =>
        new() { Text = title, AccessibleName = title, Kieu = kieu, Glyph = GlyphCho(title) };

    // Nút chỉ có biểu tượng (ẩn/hiện menu...).
    public static NutBo IconButton(string glyph, string name, KieuNut kieu = KieuNut.Nen) =>
        new() { Text = "", Glyph = glyph, AccessibleName = name, Kieu = kieu, MinimumSize = new Size(38,38) };

    public static void Grid(DataGridView grid)
    {
        grid.BackgroundColor = Surface;
        grid.ForeColor = Ink;
        grid.Font = Body;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Line;
        grid.RowHeadersVisible = false;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(248,250,252), ForeColor = Muted,
            SelectionBackColor = Color.FromArgb(248,250,252), SelectionForeColor = Muted, Font = Strong,
            Padding = new Padding(10,0,10,0), WrapMode = DataGridViewTriState.False };
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        void CaoTheoDpi()
        {
            grid.ColumnHeadersHeight = Math.Max(grid.LogicalToDeviceUnits(42), grid.Font.Height + grid.LogicalToDeviceUnits(16));
            grid.RowTemplate.Height = Math.Max(grid.LogicalToDeviceUnits(40), grid.Font.Height + grid.LogicalToDeviceUnits(14));
        }
        CaoTheoDpi();
        grid.HandleCreated += (_,_) => CaoTheoDpi();
        grid.DefaultCellStyle.Padding = new Padding(10,0,10,0);
        grid.DefaultCellStyle.BackColor = Surface;
        grid.DefaultCellStyle.SelectionBackColor = AccentSoft;
        grid.DefaultCellStyle.SelectionForeColor = Ink;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250,251,253);
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        grid.DataBindingComplete += (_,_) => {
            foreach (DataGridViewColumn c in grid.Columns)
                c.HeaderText = Caption(c.DataPropertyName);
        };
        grid.CellFormatting += (_,e) => {
            if (e.ColumnIndex < 0 || e.Value == null) return;
            string key = grid.Columns[e.ColumnIndex].DataPropertyName;
            bool status = key.StartsWith("TrangThai") || key == "TinhTrangQuyen";
            if (!status && e.Value is not Enum && key is not ("TinhTrang" or "TinhTrangVatLy" or "LoaiDocGia" or "Loai" or "QuyenSoHuu" or "TinhTrangKhiTra" or "TinhTrangKhiGiao" or "LoaiPheDuyet" or "QuyetDinh")) return;
            string name = e.Value.ToString() ?? "";
            e.Value = Caption(name);
            e.FormattingApplied = true;
            if (status && e.CellStyle != null)
            {
                // Ô trạng thái: nền nhạt + chữ đậm cùng tông, giữ nguyên màu khi dòng được chọn để vẫn đọc được.
                var (nen, chu) = MauTrangThai(name);
                e.CellStyle.BackColor = e.CellStyle.SelectionBackColor = nen;
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = chu;
                e.CellStyle.Font = Strong;
            }
        };
    }

    public static (Color Nen, Color Chu) MauTrangThai(string name) => name switch
    {
        "HienHanh" or "SanSang" or "HoatDong" or "HoanTat" or "DaThuDu" or "DaNhan" or "DaGui" or "DaXacNhan" or "ChapThuan" => (SuccessSoft, SuccessInk),
        "DangMuon" or "DangXuLy" or "DangGiuCho" or "DangCoQuyenNhan" or "DangCoQuyen" => (InfoSoft, InfoInk),
        "Mat" or "GuiLoi" or "BiKhoa" or "TuChoi" or "DungQuyen" or "MatChoXuLy" => (DangerSoft, DangerInk),
        _ when name.StartsWith("Cho") || name is "DangCho" or "TamDung" or "DangSua" => (WarningSoft, WarningInk),
        _ => (Canvas, Muted)
    };

    private static readonly Dictionary<string,string> Labels = new(StringComparer.Ordinal)
    {
        ["MaTaiKhoan"] = "Mã tài khoản", ["TenDangNhap"] = "Tên đăng nhập", ["MaNhanVien"] = "Mã nhân viên",
        ["SoTienConNo"] = "Số tiền còn nợ",
        ["MaNguoiThu"] = "Mã người thu", ["ChiTiet"] = "Chi tiết", ["CanCuThu"] = "Căn cứ thu",
        ["LoaiDoiTuong"] = "Loại đối tượng", ["LyDo"] = "Lý do", ["MaDauSachThayThe"] = "Mã đầu sách thay thế",
        ["MaTacGia"]="Mã tác giả", ["MaTheLoai"]="Mã thể loại", ["MaNXB"]="Mã NXB",
        ["TenNXB"]="Tên nhà xuất bản", ["TenTheLoai"]="Tên thể loại", ["SoDauSach"]="Số đầu sách",
        ["Khu"]="Khu", ["Tang"]="Tầng", ["Day"]="Dãy", ["DangSuDung"]="Đang sử dụng",
        ["ViTriKe"]="Vị trí kệ", ["ViTriChiTiet"]="Vị trí chi tiết", ["QuyenSoHuu"]="Quyền sở hữu",
        ["PhienBanDuLieu"]="Phiên bản dữ liệu", ["MaPheDuyetGia"]="Mã phê duyệt giá",
        ["DanhSachLuot"]="Danh sách lượt", ["MaLuot"]="Mã lượt", ["MaDongNguon"]="Mã dòng nguồn",
        ["ThoiDiem"]="Thời điểm", ["MaKhoanPhat"]="Mã khoản phạt", ["MaPhieuMuon"]="Mã phiếu mượn",
        ["Ma"] = "Mã",
        ["Ten"] = "Tên",
        ["SoLuong"] = "Số lượng liên quan",
        ["MaDauSach"] = "Mã đầu sách",
        ["TenSach"] = "Tên sách",
        ["TacGia"] = "Tác giả",
        ["TheLoai"] = "Thể loại",
        ["NhaXuatBan"] = "Nhà xuất bản",
        ["PhienBan"] = "Phiên bản",
        ["NgonNgu"] = "Ngôn ngữ",
        ["SoCuon"] = "Số cuốn",
        ["MaCuon"] = "Mã cuốn",
        ["MaKe"] = "Mã kệ",
        ["ViTri"] = "Vị trí",
        ["TinhTrang"] = "Tình trạng",
        ["TrangThai"] = "Trạng thái",
        ["GiaBia"] = "Giá bìa",
        ["GiaDinhGia"] = "Giá định giá",
        ["Loai"] = "Loại",
        ["MaThongBao"] = "Mã thông báo",
        ["NguoiNhan"] = "Người nhận",
        ["NoiDung"] = "Nội dung",
        ["MaSuKien"] = "Mã sự kiện",
        ["ThoiDiemTao"] = "Thời điểm tạo",
        ["SoLanGui"] = "Số lần gửi",
        ["MaThe"] = "Mã thẻ",
        ["MaDocGia"] = "Mã độc giả",
        ["NgayCap"] = "Ngày cấp",
        ["NgayHieuLuc"] = "Ngày hiệu lực",
        ["HanThe"] = "Hạn thẻ",
        ["TheTruoc"] = "Thẻ trước",
        ["MaTheTruoc"] = "Mã thẻ trước",
        ["NgayHetHan"] = "Ngày hết hạn",
        ["LyDoKhoa"] = "Lý do khóa",
        ["MaTruong"] = "Mã trường",
        ["HoTen"] = "Họ tên",
        ["LoaiDocGia"] = "Loại độc giả",
        ["TinhTrangQuyen"] = "Tình trạng quyền",
        ["NgayRoiTruong"] = "Ngày rời trường",
        ["LyDoDungQuyen"] = "Lý do dừng quyền",
        ["MaDangKy"] = "Mã đăng ký",
        ["ThuTu"] = "Thứ tự",
        ["NgayDangKy"] = "Ngày đăng ký",
        ["LyDoKetThuc"] = "Lý do kết thúc",
        ["TiepTucChoBanThayThe"] = "Tiếp tục chờ bản thay thế",
        ["MaDot"] = "Mã đợt",
        ["TrangThaiDot"] = "Trạng thái đợt",
        ["TrangThaiLuot"] = "Trạng thái lượt",
        ["ThoiDiemKichHoat"] = "Thời điểm kích hoạt",
        ["HanNhan"] = "Hạn nhận",
        ["MaPheDuyet"] = "Mã phê duyệt",
        ["LoaiPheDuyet"] = "Loại phê duyệt",
        ["MaDoiTuong"] = "Mã đối tượng",
        ["QuyetDinh"] = "Quyết định",
        ["MaNguoiDuyet"] = "Mã người duyệt",
        ["NgayDuyet"] = "Ngày duyệt",
        ["CanCu"] = "Căn cứ",
        ["DauSach"] = "Đầu sách",
        ["Ke"] = "Kệ",
        ["SanSang"] = "Sẵn sàng",
        ["MaDong"] = "Mã dòng",
        ["MaPhieu"] = "Mã phiếu",
        ["NgayMuon"] = "Ngày mượn",
        ["HanTra"] = "Hạn trả",
        ["NgayNhan"] = "Ngày nhận",
        ["DaGiaHan"] = "Đã gia hạn",
        ["LoaiDocGiaLucMuon"] = "Loại độc giả lúc mượn",
        ["HanTraTruocGiaHan"] = "Hạn trả trước gia hạn",
        ["TinhTrangKhiGiao"] = "Tình trạng khi giao",
        ["TinhTrangKhiTra"] = "Tình trạng khi trả",
        ["NgayKetThucNghiaVu"] = "Ngày kết thúc nghĩa vụ",
        ["PhatDuKien"] = "Phạt dự kiến",
        ["MaKhoan"] = "Mã khoản",
        ["MaDongMuon"] = "Mã dòng mượn",
        ["MaSuCo"] = "Mã sự cố",
        ["SoTienChot"] = "Số tiền chốt",
        ["SoTienDaThu"] = "Số tiền đã thu",
        ["ChoXacMinhTienNhan"] = "Chờ xác minh tiền nhận",
        ["MaPhieuThu"] = "Mã phiếu thu",
        ["TongTien"] = "Tổng tiền",
        ["NgayThu"] = "Ngày thu",
        ["HinhThuc"] = "Hình thức",
        ["MaNguoiLap"] = "Mã người lập",
        ["NgayLap"] = "Ngày lập",
        ["MinhChung"] = "Minh chứng",
        ["GiaTriChot"] = "Giá trị chốt",
        ["TyLeBoiThuong"] = "Tỷ lệ bồi thường",
        ["CanCuBoiThuong"] = "Căn cứ bồi thường",
        ["MaKhoanBoiThuong"] = "Mã khoản bồi thường",
        ["NgayChotPhat"] = "Ngày chốt phạt",
        ["DaTimLai"] = "Đã tìm lại",
        ["SoCuonChuaHoanTat"] = "Số cuốn chưa hoàn tất",
        ["TienConNo"] = "Tiền còn nợ",
        ["SuCoChuaXong"] = "Sự cố chưa xong",
        ["DaHoanTat"] = "Đã hoàn tất",
        ["MaCuonBanDau"] = "Mã cuốn ban đầu",
        ["ThoiDiemKetThuc"] = "Thời điểm kết thúc",
        ["HinhThucThanhToan"] = "Hình thức thanh toán",
        ["PhanBo"] = "Phân bổ",
        ["CachTatToan"] = "Cách tất toán",
        ["GiaTri"] = "Giá trị",
        ["MaYeuCau"] = "Mã yêu cầu",
        ["DocGia"] = "Độc giả",
        ["ThuThu"] = "Thủ thư",
        ["QuanLy"] = "Quản lý",
        ["NguoiDung"] = "Người dùng",
        ["HeThong"] = "Hệ thống",
        ["NhacQuaHan"] = "Nhắc quá hạn",
        ["QuyenNhan"] = "Quyền nhận",
        ["HetLuot"] = "Hết lượt",
        ["SuCoHangCho"] = "Sự cố hàng chờ",
        ["Tot"] = "Tốt",
        ["HaoMon"] = "Hao mòn",
        ["HuNhe"] = "Hư nhẹ",
        ["HuNang"] = "Hư nặng",
        ["DangMuon"] = "Đang mượn",
        ["ChoXetUuTien"] = "Chờ xét ưu tiên",
        ["DangGiuCho"] = "Đang giữ chỗ",
        ["DangSua"] = "Đang sửa",
        ["Mat"] = "Mất",
        ["DaThanhLy"] = "Đã thanh lý",
        ["KhongLuuThong"] = "Không lưu thông",
        ["DangCho"] = "Đang chờ",
        ["DaDuocChon"] = "Đã được chọn",
        ["DangCoQuyenNhan"] = "Đang có quyền nhận",
        ["TamDung"] = "Tạm dừng",
        ["DaNhan"] = "Đã nhận",
        ["DaHuy"] = "Đã hủy",
        ["DaKetThuc"] = "Đã kết thúc",
        ["HoatDong"] = "Hoạt động",
        ["DungQuyen"] = "Dừng quyền",
        ["DaDong"] = "Đã đóng",
        ["DangXuLy"] = "Đang xử lý",
        ["KetThuc"] = "Kết thúc",
        ["ChuaKichHoat"] = "Chưa kích hoạt",
        ["DangCoQuyen"] = "Đang có quyền",
        ["BiKhoa"] = "Bị khóa",
        ["VoHieuHoa"] = "Vô hiệu hóa",
        ["HienHanh"] = "Hiện hành",
        ["DaThayThe"] = "Đã thay thế",
        ["ChoGui"] = "Chờ gửi",
        ["DaGui"] = "Đã gửi",
        ["GuiLoi"] = "Gửi lỗi",
        ["Tien"] = "Tiền",
        ["BanThayThe"] = "Bản thay thế",
        ["TienMat"] = "Tiền mặt",
        ["SinhVien"] = "Sinh viên",
        ["GiangVien"] = "Giảng viên",
        ["PhatQuaHan"] = "Phạt quá hạn",
        ["BoiThuong"] = "Bồi thường",
        ["DinhGia"] = "Định giá",
        ["ThanhLy"] = "Thanh lý",
        ["Hong"] = "Hỏng",
        ["ThuVien"] = "Thư viện",
        ["NguoiDoc"] = "Người đọc",
        ["ChoDuyet"] = "Chờ duyệt",
        ["ChapThuan"] = "Chấp thuận",
        ["TuChoi"] = "Từ chối",
        ["ChuaThu"] = "Chưa thu",
        ["DaThuDu"] = "Đã thu đủ",
        ["ChoDoiSoat"] = "Chờ đối soát",
        ["DaTatToanBangSach"] = "Đã tất toán bằng sách",
        ["DaNhanChoXuLy"] = "Đã nhận chờ xử lý",
        ["MatChoXuLy"] = "Mất chờ xử lý",
        ["HoanTat"] = "Hoàn tất",
        ["Nhap"] = "Nháp",
        ["ChoXacNhan"] = "Chờ xác nhận",
        ["DaXacNhan"] = "Đã xác nhận",
        ["ChoXuLy"] = "Chờ xử lý",
        ["ChoPheDuyet"] = "Chờ phê duyệt",
        ["DangGiaiQuyet"] = "Đang giải quyết",
    };
    public static string Caption(string key) => Labels.GetValueOrDefault(key,key);
}
