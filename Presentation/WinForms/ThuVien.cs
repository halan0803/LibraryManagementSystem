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
        tasks = DanhSachTacVu.Tao(app, user, clock);
        DuLieuNhap.HomNay = () => clock.HomNay;
        BangKetQua.HomNay = () => clock.HomNay;
        byName = tasks.ToDictionary(t => t.Ten);
        catalog = new DanhMucSach(app,user);
        DuLieuNhap.NguonLuaChon = LuaChonCho;
        home.Text = user.VaiTro == VaiTro.DocGia ? "Của tôi" : "Trang chủ";
        TaoBoCuc(tenDangNhap ?? user.MaTaiKhoan ?? "");
        if (user.VaiTro == VaiTro.ThuThu) nav.Nodes.Add(quay);
        // Menu gọn: chỉ các trang xem/tra cứu theo công việc; thao tác ghi là nút trên từng trang.
        foreach (var group in tasks.Where(t => t.Menu != null).GroupBy(t => t.Menu!)
                     .OrderBy(g => Array.IndexOf(DanhSachTacVu.ThuTuNhom, g.Key)))
        {
            var node = nav.Nodes.Add(group.Key);
            node.ToolTipText = group.Key;
            foreach (var task in group)
            {
                var leaf = node.Nodes.Add(TenHienThi(task.Ten));
                leaf.Tag = task;
                leaf.ToolTipText = task.Ten;
                nodes.Add(task.Ten, leaf);
            }
            node.Expand();
        }
        nav.AfterSelect += (_,e) =>
        {
            if (restoring || restoringSelection) return;
            Remember();
            if (e.Node?.Tag is TacVu task) SelectTask(task, pendingKind, pendingRow);
            else if (e.Node == home) TongQuan();
            else if (e.Node == quay) MoQuay();
        };
        nav.BeforeSelect += (_,e) => e.Cancel = e.Node != home && e.Node != quay && e.Node?.Tag == null;
        nav.NodeMouseClick += (_,e) => {
            if (e.Node is { Nodes.Count: > 0 } group && e.X >= group.Bounds.Left) group.Toggle();
        };
        // Thủ thư vào thẳng Quầy lưu thông (việc làm nhiều nhất), người khác vào trang chủ của mình.
        Shown += (_,_) => { ChayViecDinhKy(); nav.SelectedNode = user.VaiTro == VaiTro.ThuThu ? quay : home; };
    }

    private readonly Dictionary<string,TacVu> byName;
    private readonly TreeNode quay = new("Quầy lưu thông");

    // Tên trên menu theo cách người dùng gọi; tên tác vụ bên trong giữ nguyên.
    private string TenHienThi(string ten) => ten switch
    {
        "Đầu sách" when session.VaiTro == VaiTro.DocGia => "Tìm theo đầu sách",
        "Cuốn sách" when session.VaiTro == VaiTro.DocGia => "Tìm từng cuốn",
        "Lịch sử và nghĩa vụ" => "Hồ sơ một độc giả",
        "Xem sự cố" => "Danh sách sự cố",
        _ => ten
    };

    // Nguồn cho các ô chọn: lấy từ Service có sẵn, lỗi quyền thì trả rỗng (ô trở lại thành ô gõ).
    private IReadOnlyList<LuaChon> LuaChonCho(string truong)
    {
        try
        {
            var a = nghiepVu;
            var p = session;
            return truong switch
            {
                "Mã tác giả (cách nhau bằng dấu phẩy)" => a.Sach.DanhMuc<Domain.Entities.TacGia>(p).Select(x => new LuaChon(x.MaTacGia, x.HoTen)).ToArray(),
                "Mã thể loại" => a.Sach.DanhMuc<Domain.Entities.TheLoai>(p).Select(x => new LuaChon(x.MaTheLoai, x.TenTheLoai)).ToArray(),
                "Mã NXB" => a.Sach.DanhMuc<Domain.Entities.NhaXuatBan>(p).Select(x => new LuaChon(x.MaNXB, x.TenNXB)).ToArray(),
                "Mã kệ" => a.Sach.DanhMuc<Domain.Entities.KeSach>(p).Where(x => x.DangSuDung)
                    .Select(x => new LuaChon(x.MaKe, $"Khu {x.ViTri.Khu}, tầng {x.ViTri.Tang}, dãy {x.ViTri.Day}")).ToArray(),
                "Mã đầu sách" or "Mã đầu sách mới" => a.Sach.DanhSachDauSach(p).Select(x => new LuaChon(x.MaDauSach, x.TenSach)).ToArray(),
                "Mã cuốn" => CuonCoTen(),
                "Mã độc giả" => a.HoSo.DanhSach(p).Select(x => new LuaChon(x.MaDocGia, $"{x.HoTen} ({x.MaTruong})")).ToArray(),
                "Mã thẻ" => TheCoTen(),
                _ => []
            };
        }
        catch (Exception ex) when (ex is NghiepVuException or IOException or InvalidOperationException) { return []; }
    }

    private LuaChon[] CuonCoTen()
    {
        var ten = nghiepVu.Sach.DanhSachDauSach(session).ToDictionary(x => x.MaDauSach, x => x.TenSach);
        return nghiepVu.Sach.DanhSachCuon(session)
            .Select(x => new LuaChon(x.MaCuon, $"{ten.GetValueOrDefault(x.MaDauSach, x.MaDauSach)} · {AppTheme.Caption(x.TrangThaiLuuThong.ToString())}"))
            .ToArray();
    }

    private LuaChon[] TheCoTen()
    {
        var ten = nghiepVu.HoSo.DanhSach(session).ToDictionary(x => x.MaDocGia, x => x.HoTen);
        return nghiepVu.The.DanhSach(session).Where(x => x.TrangThai == TrangThaiThe.HienHanh)
            .Select(x => new LuaChon(x.MaThe, ten.GetValueOrDefault(x.MaDocGia, x.MaDocGia))).ToArray();
    }

    private void SelectTask(TacVu task, string? relation = null, Dictionary<string,string>? row = null, TrangDaXem? state = null)
    {
        active = task;
        ShowPage(task.Menu ?? task.Nhom,TenHienThi(task.Ten));
        source = relation;
        filter = row ?? new();
        keyword.Text = state?.Keyword ?? "";
        conditions = state?.Conditions;
        receipt = state?.Receipt;
        available.Visible = Metric == null && task.Ten is ("Đầu sách" or "Cuốn sách");
        available.Checked = state?.Available ?? (source == "SanSang");
        search.Visible = !task.Ghi;
        // Gợi ý cụ thể những gì có thể gõ vào ô tìm kiếm của từng màn.
        keyword.PlaceholderText = task.Ten switch {
            "Lượt đang mượn" => "Mã cuốn, tên sách, họ tên, mã trường",
            "Đầu sách" or "Cuốn sách" or "Tra cứu sách" => "Tên sách, tác giả hoặc mã sách",
            "Danh sách thẻ" => "Mã thẻ, mã độc giả hoặc trạng thái",
            "Danh sách độc giả" => "Họ tên, mã độc giả hoặc mã trường",
            "Danh sách tài khoản" => "Tên đăng nhập, vai trò hoặc trạng thái",
            "Danh sách đăng ký" => "Mã cuốn, mã độc giả hoặc trạng thái",
            "Hộp thông báo" => "Nội dung hoặc người nhận",
            _ => "Gõ để lọc kết quả đang hiện"
        };
        description.Text = task.Ten switch {
            "Lượt đang mượn" => session.VaiTro == VaiTro.DocGia
                ? "Các sách bạn đang mượn. Chọn một dòng rồi bấm Gia hạn nếu cần thêm thời gian."
                : "Tất cả lượt đang mượn, hạn trả gần nhất ở trên. Gõ vào ô tìm kiếm để lọc; chọn một dòng rồi bấm thao tác bên dưới.",
            "Danh mục dùng chung" => "Nhấp đúp một dòng để xem sách liên quan.",
            "Đầu sách" => "Nhấp đúp đầu sách để xem các cuốn thuộc ấn bản này.",
            "Cuốn sách" => "Tra cứu từng bản sách, vị trí và tình trạng lưu thông.",
            _ when task.Ghi => "Chọn thao tác bên dưới để nhập thông tin và xác nhận.",
            "Thống kê theo kỳ" => "Số liệu từ đầu tháng đến hôm nay. Bấm \"Chọn kỳ khác\" để đổi khoảng ngày.",
            "Lịch sử và nghĩa vụ" => "Bấm \"Chọn độc giả\" (hoặc vào Danh sách độc giả, chọn một người rồi bấm \"Mở hồ sơ\") để xem sách đang mượn, khoản nợ, đăng ký chờ.",
            "Xem sự cố" => "Mọi sự cố mất/hỏng, việc chưa xong ở trên. Chọn một dòng: chỉ nút hợp với bước hiện tại mới bấm được.",
            _ when task.Truong.Length > 0 => $"Bấm \"Nhập điều kiện\" và nhập {string.Join(", ", task.Truong.Select(x => x.TrimStart('?').ToLower()))} để xem. Ô tìm kiếm lọc trong kết quả đã hiện.",
            _ => "Chọn một dòng: các nút bên dưới chỉ sáng khi dùng được với dòng đó."
        };
        if (Metric != null) description.Text = filter["Nhãn"];
        if (state != null) description.Text = state.Description;
        result.Visible = false;
        if (task.Ten is "Cuốn sách" or "Đầu sách" or "Danh mục dùng chung" or "Thống kê theo kỳ" || !task.Ghi && task.Truong.Length == 0 || state?.Tab != null || Metric != null)
        {
            Run(task,new());
            if (keyword.TextLength > 0 && !task.Ghi && task.Ten is not ("Đầu sách" or "Cuốn sách")) FilterGrid();
        }
        BuildActions();
    }

    // Các nút thao tác của trang. Mỗi nút gắn với một quy tắc "dùng được khi nào" theo dòng đang chọn,
    // để người dùng thấy ngay nút nào hợp lệ thay vì bấm rồi mới bị báo lỗi.
    // Quy tắc ở đây chỉ để gợi ý trên giao diện; quyết định cuối cùng vẫn do Service kiểm tra.
    private readonly List<(Button Nut, string Ten)> rowButtons = new();
    private readonly Label hint = AppTheme.Label("");

    private void BuildActions()
    {
        while (bar.Controls.Count > 0) bar.Controls[0].Dispose();
        rowButtons.Clear();
        hint.Text = "";
        if (active is not { } task) return;
        Button AddButton(string name, Action click, string? caption = null)
        {
            var button = AppTheme.Button(caption ?? name, name.StartsWith("Sửa") ? AppTheme.Sand :
                name.StartsWith("Thêm") || name.StartsWith("Cấp") || name.StartsWith("Nhập") || name.StartsWith("Lưu") ? AppTheme.Mint :
                name.StartsWith("Ngừng") || name.StartsWith("Hủy") || name.StartsWith("Đóng") || name.StartsWith("Vô hiệu")
                    || name.StartsWith("Dừng") || name is "Báo mất" or "Thanh lý" ? AppTheme.Rose : AppTheme.Primary);
            button.Click += (_,_) => click();
            bar.Controls.Add(button);
            return button;
        }
        void AddRowButton(string name)
        {
            if (!byName.ContainsKey(name)) return;
            rowButtons.Add((AddButton(name, () => FromRow(name), NhanNut(name)), name));
        }
        if (task.Ten == "Cuốn sách")
            AddButton("Lọc mã đầu sách", () => Run(task,new(),true), "Lọc theo đầu sách");
        if (Metric != null) AddButton("Bỏ lọc tổng quan", () => SelectTask(task));
        if (Metric == null && !task.Ghi && task.Truong.Length > 0 && task.Ten != "Cuốn sách")
            AddButton("Nhập điều kiện", () => Run(task,new(),hoi: true), task.Ten == "Thống kê theo kỳ" ? "Chọn kỳ khác" : "Chọn độc giả");
        if (task.Ten == "Danh mục dùng chung")
        {
            string? name = result.SelectedTab?.Name switch {
                "TacGia" => "Lưu tác giả", "TheLoai" => "Lưu thể loại",
                "NhaXuatBan" => "Lưu nhà xuất bản", "KeSach" => "Lưu kệ sách", _ => null
            };
            if (name != null && byName.ContainsKey(name))
            {
                AddButton("Thêm mới", () => Write(name,new()));
                rowButtons.Add((AddButton("Sửa mục đã chọn", () => WithRow(row => Write(name,row))), "Sửa mục đã chọn"));
                if (name == "Lưu kệ sách" && byName.ContainsKey("Ngừng dùng kệ"))
                    rowButtons.Add((AddButton("Ngừng dùng kệ", () => WithRow(row => Write("Ngừng dùng kệ",row))), "Ngừng dùng kệ"));
            }
            bar.Controls.Add(hint);
            UpdateButtons();
            return;
        }
        string[] create = task.Ten switch {
            "Đầu sách" => ["Thêm đầu sách"], "Cuốn sách" => ["Nhập cuốn"], "Danh sách thẻ" => ["Cấp thẻ"],
            "Danh sách đăng ký" => ["Đăng ký chờ"], "Các đợt giữ chỗ" => ["Xét lượt hết hạn", "Xét đợt giữ chỗ"],
            "Hộp thông báo" => ["Nhắc quá hạn"], _ => []
        };
        foreach (var name in create.Where(byName.ContainsKey)) AddButton(name, () => Write(name,new()), NhanNut(name));
        string[] links = task.Ten switch {
            "Đầu sách" => ["Cuốn sách","Sửa đầu sách"],
            "Cuốn sách" => ["Lập phiếu mượn", "Nhận trả sách", "Gia hạn lượt mượn", "Đăng ký chờ", "Chuyển kệ",
                "Hoàn tất sửa chữa", "Duyệt định giá", "Duyệt thanh lý", "Thanh lý"],
            "Lượt đang mượn" => ["Gia hạn lượt mượn", "Nhận trả sách", "Báo mất"],
            "Danh sách thẻ" => ["Lập phiếu mượn", "Lượt đang mượn", "Gia hạn thẻ", "Khôi phục thẻ", "Cấp lại thẻ", "Tạo tài khoản độc giả"],
            "Danh sách độc giả" => ["Lịch sử và nghĩa vụ", "Tạo tài khoản độc giả", "Xác nhận nghĩa vụ", "Dừng quyền", "Đóng hồ sơ"],
            "Danh sách tài khoản" => ["Mở khóa tài khoản", "Vô hiệu hóa tài khoản"],
            "Lịch sử và nghĩa vụ" or "Nghĩa vụ hiện tại" => ["Xác nhận thu tiền", "Ghi chờ đối soát", "Đối soát"],
            "Hộp thông báo" => ["Gửi lại thông báo"],
            "Danh sách đăng ký" => ["Hủy đăng ký", "Chờ bản thay thế"],
            "Các đợt giữ chỗ" => ["Chuyển lượt", "Tạm dừng đợt"],
            "Xem sự cố" => ["Duyệt định giá", "Chốt bồi thường", "Chốt phạt mất", "Tất toán mất",
                "Duyệt bản thay thế", "Nhận bản thay thế", "Duyệt thanh lý", "Thanh lý"], _ => [] };
        foreach (var name in links) AddRowButton(name);
        bar.Controls.Add(hint);
        UpdateButtons();
    }

    private static string NhanNut(string name) => name switch
    {
        "Cuốn sách" => "Xem các cuốn",
        "Lượt đang mượn" => "Xem sách đang mượn",
        "Lịch sử và nghĩa vụ" => "Mở hồ sơ",
        "Tạo tài khoản độc giả" => "Tạo tài khoản đăng nhập",
        "Gia hạn lượt mượn" => "Gia hạn",
        "Nhận trả sách" => "Nhận trả",
        "Xét lượt hết hạn" => "Xử lý giữ chỗ hết hạn",
        "Nhắc quá hạn" => "Gửi nhắc quá hạn ngay",
        "Chờ bản thay thế" => "Chọn chờ bản thay thế",
        _ => name
    };

    // Đọc dòng đang chọn theo tên cột gốc (TrangThai, HanTra...), giá trị chưa đổi sang chữ hiển thị.
    private Dictionary<string,string>? RawRow()
    {
        if (Grid?.CurrentRow is not { Index: >= 0 } current) return null;
        var row = new Dictionary<string,string>();
        foreach (DataGridViewCell cell in current.Cells)
            if (cell.OwningColumn is { } column) row[column.Name] = cell.Value?.ToString() ?? "";
        return row;
    }

    // Lý do nút không dùng được với dòng đang chọn, hoặc null nếu dùng được.
    private string? LyDoKhongDung(string name, Dictionary<string,string>? row)
    {
        if (row == null) return "Chọn một dòng trong bảng trước.";
        string V(string key) => row.GetValueOrDefault(key) ?? "";
        var today = clock.HomNay;
        string tt = V("TrangThai");
        switch (active?.Ten)
        {
            case "Cuốn sách":
                string ltt = V("TrangThaiLuuThong"), vl = V("TinhTrangVatLy");
                return name switch
                {
                    "Lập phiếu mượn" when ltt is not ("SanSang" or "DangGiuCho") => "Cuốn không sẵn sàng để mượn.",
                    "Nhận trả sách" or "Gia hạn lượt mượn" when ltt != "DangMuon" => "Cuốn này không có người đang mượn.",
                    "Đăng ký chờ" when ltt == "SanSang" => "Cuốn đang trên kệ: mượn trực tiếp, không cần đăng ký chờ.",
                    "Đăng ký chờ" when ltt is "Mat" or "DaThanhLy" or "KhongLuuThong" => "Cuốn không còn lưu thông.",
                    "Chuyển kệ" when ltt is "DangMuon" or "Mat" or "DaThanhLy" => "Chỉ chuyển kệ cuốn đang ở thư viện.",
                    "Hoàn tất sửa chữa" when ltt != "DangSua" => "Cuốn không ở trạng thái đang sửa.",
                    "Duyệt định giá" when V("GiaBia").Length > 0 => "Cuốn đã có giá bìa, không cần định giá.",
                    "Duyệt thanh lý" or "Thanh lý" when vl != "HuNang" || ltt == "DaThanhLy" => "Chỉ thanh lý cuốn hư nặng chưa thanh lý.",
                    _ => null
                };
            case "Danh sách thẻ":
                if (tt != "HienHanh") return "Thẻ đã được thay hoặc đã hủy.";
                bool het = DateOnly.TryParse(V("NgayHetHan"), System.Globalization.CultureInfo.InvariantCulture, out var hetHan);
                return name switch
                {
                    "Gia hạn thẻ" when het && hetHan < today => "Thẻ đã hết hạn: dùng Khôi phục thẻ.",
                    "Gia hạn thẻ" when het && hetHan > today.AddDays(30) => "Chỉ gia hạn trong 30 ngày trước khi hết hạn.",
                    "Khôi phục thẻ" when het && hetHan >= today => "Thẻ còn hạn, không cần khôi phục.",
                    "Lập phiếu mượn" when het && hetHan < today => "Thẻ đã hết hạn.",
                    _ => null
                };
            case "Danh sách tài khoản":
                return name switch
                {
                    "Mở khóa tài khoản" when tt != "BiKhoa" => "Tài khoản không bị khóa.",
                    "Vô hiệu hóa tài khoản" when tt == "VoHieuHoa" => "Tài khoản đã bị vô hiệu hóa.",
                    _ => null
                };
            case "Danh sách đăng ký":
                return name switch
                {
                    "Hủy đăng ký" when tt is not ("DangCho" or "DaDuocChon" or "DangCoQuyenNhan" or "TamDung") => "Đăng ký đã kết thúc.",
                    "Chờ bản thay thế" when tt != "TamDung" => "Chỉ dùng khi hàng chờ đang tạm dừng.",
                    _ => null
                };
            case "Các đợt giữ chỗ":
                return tt != "DangXuLy" ? "Đợt này không còn đang xử lý." : null;
            case "Hộp thông báo":
                return tt == "DaGui" ? "Thông báo đã gửi." : null;
            case "Lịch sử và nghĩa vụ" or "Nghĩa vụ hiện tại":
                if (!row.ContainsKey("MaKhoan")) return "Mở tab Khoản thu và chọn một khoản.";
                return name switch
                {
                    "Xác nhận thu tiền" or "Ghi chờ đối soát" when tt != "ChuaThu" => "Khoản này không còn chờ thu.",
                    "Đối soát" when tt != "ChoDoiSoat" => "Khoản này không chờ đối soát.",
                    _ => null
                };
            case "Xem sự cố":
                if (tt == "HoanTat") return "Sự cố đã xử lý xong.";
                string loai = V("Loai");
                return name switch
                {
                    "Chốt phạt mất" or "Tất toán mất" when loai != "Mat" => "Chỉ dùng cho sự cố mất sách.",
                    _ => null
                };
        }
        return null;
    }

    // Bật/tắt nút theo dòng đang chọn và ghi lý do bên cạnh (nút bị tắt trong WinForms không hiện tooltip).
    private void UpdateButtons()
    {
        if (rowButtons.Count == 0) return;
        var row = RawRow();
        var lyDo = new List<string>();
        foreach (var (nut, ten) in rowButtons)
        {
            var vi = LyDoKhongDung(ten, row);
            nut.Enabled = vi == null;
            // Nút vẽ theo màu riêng nên phải tự làm mờ khi tắt, nếu không trông vẫn như bấm được.
            nut.Tag ??= (nut.BackColor, nut.ForeColor);
            var (nen, chu) = ((Color, Color))nut.Tag;
            nut.BackColor = nut.Enabled ? nen : Color.FromArgb(235, 235, 235);
            nut.ForeColor = nut.Enabled ? chu : Color.FromArgb(150, 150, 150);
            if (vi != null && !lyDo.Contains(vi)) lyDo.Add(vi);
        }
        hint.ForeColor = AppTheme.Muted;
        hint.Margin = new Padding(8, 10, 3, 3);
        hint.Text = row == null ? "Chọn một dòng để dùng các nút." : lyDo.Count == 0 ? "" : "Nút mờ: " + lyDo[0];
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
        var task = byName[name];
        var table = Grid?.Tag as System.Data.DataTable;
        bool creating = name.StartsWith("Lưu ") && row.Count == 0;
        using var dialog = new NhapLieu(task,session,row,creating ? table : null);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var tab = result.SelectedTab?.Name;
        if (active != null) Run(active,new());
        if (keyword.TextLength > 0 && active?.Ten is not ("Đầu sách" or "Cuốn sách")) FilterGrid();
        if (tab != null && result.TabPages.ContainsKey(tab)) result.SelectedTab = result.TabPages[tab];
        // Không bật hộp thoại sau mỗi thao tác thành công (làm chậm quầy); báo ở thanh trạng thái,
        // kèm kết quả chính (mã thẻ mới, hạn trả mới, mã phê duyệt...) để người dùng biết ngay.
        var ketQua = TomTatKetQua(dialog.KetQua);
        status.Text = $"✓ Đã thực hiện: {name}{(ketQua.Length > 0 ? " · " + ketQua : "")}   ·   {clock.BayGio.ToLocalTime():HH:mm:ss}";
    }

    private static string TomTatKetQua(object? value)
    {
        if (value is null) return "";
        if (value is string s) return s;
        try
        {
            var json = System.Text.Json.JsonSerializer.SerializeToElement(value);
            if (json.ValueKind != System.Text.Json.JsonValueKind.Object) return json.ToString();
            var phan = json.EnumerateObject()
                .Where(p => p.Value.ValueKind is System.Text.Json.JsonValueKind.String or System.Text.Json.JsonValueKind.Number
                    && (p.Name.StartsWith("Ma") || p.Name is "HanTra" or "TongTien" or "NgayHetHan"))
                .Take(3).Select(p => $"{BangKetQua.Ten(p.Name)} {p.Value}");
            return string.Join(", ", phan);
        }
        catch (NotSupportedException) { return ""; }
    }

    // Việc định kỳ mà Koha chạy bằng tác vụ nền: nhắc quá hạn và chuyển lượt giữ chỗ hết hạn.
    // Chạy khi nhân viên đăng nhập; mã yêu cầu theo ngày/giờ nên gọi lặp lại vẫn an toàn.
    private void ChayViecDinhKy()
    {
        if (session.VaiTro is not (VaiTro.ThuThu or VaiTro.QuanLy)) return;
        try
        {
            nghiepVu.ThongBao.TaoNhacQuaHan(clock.HomNay);
            nghiepVu.HangCho.XuLyHetLuot(session, "XuLyHetLuot:" + clock.BayGio.ToString("yyyyMMddHH"));
        }
        catch (Exception ex) when (ex is NghiepVuException or IOException or InvalidOperationException)
        {
            status.Text = "Chưa chạy được nhắc quá hạn tự động: " + ex.Message;
        }
    }

    private void FromRow(string name) => WithRow(values =>
    {
        if (name == "Cuốn sách") { Related("DauSach",values); return; }
        // Từ một thẻ: mở danh sách lượt đang mượn và lọc sẵn theo độc giả của thẻ đó.
        if (name == "Lượt đang mượn")
        {
            nav.SelectedNode = nodes[name];
            if (values.GetValueOrDefault("Mã độc giả") is { Length: > 0 } maDg)
            {
                keyword.Text = maDg;
                FilterGrid();
            }
            return;
        }
        // Từ một thẻ: mượn sách ở Quầy lưu thông với hồ sơ của thẻ đó mở sẵn.
        if (name == "Lập phiếu mượn" && active?.Ten == "Danh sách thẻ" && session.VaiTro == VaiTro.ThuThu
            && values.GetValueOrDefault("Mã thẻ") is { Length: > 0 } maThe)
        {
            MoQuay(maThe);
            return;
        }
        // Thu tiền: điền sẵn "mã khoản=số còn nợ" từ dòng đã chọn, không bắt gõ mã dài.
        if (values.TryGetValue("Mã khoản", out var khoan) && name == "Xác nhận thu tiền")
        {
            var conNo = nghiepVu.TraCuuThongKe.XemNghiaVu(session, values.GetValueOrDefault("Mã độc giả") is { Length: > 0 } dg ? dg : null)
                .KhoanThu.FirstOrDefault(x => x.MaKhoan == khoan)?.SoTienConNo() ?? 0;
            values["Khoản thu và số tiền"] = $"{khoan}={conNo:0}";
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
                catch (NghiepVuException ex) { GoiYLoi.Hien(this, ex, name); return; }
            }
        }
        var task = byName[name];
        // Thao tác ghi: mở form nhập (đã điền sẵn từ dòng), xong thì ở lại trang hiện tại và tải lại bảng.
        if (task.Ghi) { Write(name, values); return; }
        if (nodes.TryGetValue(name, out var node)) nav.SelectedNode = node;
        Run(task,values);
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

    // Trang xem có điều kiện: chạy luôn nếu đủ điều kiện (từ dòng đã chọn, hoặc có giá trị mặc định
    // như khoảng ngày), chỉ mở hộp nhập khi thiếu điều kiện hoặc người dùng bấm "Chọn...".
    private bool DuDieuKien(TacVu task, Dictionary<string,string> initial) =>
        task.Truong.Where(s => !s.StartsWith('?')).All(s => initial.GetValueOrDefault(s) is { Length: > 0 }
            || s is "Từ ngày" or "Đến ngày" || s == "Mã độc giả" && session.MaDocGia != null);

    private object? ChayKhongHoi(TacVu task, Dictionary<string,string> initial)
    {
        var inputs = new Dictionary<string,Control>();
        try
        {
            foreach (var spec in task.Truong)
            {
                var name = spec.TrimStart('?');
                var c = DuLieuNhap.TaoO(name, session, chon: false);
                if (initial.TryGetValue(name, out var v) && v.Length > 0) DuLieuNhap.DienSan(c, v);
                inputs[name] = c;
            }
            var value = task.Chay(new DuLieuNhap(inputs, Guid.NewGuid().ToString()));
            conditions = inputs.ToDictionary(p => p.Key, p => p.Value switch {
                DateTimePicker d => (object)d.Value, CheckBox c => c.Checked, var x => x.Text });
            return value;
        }
        finally { foreach (var input in inputs.Values) input.Dispose(); }
    }

    private void Run(TacVu task, Dictionary<string,string> initial, bool filterTitle = false, bool hoi = false)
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
            else if (!task.Ghi && !hoi && initial.Count == 0 && conditions != null) value = ReadAgain(task, conditions);
            else if (!task.Ghi && !hoi && DuDieuKien(task, initial)) value = ChayKhongHoi(task, initial);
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
                else if (task.Ten == "Danh sách độc giả") FromRow("Lịch sử và nghĩa vụ");
                });
                foreach (TabPage page in result.TabPages)
                    foreach (var grid in page.Controls.OfType<DataGridView>())
                        grid.SelectionChanged += (_,_) => UpdateButtons();
            }
            finally { changingTabs = false; }
            UpdateCount();
            UpdateButtons();
        }
        catch (Exception ex) when (ex is NghiepVuException or IOException or ArgumentException or FormatException)
        { GoiYLoi.Hien(this, ex, task.Ten); }
    }
}
