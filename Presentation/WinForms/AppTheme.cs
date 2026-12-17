using System.Drawing.Drawing2D;

namespace LibraryManagementSystem.WinForms;

internal static class AppTheme
{
    public static readonly Color Canvas = Color.FromArgb(248,250,252), Side = Color.FromArgb(232,234,246),
        Selected = Color.FromArgb(213,218,245), Ink = Color.FromArgb(51,65,85), Muted = Color.FromArgb(100,116,139),
        Primary = Color.FromArgb(191,219,254), Mint = Color.FromArgb(209,250,229), Sand = Color.FromArgb(254,243,199),
        Rose = Color.FromArgb(254,202,202), Line = Color.FromArgb(226,232,240);
    public static readonly Font Body = new("Segoe UI", 10), Heading = new("Segoe UI", 19, FontStyle.Bold),
        Section = new("Segoe UI Semibold", 12), Symbol = new("Segoe MDL2 Assets", 14);

    public static Label Label(string text, Font? font = null) => new() { Text = text, AutoSize = true, Font = font ?? Body,
        ForeColor = Ink, BackColor = Color.Transparent, Margin = new Padding(4,4,4,6) };

    public static void Round(Control c, int radius)
    {
        void Shape()
        {
            int d = Math.Min(radius * 2 * c.DeviceDpi / 96, Math.Min(c.Width,c.Height));
            if (d <= 0) return;
            using var path = new GraphicsPath();
            path.AddArc(0,0,d,d,180,90);
            path.AddArc(c.Width-d,0,d,d,270,90);
            path.AddArc(c.Width-d,c.Height-d,d,d,0,90);
            path.AddArc(0,c.Height-d,d,d,90,90);
            path.CloseFigure();
            var old = c.Region;
            c.Region = new Region(path);
            old?.Dispose();
        }
        c.SizeChanged += (_,_) => Shape();
        Shape();
    }

    public static Button Button(string title, Color? color = null)
    {
        var b = new Button { Text = title, AccessibleName = title, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(40,38), Padding = new Padding(8,2,8,2), FlatStyle = FlatStyle.Flat,
            BackColor = color ?? Line, ForeColor = Ink, Font = Body, Cursor = Cursors.Hand, UseVisualStyleBackColor = false };
        if (title.Length > 1)
        {
            var glyph = title switch {
                "Quay lại" => "\uE72B",
                "Đăng xuất" => "\uE8AC", "Đăng nhập" => "\uE8D7", "Tìm kiếm" => "\uE721", "Làm mới" => "\uE72C",
                _ when title.StartsWith("Thêm") || title.StartsWith("Nhập") || title.StartsWith("Cấp") => "\uE710",
                _ when title.StartsWith("Sửa") || title.StartsWith("Lưu") => "\uE70F",
                _ when title.StartsWith("Xem") => "\uE890", _ => "\uE8AB"
            };
            var img = new Bitmap(20,20);
            using (var g = Graphics.FromImage(img))
            using (var symbol = new Font("Segoe MDL2 Assets",15,GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(Ink))
                g.DrawString(glyph,symbol,brush,0,1);
            b.Image = img;
            b.TextImageRelation = TextImageRelation.ImageBeforeText;
            b.Disposed += (_,_) => img.Dispose();
        }
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(b.BackColor, .04f);
        b.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(b.BackColor, .1f);
        Round(b,9);
        return b;
    }

    public static void Grid(DataGridView grid)
    {
        grid.BackgroundColor = Color.White;
        grid.ForeColor = Ink;
        grid.Font = Body;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Line;
        grid.RowHeadersVisible = false;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Side, ForeColor = Ink,
            SelectionBackColor = Side, SelectionForeColor = Ink, Font = Body, Padding = new Padding(8,0,8,0), WrapMode = DataGridViewTriState.False };
        grid.ColumnHeadersHeight = 44;
        grid.RowTemplate.Height = 40;
        grid.DefaultCellStyle.Padding = new Padding(8,0,8,0);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224,231,255);
        grid.DefaultCellStyle.SelectionForeColor = Ink;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Canvas;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = grid.AllowUserToDeleteRows = false;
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
                e.CellStyle.BackColor = name switch {
                    "HienHanh" or "SanSang" or "HoatDong" or "HoanTat" => Mint,
                    "DangMuon" or "DangXuLy" => Primary, "Mat" or "GuiLoi" => Rose,
                    _ when name.StartsWith("Cho") || name == "DangCho" => Sand, _ => Line };
        };
    }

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
