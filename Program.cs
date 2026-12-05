using System.Globalization;
using System.Text;
using System.Text.Json;
using LibraryManagementSystem;
using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.ValueObjects;
using LibraryManagementSystem.Infrastructure.Gateways;
using LibraryManagementSystem.Tests;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

if (args.Contains("--test"))
{
    Environment.ExitCode = ChayKiemThu();
    return;
}
if (args.Length != 0 && !args.SequenceEqual(new[] { "--demo" }))
{
    Console.WriteLine("Cách chạy: dotnet run [-- --demo | -- --test]");
    Environment.ExitCode = 2;
    return;
}

try
{
    var boot = new AppBootstrapper(AppContext.BaseDirectory);
    var truong = new DonViTruongGiaLap(new[]
    {
        new ThongTinTruong("SV01", "Nguyễn Văn An", LoaiDocGia.SinhVien, true),
        new ThongTinTruong("GV01", "Trần Minh Anh", LoaiDocGia.GiangVien, true),
        new ThongTinTruong("SV02", "Lê Văn Bình", LoaiDocGia.SinhVien, true),
        new ThongTinTruong("SV03", "Phạm Minh Hà", LoaiDocGia.SinhVien, true)
    });
    // Dữ liệu trình diễn độc lập, không đụng tới file dữ liệu nghiệp vụ thật.
    var duongDan = Path.Combine(AppContext.BaseDirectory, "Data", "demo-thu-vien.json");
    bool khoMoi = !File.Exists(duongDan) && !File.Exists(duongDan + ".bak");
    using var app = new NghiepVuMuon(duongDan, boot.CauHinh, boot.DongHo, truong);
    if (khoMoi) TaoDuLieuMau(app, boot.DongHo.HomNay);

    Console.WriteLine("HỆ THỐNG QUẢN LÝ THƯ VIỆN — CONSOLE DEMO");
    Console.WriteLine("Tài khoản mẫu: thuthu / quanly / sv01 / gv01 | Mật khẩu: Demo123!");
    Console.WriteLine("Dữ liệu: " + duongDan);
    while (true)
    {
        Console.WriteLine("\n1. Đăng nhập\n2. Chạy toàn bộ kiểm thử\n0. Thoát");
        var chon = Nhap("Chọn");
        if (chon == "0") break;
        if (chon == "2") { Environment.ExitCode = ChayKiemThu(); continue; }
        if (chon != "1") { Console.WriteLine("Lựa chọn không hợp lệ."); continue; }

        PhienLamViec? p = null;
        try
        {
            p = app.TaiKhoan.DangNhap(Nhap("Tên đăng nhập"), MatKhau());
            MenuChinh(app, p, boot.DongHo);
        }
        catch (NghiepVuException e) { Console.WriteLine($"[LỖI {e.MaLoi}] {e.Message}"); }
        finally { if (p != null) app.TaiKhoan.DangXuat(p); }
    }
}
catch (EndOfStreamException) { }
catch (Exception e)
{
    Console.Error.WriteLine("Không thể tiếp tục: " + e.Message);
    Environment.ExitCode = 1;
}

static void MenuChinh(NghiepVuMuon a, PhienLamViec p, IDongHo dongHo)
{
    while (true)
    {
        Console.WriteLine($"\n===== MENU THƯ VIỆN | {p.VaiTro} =====");
        Console.WriteLine("1. Quản lý thẻ thư viện (UC01–02)");
        Console.WriteLine("2. Mượn và gia hạn sách (UC03–04)");
        Console.WriteLine("3. Trả sách và thu tiền (UC05)");
        Console.WriteLine("4. Hàng chờ và giữ chỗ (UC06–07)");
        Console.WriteLine("5. Mất, hỏng, bồi thường và thay thế (UC08–09)");
        Console.WriteLine("6. Xác nhận nghĩa vụ, đóng hồ sơ (UC10)");
        Console.WriteLine("7. Quản lý danh mục và vị trí (UC11)");
        Console.WriteLine("8. Tra cứu và thống kê (UC12)");
        Console.WriteLine("9. Thông báo và nhắc quá hạn");
        Console.WriteLine("0. Đăng xuất");
        var chon = Nhap("Chọn");
        if (chon == "0") return;
        try
        {
            switch (chon)
            {
                case "1": MenuThe(a, p); break;
                case "2": MenuMuon(a, p); break;
                case "3": MenuTra(a, p, dongHo); break;
                case "4": MenuCho(a, p); break;
                case "5": MenuSuCo(a, p); break;
                case "6": MenuHoSo(a, p); break;
                case "7": MenuSach(a, p); break;
                case "8": MenuTraCuu(a, p, dongHo); break;
                case "9": MenuThongBao(a, p, dongHo); break;
                default: Console.WriteLine("Lựa chọn không hợp lệ."); break;
            }
        }
        catch (NghiepVuException e) { Console.WriteLine($"[LỖI {e.MaLoi}] {e.Message}"); }
        catch (Exception e) when (e is FormatException or ArgumentException or OverflowException)
        { Console.WriteLine("Dữ liệu không hợp lệ: " + e.Message); }
    }
}

static void MenuThe(NghiepVuMuon a, PhienLamViec p)
{
    Console.WriteLine("1. Danh sách thẻ | 2. Cấp mới | 3. Cấp lại | 4. Gia hạn | 5. Khôi phục | 0. Quay lại");
    switch (Nhap("Chọn"))
    {
        case "1": In(a.The.DanhSach(p)); break;
        case "2": In(a.The.CapThe(p, MaMoi(), Nhap("Mã trường"), ChonEnum<LoaiDocGia>(), Nhap("Họ tên"))); break;
        case "3": In(a.The.CapLaiThe(p, MaMoi(), Nhap("Mã độc giả"), Nhap("Mã thẻ cũ"), Nhap("Lý do"))); break;
        case "4": In(a.The.GiaHanThe(p, MaMoi(), Nhap("Mã thẻ"))); break;
        case "5": In(a.The.KhoiPhucThe(p, MaMoi(), Nhap("Mã thẻ"))); break;
        case "0": break;
        default: Console.WriteLine("Lựa chọn không hợp lệ."); break;
    }
}

static void MenuMuon(NghiepVuMuon a, PhienLamViec p)
{
    Console.WriteLine("1. Lập phiếu mượn nhiều cuốn | 2. Gia hạn dòng mượn | 0. Quay lại");
    switch (Nhap("Chọn"))
    {
        case "1":
            var the = Nhap("Mã thẻ");
            var ds = DanhSachMa("Mã cuốn, cách nhau bằng dấu phẩy")
                .Select(ma => new CuonMuon(ma, PhienBan(a, p, ma))).ToArray();
            In(a.MuonTra.LapPhieuMuon(p, MaMoi(), the, ds));
            break;
        case "2":
            In(a.GiaHan.GiaHan(p, MaMoi(), Nhap("Mã dòng mượn"), SoNguyen("Số ngày thêm (3/5/7)"))); break;
        case "0": break;
        default: Console.WriteLine("Lựa chọn không hợp lệ."); break;
    }
}

static void MenuTra(NghiepVuMuon a, PhienLamViec p, IDongHo dongHo)
{
    Console.WriteLine("1. Nhận trả cuốn | 2. Xác nhận thu đủ | 3. Ghi chờ đối soát | 4. Đối soát | 0. Quay lại");
    switch (Nhap("Chọn"))
    {
        case "1":
            var dong = Nhap("Mã dòng mượn");
            var cuon = Nhap("Mã cuốn");
            var ngay = Ngay("Ngày nhận (yyyy-MM-dd, để trống = hôm nay)", dongHo.HomNay);
            In(a.MuonTra.TraTungCuon(p, MaMoi(), dong, cuon, PhienBan(a, p, cuon), ngay,
                ChonEnum<TinhTrangSach>(), TuyChon("Minh chứng nếu hỏng")));
            break;
        case "2":
            var ds = DanhSachMa("Các mã khoản thu, phân cách bằng dấu phẩy")
                .Select(ma => new TienThu(ma, Tien($"Thực nhận cho {ma}"))).ToArray();
            In(a.ThanhToan.XacNhanThu(p, MaMoi(), ds, Nhap("Căn cứ thu"))); break;
        case "3": In(a.ThanhToan.GhiChoDoiSoat(p, MaMoi(), Nhap("Mã khoản"), Nhap("Bằng chứng"))); break;
        case "4": In(a.ThanhToan.DoiSoat(p, MaMoi(), Nhap("Mã khoản"), Nhap("Căn cứ"))); break;
        case "0": break;
        default: Console.WriteLine("Lựa chọn không hợp lệ."); break;
    }
}

static void MenuCho(NghiepVuMuon a, PhienLamViec p)
{
    Console.WriteLine("1. Xem đăng ký | 2. Đăng ký | 3. Hủy | 4. Xem đợt giữ chỗ | 5. Xét hết lượt");
    Console.WriteLine("6. Xét đợt | 7. Chuyển lượt | 8. Chọn tiếp tục chờ bản thay thế | 9. Tạm dừng đợt | 0. Quay lại");
    switch (Nhap("Chọn"))
    {
        case "1": In(a.HangCho.DanhSach(p)); break;
        case "2": In(a.HangCho.DangKyCho(p, MaMoi(), MaDocGia(p), Nhap("Mã cuốn"))); break;
        case "3": In(a.HangCho.HuyDangKy(p, MaMoi(), Nhap("Mã đăng ký"), Nhap("Lý do"))); break;
        case "4": In(a.HangCho.CacDot(p)); break;
        case "5": In(a.HangCho.XuLyHetLuot(p, MaMoi())); break;
        case "6": In(a.HangCho.XetDotGiuCho(p, MaMoi(), Nhap("Mã cuốn"), Nhap("Mã dòng nguồn"), MaMoi())); break;
        case "7": In(a.HangCho.ChuyenLuot(p, MaMoi(), Nhap("Mã đợt"))); break;
        case "8": In(a.HangCho.ChonTiepTuc(p, MaMoi(), Nhap("Mã đăng ký"), CoKhong("Tiếp tục chờ?"))); break;
        case "9": In(a.HangCho.TamDungDot(p, MaMoi(), Nhap("Mã cuốn"), Nhap("Lý do"))); break;
        case "0": break;
        default: Console.WriteLine("Lựa chọn không hợp lệ."); break;
    }
}

static void MenuSuCo(NghiepVuMuon a, PhienLamViec p)
{
    Console.WriteLine("1. Báo mất | 2. Duyệt định giá | 3. Chốt bồi thường | 4. Chốt phạt mất | 5. Tất toán mất");
    Console.WriteLine("6. Duyệt bản thay thế | 7. Nhận bản thay thế | 8. Duyệt thanh lý | 9. Thanh lý | 10. Xem sự cố | 0. Quay lại");
    switch (Nhap("Chọn"))
    {
        case "1": In(a.SuCo.BaoMat(p, MaMoi(), Nhap("Mã dòng"), Nhap("Minh chứng"))); break;
        case "2": In(a.SuCo.DuyetDinhGia(p, MaMoi(), Nhap("Mã cuốn"), Tien("Giá định"), Nhap("Căn cứ"))); break;
        case "3": In(a.SuCo.ChotBoiThuong(p, MaMoi(), Nhap("Mã sự cố"), Nhap("Căn cứ"), CoKhong("Hỏng đã có khi giao?"))); break;
        case "4": In(a.SuCo.ChotPhatMat(p, MaMoi(), Nhap("Mã sự cố"))); break;
        case "5": In(a.SuCo.TatToanMat(p, MaMoi(), Nhap("Mã sự cố"))); break;
        case "6": In(a.SuCo.DuyetBanThayThe(p, MaMoi(), Nhap("Mã sự cố"), Nhap("Mã đầu sách mới"), Nhap("Căn cứ"))); break;
        case "7": In(a.SuCo.NhanBanThayThe(p, MaMoi(), Nhap("Mã sự cố"), Nhap("Mã phê duyệt"), Nhap("Mã cuốn mới"),
            Nhap("Mã đầu sách mới"), Nhap("Mã kệ"), ChonEnum<TinhTrangSach>(), TuyChon("Mã duyệt thanh lý nếu có"))); break;
        case "8": In(a.SuCo.DuyetThanhLy(p, MaMoi(), Nhap("Mã cuốn"), Nhap("Căn cứ"))); break;
        case "9": In(a.SuCo.ThanhLy(p, MaMoi(), Nhap("Mã cuốn"), Nhap("Mã duyệt"), Nhap("Lý do"))); break;
        case "10": In(a.TraCuuThongKe.XemSuCo(p, Nhap("Mã độc giả"))); break;
        case "0": break;
        default: Console.WriteLine("Lựa chọn không hợp lệ."); break;
    }
}

static void MenuHoSo(NghiepVuMuon a, PhienLamViec p)
{
    Console.WriteLine("1. Danh sách độc giả | 2. Xem nghĩa vụ | 3. Xác nhận nghĩa vụ | 4. Đóng hồ sơ | 5. Dừng quyền | 0. Quay lại");
    switch (Nhap("Chọn"))
    {
        case "1": In(a.HoSo.DanhSach(p)); break;
        case "2": In(a.HoSo.XemNghiaVu(p, MaDocGia(p))); break;
        case "3": In(a.HoSo.XacNhanNghiaVu(p, MaMoi(), Nhap("Mã độc giả"), Nhap("Căn cứ"))); break;
        case "4":
            if (CoKhong("Xác nhận đóng hồ sơ?")) In(a.HoSo.DongHoSo(p, MaMoi(), Nhap("Mã độc giả"), Nhap("Lý do"))); break;
        case "5": In(a.HoSo.HanCheKhiBuocRoiTruong(p, MaMoi(), Nhap("Mã độc giả"), Nhap("Căn cứ"))); break;
        case "0": break;
        default: Console.WriteLine("Lựa chọn không hợp lệ."); break;
    }
}

static void MenuSach(NghiepVuMuon a, PhienLamViec p)
{
    Console.WriteLine("1. Đầu sách | 2. Cuốn sách | 3. Lưu tác giả | 4. Lưu thể loại | 5. Lưu NXB | 6. Lưu kệ");
    Console.WriteLine("7. Thêm đầu sách | 8. Sửa đầu sách | 9. Nhập cuốn | 10. Chuyển kệ | 11. Ngừng dùng kệ | 12. Xem danh mục | 0. Quay lại");
    switch (Nhap("Chọn"))
    {
        case "1": In(a.Sach.DanhSachDauSach(p)); break;
        case "2": In(a.Sach.DanhSachCuon(p)); break;
        case "3": In(a.Sach.LuuTacGia(p, MaMoi(), Nhap("Mã tác giả"), Nhap("Tên"))); break;
        case "4": In(a.Sach.LuuTheLoai(p, MaMoi(), Nhap("Mã thể loại"), Nhap("Tên"))); break;
        case "5": In(a.Sach.LuuNhaXuatBan(p, MaMoi(), Nhap("Mã NXB"), Nhap("Tên"))); break;
        case "6": In(a.Sach.LuuKe(p, MaMoi(), Nhap("Mã kệ"), Nhap("Khu"), Nhap("Tầng"), Nhap("Dãy"))); break;
        case "7": In(a.Sach.ThemDauSach(p, MaMoi(), Nhap("Mã đầu sách"), Nhap("Tên"), Nhap("Phiên bản"), Nhap("Ngôn ngữ"),
            DanhSachMa("Mã tác giả, cách nhau bằng dấu phẩy"), Nhap("Mã thể loại"), TuyChon("Mã NXB"), GiaTuyChon())); break;
        case "8": In(a.Sach.CapNhatDauSach(p, MaMoi(), Nhap("Mã đầu sách"), Nhap("Tên"), Nhap("Ngôn ngữ"), Nhap("Phiên bản"), Nhap("Mã thể loại"))); break;
        case "9": In(a.Sach.NhapCuon(p, MaMoi(), Nhap("Mã cuốn"), Nhap("Mã đầu sách"), GiaTuyChon(), ChonEnum<TinhTrangSach>(),
            TuyChon("Mã kệ"), TuyChon("Vị trí chi tiết"))); break;
        case "10":
            var ma = Nhap("Mã cuốn");
            In(a.Sach.ChuyenKe(p, MaMoi(), ma, Nhap("Mã kệ mới"), TuyChon("Vị trí chi tiết"), PhienBan(a, p, ma))); break;
        case "11": In(a.Sach.NgungDungKe(p, MaMoi(), Nhap("Mã kệ"))); break;
        case "12":
            In(a.Sach.DanhMuc<TacGia>(p)); In(a.Sach.DanhMuc<TheLoai>(p)); In(a.Sach.DanhMuc<NhaXuatBan>(p)); In(a.Sach.DanhMuc<KeSach>(p)); break;
        case "0": break;
        default: Console.WriteLine("Lựa chọn không hợp lệ."); break;
    }
}

static void MenuTraCuu(NghiepVuMuon a, PhienLamViec p, IDongHo dongHo)
{
    Console.WriteLine("1. Tra cứu sách | 2. Xem lịch sử và nghĩa vụ | 3. Thống kê | 4. Xem sự cố | 0. Quay lại");
    switch (Nhap("Chọn"))
    {
        case "1": In(a.TraCuuThongKe.TraCuu(p, TuyChon("Từ khóa") ?? "", TuyChon("Mã thể loại"), CoKhong("Chỉ cuốn sẵn sàng?"))); break;
        case "2": In(a.TraCuuThongKe.XemNghiaVu(p, MaDocGia(p))); break;
        case "3": In(a.TraCuuThongKe.ThongKe(p, Ngay("Từ ngày (yyyy-MM-dd)"), Ngay("Đến ngày (yyyy-MM-dd)", dongHo.HomNay))); break;
        case "4": In(a.TraCuuThongKe.XemSuCo(p, Nhap("Mã độc giả"))); break;
        case "0": break;
        default: Console.WriteLine("Lựa chọn không hợp lệ."); break;
    }
}

static void MenuThongBao(NghiepVuMuon a, PhienLamViec p, IDongHo dongHo)
{
    Console.WriteLine("1. Xem thông báo | 2. Tạo nhắc quá hạn | 3. Gửi lại | 0. Quay lại");
    switch (Nhap("Chọn"))
    {
        case "1": In(a.ThongBao.DanhSach(p)); break;
        case "2":
            if (p.VaiTro is not (VaiTro.ThuThu or VaiTro.QuanLy)) throw new NghiepVuException("QUYEN", "Chỉ nhân viên được kích hoạt tác vụ.");
            a.ThongBao.TaoNhacQuaHan(dongHo.HomNay); Console.WriteLine("Đã kiểm tra quá hạn."); break;
        case "3": In(a.ThongBao.GuiLai(p, MaMoi(), Nhap("Mã thông báo"))); break;
        case "0": break;
        default: Console.WriteLine("Lựa chọn không hợp lệ."); break;
    }
}

static int ChayKiemThu()
{
    var suites = new Func<int>[]
    {
        KiemThuNenTang.RunAll, KiemThuTheThuVien.RunAll, KiemThuTheService.RunAll,
        KiemThuSachService.RunAll, KiemThuMuonGiaHan.RunAll, KiemThuHangChoService.RunAll,
        KiemThuHoSoService.RunAll, KiemThuSuCoService.RunAll, KiemThuTraCuuThongKeService.RunAll,
        KiemThuTichHop.RunAll
    };
    int loi = 0;
    foreach (var suite in suites)
    {
        try { loi += suite(); }
        catch (Exception e) { loi++; Console.WriteLine("[FAIL] " + e.Message); }
    }
    Console.WriteLine($"\n===== TỔNG KẾT: {suites.Length} bộ kiểm thử, {loi} lỗi =====");
    return loi == 0 ? 0 : 1;
}

static void TaoDuLieuMau(NghiepVuMuon a, DateOnly ngay)
{
    var tx = a.GiaoDich;
    tx.BatDau();
    try
    {
        tx.Kho<NhanVien>().Luu(new NhanVien("NV01", "Thủ thư mẫu", VaiTro.ThuThu));
        tx.Kho<NhanVien>().Luu(new NhanVien("NV02", "Quản lý mẫu", VaiTro.QuanLy));
        tx.Kho<TaiKhoan>().Luu(new TaiKhoan("TKTT", "thuthu", "Demo123!", VaiTro.ThuThu, maNhanVien: "NV01"));
        tx.Kho<TaiKhoan>().Luu(new TaiKhoan("TKQL", "quanly", "Demo123!", VaiTro.QuanLy, maNhanVien: "NV02"));
        tx.Kho<DocGia>().Luu(new SinhVien("DG01", "SV01", "Nguyễn Văn An"));
        tx.Kho<DocGia>().Luu(new GiangVien("DG02", "GV01", "Trần Minh Anh"));
        tx.Kho<TheThuVien>().Luu(new TheThuVien("THE01", "DG01", ngay));
        tx.Kho<TheThuVien>().Luu(new TheThuVien("THE02", "DG02", ngay));
        tx.Kho<TaiKhoan>().Luu(new TaiKhoan("TK01", "sv01", "Demo123!", VaiTro.DocGia, maDocGia: "DG01"));
        tx.Kho<TaiKhoan>().Luu(new TaiKhoan("TK02", "gv01", "Demo123!", VaiTro.DocGia, maDocGia: "DG02"));
        tx.Kho<TacGia>().Luu(new TacGia("TG01", "Tác giả mẫu"));
        tx.Kho<TheLoai>().Luu(new TheLoai("TL01", "Tin học"));
        tx.Kho<KeSach>().Luu(new KeSach("KE01", new ViTriKe("A", "1", "1")));
        tx.Kho<DauSach>().Luu(new DauSach("DS01", "Lập trình hướng đối tượng", "1", "Tiếng Việt", new[] { "TG01" }, "TL01", giaBia: 100000));
        for (int i = 1; i <= 5; i++)
        {
            var cuon = new CuonSach($"C{i:00}", "DS01", 100000);
            cuon.ChuyenKe("KE01", null);
            tx.Kho<CuonSach>().Luu(cuon);
        }
        tx.Commit();
    }
    catch { tx.Rollback(); throw; }
}

static void In<T>(T duLieu)
{
    Console.WriteLine(JsonSerializer.Serialize(duLieu, new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    }));
}
static long PhienBan(NghiepVuMuon a, PhienLamViec p, string ma) =>
    (a.KhoSach.TimCuon(p, ma) ?? throw new NghiepVuException("KHONG_TIM_THAY", "Không tìm thấy cuốn sách.")).PhienBanDuLieu;
static string MaDocGia(PhienLamViec p) => p.VaiTro == VaiTro.DocGia ? p.MaDocGia! : Nhap("Mã độc giả");
static string? TuyChon(string nhan) { Console.Write(nhan + ": "); var s = Console.ReadLine() ?? throw new EndOfStreamException(); return string.IsNullOrWhiteSpace(s) ? null : s.Trim(); }
static string Nhap(string nhan)
{
    while (true)
    {
        string? giaTri = TuyChon(nhan);

        if (giaTri != null)
            return giaTri;

        Console.WriteLine("Không được để trống. Vui lòng nhập lại.");
    }
}
static string MatKhau()
{
    Console.Write("Mật khẩu: ");
    if (Console.IsInputRedirected) return Console.ReadLine() ?? throw new EndOfStreamException();
    var s = new StringBuilder();
    while (true)
    {
        var k = Console.ReadKey(true);
        if (k.Key == ConsoleKey.Enter) { Console.WriteLine(); return s.ToString(); }
        if (k.Key == ConsoleKey.Backspace && s.Length > 0) s.Length--;
        else if (!char.IsControl(k.KeyChar)) s.Append(k.KeyChar);
    }
}
static string[] DanhSachMa(string nhan) => Nhap(nhan).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
static int SoNguyen(string nhan) => int.Parse(Nhap(nhan), CultureInfo.InvariantCulture);
static decimal Tien(string nhan) => decimal.Parse(Nhap(nhan), CultureInfo.InvariantCulture);
static decimal? GiaTuyChon() { var s = TuyChon("Giá bìa (trống nếu chưa có)"); return s == null ? null : decimal.Parse(s, CultureInfo.InvariantCulture); }
static DateOnly Ngay(string nhan, DateOnly? macDinh = null) => TuyChon(nhan) is string s
    ? DateOnly.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture)
    : macDinh ?? throw new FormatException("Thiếu ngày.");
static bool CoKhong(string nhan) => Nhap(nhan + " (y/n)").ToLowerInvariant() switch
{
    "y" or "yes" or "c" => true, "n" or "no" or "k" => false,
    _ => throw new FormatException("Hãy nhập y hoặc n.")
};
static T ChonEnum<T>() where T : struct, Enum
{
    foreach (var v in Enum.GetValues<T>()) Console.WriteLine($"{Convert.ToInt32(v)}. {v}");
    var s = Nhap("Chọn " + typeof(T).Name);
    if (!Enum.TryParse<T>(s, true, out var kq) || !Enum.IsDefined(kq)) throw new FormatException("Giá trị không hợp lệ.");
    return kq;
}