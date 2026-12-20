# Kịch bản demo phần mềm quản lý thư viện

Phần mềm có ba loại người dùng là độc giả, thủ thư và quản lý. Nhóm em demo 21 bước, đủ 12 use case, trong đó có cả mấy trường hợp nhập sai hoặc không đủ điều kiện.

Chương trình viết theo 4 tầng: Presentation, Application, Domain, Infrastructure. Form lấy thông tin người dùng nhập rồi gọi Service. Các quy định như số cuốn được mượn, tiền phạt thì kiểm tra ở Service và các lớp thực thể. Dữ liệu lưu trong file JSON.

## Chuẩn bị

Các tài khoản dùng để demo có chung mật khẩu `Demo123!`:

- `thuthu` là thủ thư, `quanly` là quản lý
- `sv01`, `sv02`, `sv03` là sinh viên
- `gv01` là giảng viên

Trong dữ liệu mẫu, SV01 đang mượn C03, SV02 mượn C117, SV10 mượn C126, và SV07 đang chờ cuốn C117. Ba bạn còn nợ tiền phạt trả trễ là SV03 (120.000đ), SV04 (85.000đ) và SV05 (30.000đ). Cuốn C111 bị hư nhẹ đang sửa, còn C114 và C123 đã được báo mất.

Quy định mượn trả:

- Sinh viên mượn tối đa 3 cuốn trong 14 ngày, giảng viên 5 cuốn trong 30 ngày. Thư viện nghỉ ngày nào thì không tính ngày đó.
- Trả trễ phạt 5.000đ một ngày, cũng chỉ tính ngày mở cửa.
- Mỗi lần mượn được gia hạn một lần, thêm 3, 5 hoặc 7 ngày.
- Làm hư nhẹ đền nửa giá bìa, hư nặng hoặc làm mất thì đền cả cuốn.

Nhóm em làm theo đúng thứ tự, vì có bước phải dùng sách hoặc thẻ của bước trước. Nhập xong thông tin thì bấm "Xác nhận", nếu chương trình hỏi lại thì bấm "Có".

## Tài khoản và thẻ

### Bước 1. Khóa và mở khóa tài khoản

Đăng nhập `sv03` và cố tình gõ sai mật khẩu 5 lần. Lúc này tài khoản đã bị khóa, nên có gõ đúng mật khẩu thì vẫn không vào được.

Để mở khóa, đăng nhập `quanly`, vào "Độc giả và thẻ", mở "Danh sách tài khoản", chọn dòng TK0006 rồi bấm "Mở khóa tài khoản". Sau đó `sv03` đăng nhập lại bình thường.

Lớp `TaiKhoan` chỉ giữ mật khẩu đã băm. Trạng thái tài khoản để private set, muốn khóa hay mở thì gọi `Khoa()` hoặc `MoKhoa()` (tính đóng gói).

### Bước 2. Cấp thẻ nhưng không đủ điều kiện

Đăng nhập `thuthu`, vào "Độc giả và thẻ", mở "Danh sách thẻ" và bấm "Cấp thẻ". Đầu tiên nhập mã trường `SV99`, loại Sinh viên, họ tên `Lý Văn Nghỉ`. Hệ thống không cho cấp vì bạn này không còn học ở trường.

Thử lại với `SV01`, loại Sinh viên, họ tên `Nguyễn Văn An` thì cũng không được, do bạn này đã có thẻ rồi.

Khi cấp thẻ cho người mới, `TheService` tạo độc giả bằng Factory Method: lớp cha là `DocGiaCreator`, hai lớp con `SinhVienCreator` và `GiangVienCreator` tạo ra đúng loại độc giả. Thông tin sinh viên của trường được lấy qua interface `IDonViTruongGateway`, hiện tại đang dùng dữ liệu giả lập.

### Bước 3. Cấp lại thẻ bị mất

SV08 báo mất thẻ. Vẫn ở "Danh sách thẻ", chọn THE0011, bấm "Cấp lại thẻ" và ghi lý do `Mất thẻ`. Thẻ cũ chuyển sang "Đã thay thế", bạn này được cấp thẻ mới THE0014 với ngày hết hạn giống thẻ cũ.

### Bước 4. Gia hạn và khôi phục thẻ

Chọn THE0004 (sắp hết hạn) rồi bấm "Gia hạn thẻ", thẻ được thêm 6 tháng. Chọn sang THE0005 thì nút này bị mờ, vì chỉ được gia hạn trong 30 ngày cuối.

THE0003 đã hết hạn từ trước nên phải dùng "Khôi phục thẻ". Thẻ dùng được tiếp 6 tháng kể từ hôm khôi phục.

## Đăng ký chờ sách

### Bước 5. Đăng ký chờ rồi hủy

Đăng nhập `sv01`, vào "Tìm sách", chọn "Tìm từng cuốn" và tìm `C101`. Cuốn này đang ở trên kệ, đến mượn luôn được nên nút "Đăng ký chờ" bị mờ.

Tìm tiếp `C126`, cuốn này SV10 đang mượn nên đăng ký chờ được. Bấm đăng ký thêm lần nữa thì hệ thống báo lỗi, vì mỗi người chỉ được chờ một cuốn.

Sau đó quay về trang "Của tôi", mở tab "Đang chờ", chọn C126 và bấm "Hủy đăng ký đã chọn".

### Bước 6. Gia hạn sách đang có người chờ

Đăng nhập `sv02`. Ở trang "Của tôi", chọn C117 rồi bấm "Gia hạn sách đã chọn". Hệ thống không cho gia hạn vì SV07 đang chờ cuốn này.

### Bước 7. Trả sách, giữ sách cho người chờ

Đăng nhập `thuthu`, vào "Quầy lưu thông", mở tab "Trả sách", nhập `C117` và bấm "Nhận trả". Vì có SV07 đang chờ nên cuốn sách được giữ lại cho bạn ấy. Vào "Báo cáo và thông báo", mở "Hộp thông báo" và tìm `C117` sẽ thấy thông báo đã gửi cho SV07.

Quay lại quầy, mở hồ sơ `SV01` và thử cho mượn C117: ở tab "Mượn sách", nhập mã cuốn, nhấn Enter rồi bấm "Lập phiếu mượn". SV01 không mượn được. Bấm "Kết thúc lượt", mở hồ sơ `SV07` và làm tương tự thì được.

Phần thông báo này dùng Observer. Trả sách xong, `ThuVienEventPublisher` phát sự kiện, `ThongBaoObserver` nhận được thì tạo thông báo, còn `NhatKyObserver` ghi nhật ký. Muốn gửi thêm email thì viết thêm một observer rồi đăng ký vào.

## Nhập sách, mượn sách, thu tiền

### Bước 8. Nhập sách mới, thử mượn khi chưa đủ điều kiện

Vào "Sách và kho", mở "Đầu sách", bấm "Thêm đầu sách" và nhập:

| Ô nhập | Giá trị |
|---|---|
| Mã đầu sách | DS71 |
| Tên sách | Đồ án II [MI3390] – Tài liệu học tập mẫu |
| Phiên bản | 2 |
| Ngôn ngữ | Tiếng Việt |
| Tác giả | TGDEMO |
| Thể loại | K70-06 |
| Nhà xuất bản | NXB02 |
| Giá bìa | 110.000 |

Mở "Cuốn sách", bấm "Nhập cuốn" để thêm cuốn `C900` thuộc DS71, tình trạng Tốt, để ở kệ KE01. Ô giá bìa bỏ trống, chương trình sẽ lấy giá của đầu sách. Nhập xong thì chọn C900, bấm "Chuyển kệ" và chuyển sang KE03.

Bây giờ quay lại "Quầy lưu thông", mở hồ sơ `SV05` và thử cho mượn `C104`. Bạn này còn nợ 30.000đ nên không mượn được. Bấm "Kết thúc lượt", mở hồ sơ `SV01`, nhập ba cuốn `C101`, `C103`, `C104` rồi lập phiếu. SV01 đang giữ một cuốn, thêm ba cuốn nữa là bốn, quá số cho phép.

Giới hạn mượn của mỗi loại độc giả nằm ở hàm `GioiHanCuon()` và `SoNgayMuon()`. `SinhVien` và `GiangVien` kế thừa `DocGia` và viết lại hai hàm này, nên lúc kiểm tra chỉ cần gọi hàm từ `DocGia` (tính đa hình).

### Bước 9. Mượn sách

Trong danh sách của SV01 vừa rồi, chọn C104, bấm "Bỏ cuốn đã chọn" rồi lập phiếu lại. Lần này SV01 mượn được C101 và C103, chương trình hiện biên nhận có ghi hạn trả.

Phiếu mượn và trạng thái hai cuốn sách được lưu chung trong một giao dịch, nếu giữa chừng bị lỗi thì không lưu gì cả.

### Bước 10. Gia hạn sách

Đăng nhập `sv01`, chọn C03 ở trang "Của tôi", chọn "Thêm 7 ngày" và bấm "Gia hạn sách đã chọn". Hạn trả lùi thêm 7 ngày mở cửa. Chọn lại C03 thì nút gia hạn đã mờ, do mỗi lần mượn chỉ gia hạn được một lần.

### Bước 11. Thu tiền phạt trả trễ

Đăng nhập `thuthu`, vào quầy, mở hồ sơ `SV03` và mở tab "Thu tiền". SV03 trả trễ 24 ngày mở cửa, mỗi ngày 5.000đ nên bị phạt 120.000đ.

Sửa số thu thành `100000` rồi bấm "Xác nhận thu các khoản đã tích". Hệ thống không nhận vì thu thiếu. Sửa lại `120000` và thu lần nữa thì có phiếu thu. Hết nợ rồi nên SV03 mượn được sách ngay, có thể thử luôn với cuốn `C104`.

Cách tính tiền phạt viết theo Strategy. Interface là `IChinhSachPhat`, lớp đang dùng là `PhatTheoNgay`. Nếu thư viện đổi cách tính phạt thì viết lớp khác thay cho `PhatTheoNgay`, không phải sửa code trả sách.

### Bước 12. Thu tiền chuyển khoản

SV04 nộp 85.000đ bằng chuyển khoản. Vào "Độc giả và thẻ", mở "Hồ sơ một độc giả", bấm "Chọn độc giả" và chọn DG0007. Ở tab "Khoản thu", chọn khoản 85.000đ, bấm "Ghi chờ đối soát" và nhập bằng chứng `Chuyển khoản, mã GD 123456`.

Thủ thư chỉ ghi nhận được đến đây. Đăng nhập `quanly`, mở lại khoản này, bấm "Đối soát" và nhập căn cứ `Đã đối chiếu sao kê` thì khoản nợ mới được tính là đã thu.

## Sách hỏng, sách mất

### Bước 13. Đền sách hư nhẹ

Đăng nhập `thuthu`, vào "Sự cố và bồi thường", mở "Danh sách sự cố". Chọn dòng C111, bấm "Chốt bồi thường" và nhập căn cứ `Biên bản trả sách hư nhẹ`. Sách có giá bìa 95.000đ nên SV08 phải đền một nửa là 47.500đ.

Chỗ định giá sách cũng dùng Strategy, với interface `IChinhSachDinhGia`. Sách có giá bìa thì tính theo `DinhGiaTheoGiaBia`, sách không có giá bìa thì dùng `DinhGiaThuVien`, tức là lấy giá do quản lý duyệt.

### Bước 14. Sửa xong, đưa sách về kệ

Vào "Sách và kho", mở "Cuốn sách", tìm `C111`, bấm "Hoàn tất sửa chữa" và chọn tình trạng Tốt. Cuốn này lại cho mượn được.

### Bước 15. Làm mất sách

SV09 đã báo mất cuốn C114. Trong "Danh sách sự cố", chọn C114 và bấm thử "Tất toán mất", hệ thống không cho vì chưa thu tiền.

Làm đúng thì bấm "Chốt bồi thường" trước, căn cứ ghi `Biên bản mất sách`, rồi bấm "Chốt phạt mất". SV09 phải đền 95.000đ, nếu đã quá hạn trả thì cộng thêm tiền phạt. Sang "Quầy lưu thông", mở hồ sơ `SV09` và thu hết tiền, sau đó quay lại bấm "Tất toán mất" là xong.

### Bước 16. Trả sách hư nặng

Ở "Quầy lưu thông", mở tab "Trả sách", chọn tình trạng Hư nặng và ghi minh chứng `Ướt nước, bung gáy`. Nhập `C126` rồi bấm "Nhận trả". Cuốn sách chuyển sang đang sửa, chương trình tự lập biên bản sự cố.

### Bước 17. Đền và thanh lý sách hư nặng

Trong "Danh sách sự cố", chọn C126, bấm "Chốt bồi thường", căn cứ `Biên bản trả sách hư nặng`. SV10 phải đền đủ 95.000đ.

Cuốn này không sửa được nữa nên đem thanh lý, nhưng phải có quản lý duyệt. Đăng nhập `quanly`, vào "Sách và kho", mở "Cuốn sách", tìm `C126`, bấm "Duyệt thanh lý" và ghi căn cứ `Không sửa được`. Mã phê duyệt hiện ở thanh trạng thái phía dưới, cần ghi lại.

Đăng nhập lại `thuthu`, tìm C126, bấm "Thanh lý", nhập mã vừa ghi và lý do `Hư nặng`. Sau đó tìm C126 sẽ không còn thấy.

### Bước 18. Đền bằng sách khác

SV06 làm mất C123 và muốn đền bằng một cuốn sách mới. Đăng nhập `quanly`, mở "Danh sách sự cố", chọn C123, bấm "Duyệt bản thay thế", chọn đầu sách DS71 đã thêm ở bước 8, căn cứ `Cùng nội dung, phiên bản mới`. Bước này cũng phải ghi lại mã phê duyệt.

Đăng nhập `thuthu`, chọn C123, bấm "Nhận bản thay thế". Nhập mã phê duyệt, mã cuốn mới `C901`, đầu sách DS71, kệ KE03, tình trạng Tốt. SV06 hết nợ 95.000đ và thư viện có thêm cuốn C901.

## Đóng hồ sơ và thống kê

### Bước 19. Đóng hồ sơ độc giả

Đăng nhập `quanly`, vào "Độc giả và thẻ", mở "Danh sách độc giả". Chọn DG0008 (SV05), bấm "Xác nhận nghĩa vụ", căn cứ `Kiểm tra trước khi đóng hồ sơ`. SV05 vẫn còn nợ nên bị từ chối.

Chọn DG0002 (GV01) và xác nhận tương tự. Người này đã trả hết sách, không nợ gì, nên bấm "Đóng hồ sơ" được, lý do ghi `Chuyển công tác`. Đăng xuất rồi thử đăng nhập `gv01` thì không vào được nữa.

### Bước 20. Tra cứu và thống kê

Đăng nhập `sv01`, vào "Tìm sách", chọn "Tìm theo đầu sách" và tìm `lập trình`. Menu của sinh viên không có mục thống kê.

Đăng nhập `quanly` thì xem được số liệu chung ở "Trang chủ". Vào "Báo cáo và thông báo", mở "Thống kê theo kỳ" để xem số sách đang mượn, sách quá hạn và tiền đã thu trong tháng.

### Bước 21. Mở lại chương trình

Đóng hẳn chương trình rồi mở lại, đăng nhập `thuthu`. Xem "Lượt đang mượn" vẫn thấy SV07 đang mượn C117. Dữ liệu được `JsonDataStore` ghi ra file JSON, kèm một file dự phòng, dùng khi file chính bị lỗi.
