using LibraryManagementSystem.Domain.Exceptions;

namespace LibraryManagementSystem.WinForms;

// Thông báo lỗi dễ hiểu: giữ nguyên câu lỗi của tầng nghiệp vụ (nói cái gì sai),
// thêm một câu "Cách xử lý" theo mã lỗi để người mới biết làm gì tiếp.
// Chỉ là phần hiển thị: không kiểm tra lại quy tắc nghiệp vụ.
internal static class GoiYLoi
{
    private static readonly Dictionary<string, string> CachXuLy = new()
    {
        ["CON_NO"] = "Thu các khoản còn nợ ở Quầy lưu thông (tab Thu tiền), hoặc chờ quản lý đối soát khoản chuyển khoản, rồi thử lại.",
        ["HAN_MUC"] = "Độc giả đã mượn đủ số cuốn được phép. Nhận trả bớt sách trước khi cho mượn thêm.",
        ["THE_HET_HAN"] = "Vào Độc giả và thẻ → Danh sách thẻ, chọn thẻ rồi bấm Gia hạn thẻ (còn ≤ 30 ngày) hoặc Khôi phục thẻ (đã hết hạn).",
        ["THE_CU"] = "Thẻ này đã được thay hoặc hủy. Dùng thẻ hiện hành của độc giả (xem ở Danh sách thẻ).",
        ["GIA_HAN"] = "Mỗi lượt chỉ được gia hạn một lần và phải trước hạn trả. Sách đã quá hạn cần mang trả tại quầy.",
        ["NGOAI_CUA_SO"] = "Chỉ gia hạn thẻ trong 30 ngày cuối trước khi hết hạn. Thẻ đã hết hạn thì dùng Khôi phục thẻ.",
        ["SAI_NHANH"] = "Thẻ chưa hết hạn: dùng Gia hạn thẻ thay vì Khôi phục thẻ.",
        ["MUON_TRUC_TIEP"] = "Cuốn đang có trên kệ nên không cần đăng ký chờ: mang đến quầy để mượn ngay.",
        ["DA_CHO"] = "Mỗi độc giả chỉ có một đăng ký chờ. Hủy đăng ký cũ (Lưu thông → Danh sách đăng ký) rồi đăng ký lại.",
        ["CO_HANG_CHO"] = "Cuốn đang có người chờ. Xem ở Lưu thông → Danh sách đăng ký trước khi thao tác.",
        ["DU_LIEU_CU"] = "Dữ liệu vừa thay đổi. Bấm Làm mới rồi thao tác lại.",
        ["KHONG_SAN_SANG"] = "Kiểm tra trạng thái cuốn ở Sách và kho → Cuốn sách (đang mượn, đang giữ chỗ hay đang sửa).",
        ["CHUA_GIAO_DUOC"] = "Kiểm tra trạng thái cuốn ở Sách và kho → Cuốn sách.",
        ["KHONG_LUU_THONG"] = "Cuốn đã mất, thanh lý hoặc ngừng lưu thông nên không thao tác được.",
        ["DOC_GIA_KHOA"] = "Quản lý mở khóa ở Độc giả và thẻ → Danh sách tài khoản.",
        ["TAI_KHOAN_KHOA"] = "Quản lý mở khóa ở Độc giả và thẻ → Danh sách tài khoản.",
        ["DUNG_QUYEN"] = "Độc giả đã bị dừng quyền sử dụng. Liên hệ quản lý để xem hồ sơ.",
        ["QUYEN"] = "Tài khoản đang đăng nhập không có quyền này. Đăng nhập bằng tài khoản thủ thư hoặc quản lý phù hợp.",
        ["DOI_SOAT"] = "Khoản chuyển khoản phải được quản lý đối soát trước khi xác nhận.",
        ["TEN_TRUNG"] = "Chọn một tên đăng nhập khác.",
        ["DA_CO_TAI_KHOAN"] = "Độc giả đã có tài khoản. Nếu tài khoản bị khóa, nhờ quản lý mở khóa.",
        ["TIEN"] = "Số tiền thu phải bằng đúng số còn nợ của khoản (đã điền sẵn khi chọn dòng).",
        ["PHE_DUYET"] = "Cần quản lý duyệt trước: mở Sự cố và bồi thường, chọn dòng rồi bấm nút Duyệt tương ứng.",
        ["DINH_GIA"] = "Cuốn thiếu giá bìa: quản lý cần Duyệt định giá trước khi chốt bồi thường.",
        ["SO_NGAY"] = "Chọn 3, 5 hoặc 7 ngày.",
        ["DANH_SACH_CUON"] = "Chọn ít nhất một cuốn và không lặp mã.",
        ["TINH_TRANG"] = "Sau khi sửa, chọn tình trạng Tốt hoặc Hao mòn.",
        ["HO_SO_DONG"] = "Hồ sơ độc giả đã đóng nên không thao tác thêm được.",
        ["CON_NGHIA_VU"] = "Độc giả còn sách chưa trả, khoản nợ hoặc sự cố chưa xong. Xem ở Độc giả và thẻ → Lịch sử và nghĩa vụ.",
        ["KHONG_THANH_LY"] = "Chỉ thanh lý cuốn hư nặng đã được nhận lại và đã được quản lý duyệt thanh lý.",
        ["THANH_LY"] = "Chỉ thanh lý cuốn hư nặng đã được nhận lại và đã được quản lý duyệt thanh lý.",
    };

    public static string VanBan(Exception ex)
    {
        if (ex is NghiepVuException nv && CachXuLy.TryGetValue(nv.MaLoi, out var goiY))
            return $"{ex.Message}\r\n\r\nCách xử lý: {goiY}";
        return ex.Message;
    }

    // Một dòng cho thanh trạng thái (Quầy lưu thông).
    public static string MotDong(Exception ex) =>
        ex is NghiepVuException nv && CachXuLy.TryGetValue(nv.MaLoi, out var goiY) ? $"{ex.Message} → {goiY}" : ex.Message;

    public static void Hien(IWin32Window owner, Exception ex, string title) =>
        MessageBox.Show(owner, VanBan(ex), title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
