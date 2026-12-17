using System.Data;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LibraryManagementSystem.WinForms;

internal static class BangKetQua
{
    private static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() } };
    private static readonly Dictionary<string,string> TieuDe = new()
    {
        ["MaCuon"]="Mã cuốn", ["MaDauSach"]="Mã đầu sách", ["TenSach"]="Tên sách", ["MaKe"]="Mã kệ",
        ["PhienBan"]="Phiên bản", ["NgonNgu"]="Ngôn ngữ", ["GiaBia"]="Giá bìa", ["GiaDinhGia"]="Giá định giá",
        ["TinhTrangVatLy"]="Tình trạng vật lý", ["TrangThaiLuuThong"]="Trạng thái lưu thông",
        ["MaDong"]="Mã dòng mượn", ["MaPhieu"]="Mã phiếu", ["MaDocGia"]="Mã độc giả", ["MaThe"]="Mã thẻ",
        ["NgayMuon"]="Ngày mượn", ["HanTra"]="Hạn trả", ["NgayNhan"]="Ngày nhận", ["DaGiaHan"]="Đã gia hạn",
        ["TrangThai"]="Trạng thái", ["LichSuMuon"]="Lịch sử mượn", ["HangCho"]="Hàng chờ", ["KhoanThu"]="Khoản thu",
        ["DangMuon"]="Đang mượn", ["QuaHan"]="Quá hạn", ["ChuaThu"]="Chưa thu", ["PhieuDaThu"]="Phiếu đã thu",
        ["TacGia"]="Tác giả", ["TheLoai"]="Thể loại", ["NhaXuatBan"]="Nhà xuất bản", ["KeSach"]="Kệ sách",
        ["MaKhoan"]="Mã khoản", ["MaSuCo"]="Mã sự cố", ["MaDangKy"]="Mã đăng ký", ["MaDot"]="Mã đợt",
        ["HoTen"]="Họ tên", ["SoTien"]="Số tiền", ["TienPhat"]="Tiền phạt", ["MaThuVien"]="Mã thư viện",
        ["NoiDung"]="Nội dung", ["NguoiNhan"]="Người nhận", ["The"]="Thẻ", ["Cuon"]="Cuốn sách",
        ["MaTruong"]="Mã trường", ["SoNgayQuaHan"]="Số ngày quá hạn",
        ["GiaTriChot"]="Giá chốt bồi thường", ["TienBoiThuong"]="Tiền bồi thường",
        ["BoiThuongConNo"]="Bồi thường còn nợ", ["PhatConNo"]="Phạt còn nợ",
        ["TongThucThu"]="Tổng thực thu", ["TongPhaiThu"]="Tổng phải thu", ["KetQua"]="Kết quả"
    };
    // Ngày hiện hành lấy từ IDongHo (form chính gán), dùng để tô màu các dòng quá hạn.
    public static Func<DateOnly>? HomNay { get; set; }
    public static readonly Color MauQuaHan = AppTheme.DangerSoft;

    // Dòng còn đang mượn mà hạn trả đã qua thì tô đỏ nhạt (giống danh sách mượn của Libib).
    public static void ToQuaHan(DataGridView grid)
    {
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || HomNay is null || !grid.Columns.Contains("HanTra")) return;
            var row = grid.Rows[e.RowIndex];
            var han = row.Cells["HanTra"].Value?.ToString();
            bool conMuon = !grid.Columns.Contains("TrangThai") ||
                row.Cells["TrangThai"].Value?.ToString() is "DangMuon" or "Đang mượn";
            if (conMuon && DateOnly.TryParse(han, System.Globalization.CultureInfo.InvariantCulture, out var hanTra) && hanTra < HomNay())
                e.CellStyle!.BackColor = MauQuaHan;
        };
    }

    // Ẩn cột chỉ chứa mã GUID do hệ thống sinh (mã dòng mượn, mã phiếu...): người dùng không cần đọc
    // chúng. Cột vẫn còn trong lưới nên các nút thao tác lấy giá trị từ dòng đã chọn như trước,
    // và ô tìm kiếm vẫn lọc được theo các mã này.
    private static void AnMaNoiBo(DataGridView grid, DataTable table)
    {
        var an = grid.Columns.Cast<DataGridViewColumn>().Where(col => table.Columns.Contains(col.Name) && LaMaNoiBo(table, col.Name)).ToList();
        if (an.Count == 0 || an.Count == grid.Columns.Count) return;
        foreach (var col in an) col.Visible = false;
    }

    private static bool LaMaNoiBo(DataTable table, string column)
    {
        bool coGiaTri = false;
        foreach (DataRow row in table.Rows)
        {
            var value = row[column]?.ToString() ?? "";
            if (value.Length == 0) continue;
            if (!Guid.TryParse(value, out _)) return false;
            coGiaTri = true;
        }
        return coGiaTri;
    }

    public static string Ten(string key) => TieuDe.GetValueOrDefault(key) ?? AppTheme.Caption(key);

    public static void Hien(TabControl tabs, object? value, Action<DataGridView> onDouble)
    {
        while (tabs.TabPages.Count > 0) tabs.TabPages[0].Dispose();
        var root = JsonSerializer.SerializeToElement(value, Json);
        var tables = new Dictionary<string,DataTable>();
        void Row(string group, JsonElement row, Dictionary<string,string>? parent = null)
        {
            if (!tables.TryGetValue(group, out var table)) tables[group] = table = new DataTable();
            if (row.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in row.EnumerateArray()) Row(group, item, parent);
                return;
            }
            var flat = parent == null ? new Dictionary<string,string>() : new(parent);
            if (row.ValueKind == JsonValueKind.Object)
            {
                var nested = new List<JsonProperty>();
                foreach (var prop in row.EnumerateObject())
                {
                    if (prop.Name.StartsWith('$')) continue;
                    if (prop.Value.ValueKind == JsonValueKind.Object ||
                        (prop.Value.ValueKind == JsonValueKind.Array && (prop.Value.EnumerateArray().Any(x => x.ValueKind == JsonValueKind.Object) || prop.Name is "TacGia" or "TheLoai" or "NhaXuatBan" or "KeSach" or "ViTriKe" && prop.Value.GetArrayLength() == 0)))
                        nested.Add(prop);
                    else if (prop.Value.ValueKind == JsonValueKind.Array)
                        flat[prop.Name] = string.Join(", ", prop.Value.EnumerateArray().Select(x => x.ToString()));
                    else flat[prop.Name] = prop.Value.ValueKind switch {
                        JsonValueKind.True => "Có", JsonValueKind.False => "Không", _ => prop.Value.ToString()
                    };
                }
                foreach (var prop in nested)
                    Row(prop.Name, prop.Value, flat.Where(x => x.Key.StartsWith("Ma") && x.Value.Length > 0)
                        .ToDictionary(x => x.Key, x => x.Value));
            }
            else flat["KetQua"] = row.ValueKind == JsonValueKind.Null ? "Hoàn tất" : row.ToString();

            if (flat.Count == 0) return;
            foreach (var key in flat.Keys) if (!table.Columns.Contains(key)) table.Columns.Add(key);
            var data = table.NewRow();
            foreach (var item in flat) data[item.Key] = item.Value;
            table.Rows.Add(data);
        }
        Row("KetQua", root);
        foreach (var (name, table) in tables)
        {
            if (name == "KetQua" && table.Columns.Count == 0 && tables.Count > 1) continue;
            var page = new TabPage($"{Ten(name)} ({table.Rows.Count})") { Name = name, BackColor = Color.White, Padding = new Padding(6) };
            tabs.TabPages.Add(page);
            if (table.Rows.Count == 0)
            {
                page.Controls.Add(new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Text = "Chưa có dữ liệu.", ForeColor = AppTheme.Muted });
                continue;
            }
            var grid = new DataGridView { Dock = DockStyle.Fill, DataSource = table, Tag = table, ReadOnly = true,
                RowHeadersVisible = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, BorderStyle = BorderStyle.None,
                BackgroundColor = Color.White, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells };
            AppTheme.Grid(grid);
            ToQuaHan(grid);
            if (table.Columns.Count <= 5)
            {
                grid.DataBindingComplete += (_,_) => {
                    if (grid.Columns.Count == 0) return;
                    foreach (DataGridViewColumn column in grid.Columns)
                        column.MinimumWidth = Math.Max(95,TextRenderer.MeasureText(Ten(column.Name),grid.Font).Width + 46);
                    grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                };
            }
            grid.HandleCreated += (_,_) => {
                grid.ColumnHeadersHeight = Math.Max(grid.LogicalToDeviceUnits(44),grid.Font.Height+12);
                grid.RowTemplate.Height = Math.Max(grid.LogicalToDeviceUnits(40),grid.Font.Height+10);
            };
            page.Controls.Add(grid);
            grid.DataBindingComplete += (_,_) => {
                foreach (DataGridViewColumn col in grid.Columns) col.HeaderText = Ten(col.Name);
                AnMaNoiBo(grid, table);
            };
            foreach (DataGridViewColumn col in grid.Columns) col.HeaderText = Ten(col.Name);
            grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) onDouble(grid); };
        }
    }
}