using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Entities;
using LibraryManagementSystem.Domain.Enums;

namespace LibraryManagementSystem.WinForms;

internal enum Quyen { TatCa, NhanVien, ThuThu, QuanLy, MuonGiaHan }
internal sealed record TacVu(string Nhom, string Ten, Quyen Quyen, bool Ghi, string[] Truong,
    Func<DuLieuNhap, object?> Chay)
{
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
    public static List<TacVu> Tao(NghiepVuMuon a, PhienLamViec p)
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
        Them("Ngừng dùng kệ", nv, true, "Mã kệ", f => a.Sach.NgungDungKe(p, f.Id, f["Mã kệ"]));

        nhom = "Thẻ thư viện";
        Them("Danh sách thẻ", nv, false, "", f => a.The.DanhSach(p));
        Them("Cấp thẻ", nv, true, "Mã trường|Loại độc giả|Họ tên", f =>
            a.The.CapThe(p, f.Id, f["Mã trường"], Enum.Parse<LoaiDocGia>(f["Loại độc giả"]), f["Họ tên"]));
        Them("Cấp lại thẻ", nv, true, "Mã độc giả|Mã thẻ cũ|Lý do", f =>
            a.The.CapLaiThe(p, f.Id, f["Mã độc giả"], f["Mã thẻ cũ"], f["Lý do"]));
        Them("Gia hạn thẻ", nv, true, "Mã thẻ", f => a.The.GiaHanThe(p, f.Id, f["Mã thẻ"]));
        Them("Khôi phục thẻ", nv, true, "Mã thẻ", f => a.The.KhoiPhucThe(p, f.Id, f["Mã thẻ"]));

        nhom = "Mượn và gia hạn";
        Them("Lượt đang mượn", all, false, "Mã độc giả", f =>
            a.TraCuuThongKe.XemNghiaVu(p, DocGia(f)).LichSuMuon.Where(x => x.TrangThai == TrangThaiMuon.DangMuon).ToArray());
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
        Them("Xem sự cố", nv, false, "Mã độc giả", f => a.TraCuuThongKe.XemSuCo(p, f["Mã độc giả"]));
        Them("Báo mất", tt, true, "Mã dòng mượn|Minh chứng", f => a.SuCo.BaoMat(p, f.Id, f["Mã dòng mượn"], f["Minh chứng"]));
        Them("Duyệt định giá", ql, true, "Mã cuốn|Giá định|Căn cứ", f => a.SuCo.DuyetDinhGia(p, f.Id, f["Mã cuốn"], f.SoTien("Giá định"), f["Căn cứ"]));
        Them("Chốt bồi thường", tt, true, "Mã sự cố|Căn cứ|Hỏng đã có khi giao", f =>
            a.SuCo.ChotBoiThuong(p, f.Id, f["Mã sự cố"], f["Căn cứ"], f.Co("Hỏng đã có khi giao")));
        Them("Chốt phạt mất", tt, true, "Mã sự cố", f => a.SuCo.ChotPhatMat(p, f.Id, f["Mã sự cố"]));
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
        Them("Nhắc quá hạn", nv, true, "", f => { a.ThongBao.TaoNhacQuaHan(DateOnly.FromDateTime(DateTime.Today)); return "Đã kiểm tra các lượt quá hạn."; });
        Them("Gửi lại thông báo", nv, true, "Mã thông báo", f => a.ThongBao.GuiLai(p, f.Id, f["Mã thông báo"]));
        return ds.Where(t => t.ChoPhep(p.VaiTro)).ToList();
    }
}