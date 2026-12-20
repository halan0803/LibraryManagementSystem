using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Entities;
using LibraryManagementSystem.Domain.Enums;

namespace LibraryManagementSystem.WinForms;

internal enum Quyen { TatCa, NhanVien, ThuThu, QuanLy, MuonGiaHan }
internal sealed record TacVu(string Nhom, string Ten, Quyen Quyen, bool Ghi, string[] Truong,
    Func<DuLieuNhap, object?> Chay)
{
    // Nhóm hiển thị trên menu trái; null = không có mục riêng trên menu, chỉ mở bằng nút trên trang liên quan.
    public string? Menu { get; init; }

    public bool ChoPhep(VaiTro? vaiTro) => Quyen switch
    {
        WinForms.Quyen.NhanVien => vaiTro is VaiTro.ThuThu or VaiTro.QuanLy,
        WinForms.Quyen.ThuThu => vaiTro == VaiTro.ThuThu,
        WinForms.Quyen.QuanLy => vaiTro == VaiTro.QuanLy,
        WinForms.Quyen.MuonGiaHan => vaiTro is VaiTro.DocGia or VaiTro.ThuThu,
        _ => true
    };
}

internal static class DanhSachTacVu
{
    public static List<TacVu> Tao(NghiepVuMuon a, PhienLamViec p, LibraryManagementSystem.Application.Interfaces.IDongHo dongHo)
    {
        var ds = new List<TacVu>();
        const Quyen all = Quyen.TatCa, nv = Quyen.NhanVien, tt = Quyen.ThuThu, ql = Quyen.QuanLy;
        string nhom = "Danh mục và vị trí";
        void Them(string ten, Quyen quyen, bool ghi, string fields, Func<DuLieuNhap, object?> goi)
            => ds.Add(new(nhom, ten, quyen, ghi, fields.Split('|', StringSplitOptions.RemoveEmptyEntries), goi));
        long Version(string ma) => a.KhoSach.TimCuon(p, ma)?.PhienBanDuLieu
            ?? throw new ArgumentException($"Không tìm thấy cuốn {ma}.");
        string DocGia(DuLieuNhap f) => p.MaDocGia ?? f["Mã độc giả"];
        Them("Đầu sách", all, false, "", f => a.Sach.DanhSachDauSach(p));
        Them("Cuốn sách", all, false, "?Mã đầu sách", f => a.Sach.DanhSachCuon(p)
            .Where(c => f.TuyChon("Mã đầu sách") is not string ma || c.MaDauSach == ma).ToArray());
        Them("Danh mục dùng chung", nv, false, "", f => new {
            TacGia = a.Sach.DanhMuc<TacGia>(p), TheLoai = a.Sach.DanhMuc<TheLoai>(p),
            NhaXuatBan = a.Sach.DanhMuc<NhaXuatBan>(p), KeSach = a.Sach.DanhMuc<KeSach>(p) });
        Them("Lưu tác giả", nv, true, "Mã tác giả|Tên tác giả", f =>
            a.Sach.LuuTacGia(p, f.Id, f["Mã tác giả"], f["Tên tác giả"]));
        Them("Lưu thể loại", nv, true, "Mã thể loại|Tên thể loại", f =>
            a.Sach.LuuTheLoai(p, f.Id, f["Mã thể loại"], f["Tên thể loại"]));
        Them("Lưu nhà xuất bản", nv, true, "Mã NXB|Tên nhà xuất bản", f =>
            a.Sach.LuuNhaXuatBan(p, f.Id, f["Mã NXB"], f["Tên nhà xuất bản"]));
        Them("Lưu kệ sách", nv, true, "Mã kệ|Khu|Tầng|Dãy", f =>
            a.Sach.LuuKe(p, f.Id, f["Mã kệ"], f["Khu"], f["Tầng"], f["Dãy"]));
        Them("Thêm đầu sách", nv, true, "Mã đầu sách|Tên sách|Phiên bản|Ngôn ngữ|Mã tác giả (cách nhau bằng dấu phẩy)|Mã thể loại|?Mã NXB|?Giá bìa", f =>
            a.Sach.ThemDauSach(p, f.Id, f["Mã đầu sách"], f["Tên sách"], f["Phiên bản"], f["Ngôn ngữ"],
            f.CacMa("Mã tác giả (cách nhau bằng dấu phẩy)"), f["Mã thể loại"], f.TuyChon("Mã NXB"), f.GiaBia()));
        Them("Sửa đầu sách", nv, true, "Mã đầu sách|Tên sách|Ngôn ngữ|Phiên bản|Mã thể loại", f =>
            a.Sach.CapNhatDauSach(p, f.Id, f["Mã đầu sách"], f["Tên sách"], f["Ngôn ngữ"], f["Phiên bản"], f["Mã thể loại"]));
        Them("Nhập cuốn", nv, true, "Mã cuốn|Mã đầu sách|?Giá bìa|Tình trạng|?Mã kệ|?Vị trí chi tiết", f =>
            a.Sach.NhapCuon(p, f.Id, f["Mã cuốn"], f["Mã đầu sách"], f.GiaBia(), f.TinhTrang(), f.TuyChon("Mã kệ"), f.TuyChon("Vị trí chi tiết")));
        Them("Chuyển kệ", nv, true, "Mã cuốn|Mã kệ|?Vị trí chi tiết", f =>
            a.Sach.ChuyenKe(p, f.Id, f["Mã cuốn"], f["Mã kệ"], f.TuyChon("Vị trí chi tiết"), Version(f["Mã cuốn"])));
        // Cuốn đang sửa (sau khi trả hỏng) được đưa lại lưu thông: chỉ chọn Tốt hoặc Hao mòn.
        Them("Hoàn tất sửa chữa", nv, true, "Mã cuốn|Tình trạng", f =>
            a.Sach.HoanTatSuaChua(p, f.Id, f["Mã cuốn"], f.TinhTrang()));
        Them("Ngừng dùng kệ", nv, true, "Mã kệ", f => a.Sach.NgungDungKe(p, f.Id, f["Mã kệ"]));

        nhom = "Thẻ thư viện";
        Them("Danh sách thẻ", nv, false, "", f => a.The.DanhSach(p));
        Them("Cấp thẻ", nv, true, "Mã trường|Loại độc giả|Họ tên", f =>
            a.The.CapThe(p, f.Id, f["Mã trường"], Enum.Parse<LoaiDocGia>(f["Loại độc giả"]), f["Họ tên"]));
        Them("Cấp lại thẻ", nv, true, "Mã độc giả|Mã thẻ cũ|Lý do", f =>
            a.The.CapLaiThe(p, f.Id, f["Mã độc giả"], f["Mã thẻ cũ"], f["Lý do"]));
        Them("Gia hạn thẻ", nv, true, "Mã thẻ", f => a.The.GiaHanThe(p, f.Id, f["Mã thẻ"]));
        Them("Khôi phục thẻ", nv, true, "Mã thẻ", f => a.The.KhoiPhucThe(p, f.Id, f["Mã thẻ"]));

        Them("Tạo tài khoản độc giả", nv, true, "Mã độc giả|Tên đăng nhập|Mật khẩu", f =>
            new { MaTaiKhoan = a.TaiKhoan.TaoTaiKhoanDocGia(p, f.Id, f["Mã độc giả"], f["Tên đăng nhập"], f["Mật khẩu"]) });

        nhom = "Tài khoản";
        Them("Danh sách tài khoản", nv, false, "", f => a.TaiKhoan.DanhSach(p));
        Them("Mở khóa tài khoản", ql, true, "Mã tài khoản", f => new { MaTaiKhoan = a.TaiKhoan.MoKhoa(p, f.Id, f["Mã tài khoản"]) });
        Them("Vô hiệu hóa tài khoản", ql, true, "Mã tài khoản|Lý do", f =>
            new { MaTaiKhoan = a.TaiKhoan.VoHieuHoa(p, f.Id, f["Mã tài khoản"], f["Lý do"]) });

        nhom = "Mượn và gia hạn";
        // Không bắt nhập mã trước: mở màn là thấy ngay các lượt đang mượn (độc giả chỉ thấy của mình),
        // ô tìm kiếm phía trên lọc theo mã cuốn, tên sách, họ tên, mã độc giả hoặc mã trường.
        Them("Lượt đang mượn", all, false, "", f => a.TraCuuThongKe.DanhSachDangMuon(p));
        Them("Lập phiếu mượn", tt, true, "Mã thẻ|Mã cuốn (cách nhau bằng dấu phẩy)", f =>
            a.MuonTra.LapPhieuMuon(p, f.Id, f["Mã thẻ"], f.CacMa("Mã cuốn (cách nhau bằng dấu phẩy)")
            .Select(ma => new CuonMuon(ma, Version(ma))).ToArray()));
        Them("Gia hạn lượt mượn", Quyen.MuonGiaHan, true, "Mã dòng mượn|Số ngày mở cửa", f =>
            new { HanTra = a.GiaHan.GiaHan(p, f.Id, f["Mã dòng mượn"], int.Parse(f["Số ngày mở cửa"])) });

        nhom = "Trả sách và thu tiền";
        Them("Nhận trả sách", tt, true, "Mã dòng mượn|Mã cuốn|Ngày nhận|Tình trạng|?Minh chứng nếu hỏng", f =>
            a.MuonTra.TraTungCuon(p, f.Id, f["Mã dòng mượn"], f["Mã cuốn"], Version(f["Mã cuốn"]), f.Ngay("Ngày nhận"),
            f.TinhTrang(), f.TuyChon("Minh chứng nếu hỏng")));
        Them("Xác nhận thu tiền", tt, true, "Khoản thu và số tiền|Căn cứ", f =>
            a.ThanhToan.XacNhanThu(p, f.Id, f.CacKhoanThu(), f["Căn cứ"]));
        Them("Ghi chờ đối soát", tt, true, "Mã khoản|Bằng chứng", f => a.ThanhToan.GhiChoDoiSoat(p, f.Id, f["Mã khoản"], f["Bằng chứng"]));
        Them("Đối soát", ql, true, "Mã khoản|Căn cứ", f => a.ThanhToan.DoiSoat(p, f.Id, f["Mã khoản"], f["Căn cứ"]));

        nhom = "Hàng chờ và giữ chỗ";
        Them("Danh sách đăng ký", all, false, "", f => a.HangCho.DanhSach(p));
        Them("Đăng ký chờ", all, true, "Mã độc giả|Mã cuốn", f => a.HangCho.DangKyCho(p, f.Id, DocGia(f), f["Mã cuốn"]));
        Them("Hủy đăng ký", all, true, "Mã đăng ký|Lý do", f => a.HangCho.HuyDangKy(p, f.Id, f["Mã đăng ký"], f["Lý do"]));
        Them("Các đợt giữ chỗ", nv, false, "", f => a.HangCho.CacDot(p));
        Them("Xét lượt hết hạn", nv, true, "", f => a.HangCho.XuLyHetLuot(p, f.Id));
        Them("Xét đợt giữ chỗ", nv, true, "Mã cuốn|Mã dòng nguồn", f =>
            a.HangCho.XetDotGiuCho(p, f.Id, f["Mã cuốn"], f["Mã dòng nguồn"], f.Id));
        Them("Chuyển lượt", nv, true, "Mã đợt", f => a.HangCho.ChuyenLuot(p, f.Id, f["Mã đợt"]));
        Them("Chờ bản thay thế", all, true, "Mã đăng ký|Tiếp tục chờ", f =>
            a.HangCho.ChonTiepTuc(p, f.Id, f["Mã đăng ký"], f.Co("Tiếp tục chờ")));
        Them("Tạm dừng đợt", nv, true, "Mã cuốn|Lý do", f => a.HangCho.TamDungDot(p, f.Id, f["Mã cuốn"], f["Lý do"]));

        nhom = "Sự cố và bồi thường";
        // Mở ra là thấy mọi sự cố (chưa xong ở trên), không bắt gõ mã độc giả trước.
        // Kèm giá của cuốn (giá bìa, giá quản lý định nếu không có giá bìa), giá đã chốt để bồi thường
        // và hai khoản độc giả phải trả (bồi thường, phạt quá hạn) để thủ thư nhìn là biết số tiền.
        Them("Xem sự cố", nv, false, "", f =>
        {
            var cuonTheoMa = a.Sach.DanhSachCuon(p).ToDictionary(x => x.MaCuon);
            return a.HoSo.DanhSach(p).SelectMany(d =>
            {
                var suCo = a.TraCuuThongKe.XemSuCo(p, d.MaDocGia);
                if (suCo.Count == 0) return [];
                var nghiaVu = a.TraCuuThongKe.XemNghiaVu(p, d.MaDocGia);
                var dong = nghiaVu.LichSuMuon.ToLookup(x => x.MaDong);
                return suCo.Select(s =>
                {
                    var maCuon = dong[s.MaDongMuon].FirstOrDefault()?.MaCuon ?? "";
                    var cuon = cuonTheoMa.GetValueOrDefault(maCuon);
                    var boiThuong = nghiaVu.KhoanThu.FirstOrDefault(k => k.MaKhoan == s.MaKhoanBoiThuong);
                    var phatQuaHan = nghiaVu.KhoanThu.FirstOrDefault(k =>
                        k.MaDongMuon == s.MaDongMuon && k.Loai == LoaiKhoanThu.PhatQuaHan);
                    return new { s.MaSuCo, s.Loai, s.TrangThai, d.HoTen, d.MaDocGia, MaCuon = maCuon,
                        cuon?.GiaBia, cuon?.GiaDinhGia, s.GiaTriChot,
                        TienBoiThuong = boiThuong?.SoTienChot, BoiThuongConNo = boiThuong?.SoTienConNo(),
                        TienPhat = phatQuaHan?.SoTienChot, PhatConNo = phatQuaHan?.SoTienConNo(),
                        s.MaDongMuon };
                });
            }).OrderBy(x => x.TrangThai == TrangThaiSuCo.HoanTat).ToArray();
        });
        Them("Báo mất", tt, true, "Mã dòng mượn|Minh chứng", f => a.SuCo.BaoMat(p, f.Id, f["Mã dòng mượn"], f["Minh chứng"]));
        Them("Duyệt định giá", ql, true, "Mã cuốn|Giá định|Căn cứ", f => a.SuCo.DuyetDinhGia(p, f.Id, f["Mã cuốn"], f.SoTien("Giá định"), f["Căn cứ"]));
        // Hai thao tác chốt tiền trả về câu có số tiền (thay vì mã khoản) để thanh trạng thái báo rõ cho thủ thư.
        Them("Chốt bồi thường", tt, true, "Mã sự cố|Căn cứ|Hỏng đã có khi giao", f =>
        {
            var maKhoan = a.SuCo.ChotBoiThuong(p, f.Id, f["Mã sự cố"], f["Căn cứ"], f.Co("Hỏng đã có khi giao"));
            if (maKhoan is null) return "Không phải bồi thường, sự cố đã hoàn tất.";
            var khoan = a.HoSo.DanhSach(p).SelectMany(d => a.TraCuuThongKe.XemNghiaVu(p, d.MaDocGia).KhoanThu)
                .FirstOrDefault(k => k.MaKhoan == maKhoan);
            return khoan is null ? $"Đã tạo khoản bồi thường {maKhoan}."
                : $"Độc giả {khoan.MaDocGia} phải bồi thường {khoan.SoTienChot:N0}đ. Thu ở tab Thu tiền của Quầy lưu thông.";
        });
        Them("Chốt phạt mất", tt, true, "Mã sự cố", f =>
        {
            var kq = a.SuCo.ChotPhatMat(p, f.Id, f["Mã sự cố"]);
            return $"Phạt trả trễ còn nợ {kq.PhatConNo:N0}đ, bồi thường còn nợ {kq.BoiThuongConNo:N0}đ.";
        });
        Them("Tất toán mất", tt, true, "Mã sự cố", f => a.SuCo.TatToanMat(p, f.Id, f["Mã sự cố"]));
        Them("Duyệt bản thay thế", ql, true, "Mã sự cố|Mã đầu sách mới|Căn cứ", f =>
            a.SuCo.DuyetBanThayThe(p, f.Id, f["Mã sự cố"], f["Mã đầu sách mới"], f["Căn cứ"]));
        Them("Nhận bản thay thế", tt, true, "Mã sự cố|Mã phê duyệt|Mã cuốn mới|Mã đầu sách mới|Mã kệ|Tình trạng|?Mã duyệt thanh lý", f =>
            a.SuCo.NhanBanThayThe(p, f.Id, f["Mã sự cố"], f["Mã phê duyệt"], f["Mã cuốn mới"], f["Mã đầu sách mới"], f["Mã kệ"], f.TinhTrang(), f.TuyChon("Mã duyệt thanh lý")));
        Them("Duyệt thanh lý", ql, true, "Mã cuốn|Căn cứ", f => a.SuCo.DuyetThanhLy(p, f.Id, f["Mã cuốn"], f["Căn cứ"]));
        Them("Thanh lý", tt, true, "Mã cuốn|Mã phê duyệt|Lý do", f => a.SuCo.ThanhLy(p, f.Id, f["Mã cuốn"], f["Mã phê duyệt"], f["Lý do"]));

        nhom = "Hồ sơ độc giả";
        Them("Danh sách độc giả", nv, false, "", f => a.HoSo.DanhSach(p));
        Them("Nghĩa vụ hiện tại", all, false, "Mã độc giả", f => a.HoSo.XemNghiaVu(p, DocGia(f)));
        Them("Xác nhận nghĩa vụ", ql, true, "Mã độc giả|Căn cứ", f => a.HoSo.XacNhanNghiaVu(p, f.Id, f["Mã độc giả"], f["Căn cứ"]));
        Them("Đóng hồ sơ", ql, true, "Mã độc giả|Lý do", f => a.HoSo.DongHoSo(p, f.Id, f["Mã độc giả"], f["Lý do"]));
        Them("Dừng quyền", ql, true, "Mã độc giả|Căn cứ", f => a.HoSo.HanCheKhiBuocRoiTruong(p, f.Id, f["Mã độc giả"], f["Căn cứ"]));

        nhom = "Tra cứu và thống kê";
        Them("Tra cứu sách", all, false, "?Từ khóa|?Mã thể loại|Chỉ cuốn sẵn sàng", f =>
            a.TraCuuThongKe.TraCuu(p, f.TuyChon("Từ khóa") ?? "", f.TuyChon("Mã thể loại"), f.Co("Chỉ cuốn sẵn sàng")));
        Them("Lịch sử và nghĩa vụ", all, false, "Mã độc giả", f => a.TraCuuThongKe.XemNghiaVu(p, DocGia(f)));
        Them("Thống kê theo kỳ", nv, false, "Từ ngày|Đến ngày", f => a.TraCuuThongKe.ThongKe(p, f.Ngay("Từ ngày"), f.Ngay("Đến ngày")));
        nhom = "Thông báo";
        Them("Hộp thông báo", all, false, "", f => a.ThongBao.DanhSach(p));
        Them("Nhắc quá hạn", nv, true, "", f => { a.ThongBao.TaoNhacQuaHan(dongHo.HomNay); return "Đã kiểm tra các lượt quá hạn."; });
        Them("Gửi lại thông báo", nv, true, "Mã thông báo", f => a.ThongBao.GuiLai(p, f.Id, f["Mã thông báo"]));
        return ds.Where(t => t.ChoPhep(p.VaiTro)).Select(t => t with { Menu = MenuCua(t.Ten, p.VaiTro) }).ToList();
    }

    // Menu theo công việc hằng ngày: chỉ các trang xem/tra cứu, mỗi vai trò một bộ gọn.
    // Thao tác ghi (cấp thẻ, gia hạn, chốt bồi thường...) là nút trên trang của đối tượng tương ứng.
    public static readonly string[] ThuTuNhom = ["Sách và kho", "Độc giả và thẻ", "Lưu thông", "Sự cố và bồi thường", "Báo cáo và thông báo", "Tìm sách"];

    private static string? MenuCua(string ten, VaiTro? vaiTro)
    {
        if (vaiTro == VaiTro.DocGia)
            return ten is "Đầu sách" or "Cuốn sách" ? "Tìm sách" : null;
        return ten switch
        {
            "Đầu sách" or "Cuốn sách" or "Danh mục dùng chung" => "Sách và kho",
            "Danh sách độc giả" or "Danh sách thẻ" or "Lịch sử và nghĩa vụ" or "Danh sách tài khoản" => "Độc giả và thẻ",
            "Lượt đang mượn" or "Danh sách đăng ký" or "Các đợt giữ chỗ" => "Lưu thông",
            "Xem sự cố" => "Sự cố và bồi thường",
            "Thống kê theo kỳ" or "Hộp thông báo" => "Báo cáo và thông báo",
            _ => null
        };
    }
}