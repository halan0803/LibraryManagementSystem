# Kiến trúc và mẫu thiết kế hệ thống quản lý thư viện

Tài liệu xác định cách tổ chức và phối hợp các thành phần của LibraryManagementSystem, phân quyền, lưu trữ JSON và ba mẫu thiết kế Factory Method, Strategy, Observer.

- [Phân tích yêu cầu](../Analysis/01-phan-tich-yeu-cau.md).
- [Đặc tả Use Case](../Analysis/02-use-case.md).
- [Thiết kế lớp](03-thiet-ke-lop.md): thuộc tính, quan hệ và bảng ánh xạ UC/BR với phương thức.

## 1. Phạm vi và nền tảng

Ứng dụng desktop C# trên .NET 10, giao diện Windows Forms, phát triển bằng VS Code; dữ liệu lưu bằng JSON trên một máy tính. Độc giả, thủ thư và người quản lý đăng nhập theo vai trò. Nguồn nhà trường sử dụng dữ liệu giả lập; thông báo được hiển thị trong ứng dụng.

Các lớp nghiệp vụ dùng chung cho hai phân hệ, không nhân đôi hồ sơ độc giả hoặc cuốn sách.

## 2. Kiến trúc và phạm vi trách nhiệm

| Thành phần | Trách nhiệm | Giới hạn |
| --- | --- | --- |
| `Domain/Entities` | 26 lớp thực thể, gồm lớp trừu tượng DocGia và hai lớp kế thừa | Giữ dữ liệu, bất biến và chuyển trạng thái; không nhập/xuất giao diện. |
| `Domain/ValueObjects` | ViTriKe biểu diễn vị trí theo giá trị | Không có định danh thực thể riêng; không tính vào 26 lớp. |
| `Domain/Services`, `Interfaces`, `Strategies` | Lịch mở cửa, quy tắc mượn và chính sách phạt/định giá | Thực hiện cùng một chính sách cho cả hai phân hệ; không phụ thuộc WinForms. |
| `Domain/Factories` | Tạo đúng loại độc giả | Không tạo trùng hồ sơ hoặc bỏ qua xác minh. |
| `Application/Services` | 11 service điều phối Use Case và `BoDieuPhoi` dùng chung để mở giao dịch, kiểm tra quyền, chống yêu cầu lặp | Không chứa thao tác điều khiển giao diện; không nhân đôi mô hình thực thể. |
| `Application/Interfaces` | Hợp đồng lưu trữ, giao dịch, kho sách, trường, nhật ký, thông báo và đồng hồ | Tách nghiệp vụ khỏi cách lưu JSON và cách kết nối cụ thể. |
| `Application/Events`, `Observers` | Phát sự kiện để ghi nhật ký, tạo/gửi thông báo | Quyền nhận và dữ liệu nghiệp vụ được chốt trước; observer xử lý thông báo và nhật ký từ sự kiện đã lưu. |
| `Infrastructure` | Cấu hình `appsettings.json`, đồng hồ hệ thống, nguồn trường giả lập, nhật ký, thông báo và hiện thực lưu trữ JSON | Thực thi hợp đồng; không tự quyết định hạn mức hoặc tỷ lệ bồi thường. |
| `Presentation/WinForms` | Project riêng `LibraryManagementSystem.WinForms.csproj` tham chiếu project gốc. Các Form WinForms nhận dữ liệu, hiển thị kết quả, gọi service | Không trực tiếp tính phạt, quyết định quyền hay sửa trạng thái thực thể. |
| `Program`, `AppBootstrapper`, `KhoiTaoDemo`, `NghiepVuMuon` | `AppBootstrapper` nạp cấu hình và đồng hồ; `KhoiTaoDemo` tạo nguồn trường giả lập, tạo `NghiepVuMuon` và dữ liệu mẫu khi kho còn trống; `NghiepVuMuon` tạo kho JSON, service và observer. `Presentation/WinForms/Program.cs` mở giao diện WinForms; `Program.cs` ở thư mục gốc là bản Console, chạy kiểm thử khi có tham số `--test` | Không dồn toàn bộ nghiệp vụ vào Main. |

### 2.1. Hai phân hệ

| Phân hệ | Use Case | Phụ trách chính |
| --- | --- | --- |
| PH-A — Độc giả, danh mục và hàng chờ | UC01, UC02, UC06, UC07, UC10, UC11 | Trần Thị Hà Lan |
| PH-B — Lưu thông, sự cố và thống kê | UC03, UC04, UC05, UC08, UC09, UC12 | Hoàng Văn Quân |

Các lớp thực thể được định nghĩa một lần và dùng chung qua các service. PH-B gọi hàng chờ của PH-A qua interface `IHangChoLienPhanHe` do `HangChoService` hiện thực: `MuonTraService` gọi `XetLaiNguoiHai`, `SuCoService` gọi `TamDungTrongGiaoDich` và `ChuyenBanTrongGiaoDich`.

### 2.2. Chiều phụ thuộc

```mermaid
flowchart TD
    P["Presentation: Form WinForms"] --> A["Application: service và hợp đồng"]
    A --> D["Domain: thực thể và quy tắc"]
    I["Infrastructure: JSON và nguồn ngoài"] --> A
    I --> D
    M["Program, AppBootstrapper, KhoiTaoDemo, NghiepVuMuon: khởi tạo và kết nối"] --> P
    M --> I
    M --> A
```

Mũi tên biểu diễn phụ thuộc mã nguồn. Application sử dụng các interface đã định nghĩa; đối tượng hiện thực được `NghiepVuMuon` tạo và truyền vào lúc khởi tạo. Vì vậy Application gọi được nơi lưu JSON mà không phụ thuộc tên lớp lưu JSON cụ thể.

- Domain không gọi WinForms, MessageBox, Console hoặc đọc/ghi file JSON.
- `QuyTacMuon` nhận thực thể và dữ liệu đã được service truy vấn, không phụ thuộc IRepository của tầng Application. `LichMoCua` nhận cấu hình đã được nạp, không tự gọi ConfigurationLoader.
- Application điều phối giao dịch, kiểm tra quyền và dữ liệu nhiều đối tượng; quy tắc của một đối tượng được thực thi trong phương thức của đối tượng đó.
- Infrastructure hiện thực lưu trữ, kênh thông báo, nguồn trường và nhật ký; không tự quyết định hạn mức hoặc mức bồi thường.
- Presentation chỉ nhận/hiển thị dữ liệu và gọi service; không tự thay trạng thái, cộng hạn hoặc tính phạt.
- `NghiepVuMuon` tạo một bộ thành phần dùng chung cho phiên chạy và truyền phụ thuộc qua constructor; dự án không dùng framework DI.

## 3. Phối hợp xử lý nghiệp vụ

### 3.1. Quy trình chung của một lệnh

1. Form nhận dữ liệu, kiểm tra định dạng và chuyển lệnh cùng mã yêu cầu vào service.
2. Service lấy tài khoản từ phiên đã xác thực; kiểm tra quyền chức năng và quyền trên đối tượng.
3. Kiểm tra mã yêu cầu đã xử lý, đọc dữ liệu hiện tại và kiểm tra lại điều kiện nghiệp vụ.
4. Gọi phương thức thực thể và chính sách cần thiết; thay đổi dữ liệu trong phạm vi giao dịch nhất quán.
5. Lưu đối tượng, liên kết, kết quả yêu cầu và sự kiện/nhật ký bắt buộc. Chỉ thông báo thành công khi lưu được xác nhận.
6. Phát các sự kiện đã lưu cho observer; lỗi gửi thông báo không làm mất giao dịch thành công.
7. Form hiển thị kết quả hoặc lý do bị từ chối; không hiển thị lỗi như danh sách rỗng thành công.

Service không tin mã vai trò do người dùng nhập. Độc giả tự thao tác phải là chủ hồ sơ/dòng mượn/đăng ký. Hạn mức, quyền nhận và công nợ được kiểm tra lại trong cùng phạm vi bảo vệ giao dịch, không chỉ tại lúc mở màn hình. Các bước 2–6 được gom vào `BoDieuPhoi.Lenh`; service chỉ truyền hàm kiểm tra quyền và phần xử lý nghiệp vụ, không tự mở hay commit giao dịch.

### 3.2. Mượn nhiều cuốn — UC03

`MuonTraService` lấy độc giả, thẻ, công nợ, nghĩa vụ trên mọi phiếu và trạng thái từng cuốn. `QuyTacMuon.KiemTraMuon` kiểm tra toàn bộ yêu cầu. `DocGia.GioiHanCuon()` xác định 3/5 cuốn; `DocGia.SoNgayMuon()` và `ILichMoCua.CongNgayMoCua()` xác định hạn 14/30 ngày mở cửa.

Nếu một cuốn không hợp lệ, từ chối cả danh sách; chưa lập phiếu cho phần còn lại. Khi hợp lệ, tạo PhieuMuon/ChiTietMuon, gọi `KhoSachService.DanhDauMuon` (bên trong gọi `CuonSach.DanhDauMuon`) và cập nhật lượt giữ chỗ liên quan trong một giao dịch. Thủ thư giao sách sau khi lưu thành công. Nếu người thứ nhất nhận từ giữ chỗ, HangChoService kiểm tra lại người thứ hai theo dòng mượn mới; không cấp quyền nhận cuốn đang cho mượn.

### 3.3. Trả sách và thu tiền — UC05

`MuonTraService.TraTungCuon` ghi ngày nhận thật, tình trạng và ngày chốt phạt. `LichMoCua` đếm ngày mở cửa quá hạn, `IChinhSachPhat` tính số tiền. Nếu sách hỏng, `TraTungCuon` lập ngay `BienBanSuCo` loại hỏng, sau đó `SuCoService.ChotBoiThuong` chốt bồi thường. Nếu dòng đang có biên bản mất, việc nhận trả ghi nhận tìm lại (`BienBanSuCo.GhiTimLai`). `ThanhToanService` ghi tiền thực nhận và phân bổ vào các khoản riêng.

Theo Q01, nếu đã nhận sách mà chưa thu được tiền, vẫn giữ ngày nhận thật và công nợ; không tăng phạt sau ngày nhận. Lần nộp tiền sau không tạo thêm lần trả. Cuốn dùng được phải qua HangChoService xét ưu tiên trước khi giao tiếp; khoản nợ của người cũ không làm cuốn vẫn thuộc quyền giữ của họ.

### 3.4. Hàng chờ — UC06 và UC07

HangChoService tạo/hủy đăng ký, bảo đảm mỗi độc giả chỉ một đăng ký hiệu lực toàn thư viện. Khi cuốn có thể giao, chọn tối đa hai người theo thứ tự; mốc thẻ 21/37 ngày lấy từ loại người mượn của dòng nguồn. Chỉ một lượt được kích hoạt, kết thúc lúc 17:00 ngày mở cửa thứ hai sau ngày cấp quyền.

Người thứ hai được kiểm tra lại và có thời hạn riêng khi chuyển quyền. Sau hai lượt không giao được, kết thúc đợt và không lập ngay đợt mới để kéo người thứ ba vào cùng lần sẵn sàng. Tạm dừng do hỏng thì ngừng quyền nhận và thông báo toàn hàng; chuyển bản thay thế chỉ cho đăng ký hiệu lực đã đồng ý tiếp tục.

### 3.5. Mất/hỏng, bồi thường và bản thay thế — UC08, UC09

`SuCoService.BaoMat` lập biên bản mất; biên bản hỏng được lập khi nhận trả (mục 3.3). SuCoService dùng chính sách định giá và phê duyệt cần thiết để chốt giá/tỷ lệ. Phạt quá hạn và bồi thường có KhoanThu riêng. ThanhToanService xác nhận tiền; bản thay thế đi qua phê duyệt và BienNhanThayThe, không được ghi như tiền thực thu.

Q02 chỉ tất toán mất khi đủ bồi thường và phạt đến ngày tất toán; phần phạt đã thu được khấu trừ. Tìm lại trước tất toán đi qua UC05 và đối soát chứng từ theo mục 8.1 tài liệu yêu cầu; tìm lại sau tất toán giữ lịch sử cuốn cũ thuộc người đọc. Không thu cả đủ tiền sách lẫn bản thay thế cho cùng nghĩa vụ.

### 3.6. Đóng hồ sơ — UC10

HoSoService đối soát sách, sự cố và khoản thu của cả hai phân hệ. Chỉ xác nhận/đóng khi đủ điều kiện; dùng TaiKhoanService vô hiệu hóa tài khoản và kết thúc quyền sử dụng. Người bị buộc rời trường được dừng quyền mới ngay nhưng giữ hạn trả và nghĩa vụ. Q04 không triển khai xóa/ẩn danh hồ sơ trong phiên bản bài tập.

## 4. Hợp đồng giữa các thành phần

| Thành phần trong khung | Hợp đồng/trách nhiệm |
| --- | --- |
| `ILichMoCua`, `LichMoCua` | LaNgayMoCua, NgayMoTiep, CongNgayMoCua, DemNgayMoCua, HanNhanSauHaiNgay; nhận ngày nghỉ và giờ đóng cửa cấu hình. |
| `QuyTacMuon` | KiemTraMuon, KiemTraGiaHan, KiemTraUngVien; tổng hợp thẻ, quyền, nợ, hạn mức, cuốn và hàng chờ. |
| `IChinhSachPhat`, `PhatTheoNgay` | TinhPhat(soNgay: int): decimal; đơn giá nhận qua constructor từ `DonGiaPhat` (5.000 đồng/ngày mở cửa), không trần; số ngày âm tính là 0. |
| `IChinhSachDinhGia`, `DinhGiaTheoGiaBia`, `DinhGiaThuVien` | GiaTriSach(cuon: CuonSach): decimal; ưu tiên giá bìa, thiếu thì dùng định giá có duyệt; thiếu cả hai thì không tự đặt giá. |
| `DocGiaCreator`, `SinhVienCreator`, `GiangVienCreator` | Factory Method tạo đúng lớp SinhVien/GiangVien từ thông tin hợp lệ; lớp creator cơ sở định nghĩa phương thức tạo trừu tượng. |
| `IRepository<T>` | LayTheoMa, LayTatCa, Luu, CapNhat; hỗ trợ truy vấn và lưu thực thể, không xóa lịch sử tùy tiện. |
| `ITransactionManager` | DangGiaoDich, BatDau, Kho<T>(), Commit, Rollback; bao trùm thay đổi cần nhất quán. Lưu JSON phải có cơ chế ghi nguyên tử/khôi phục phù hợp, không coi một loạt ghi file rời là giao dịch thành công. |
| `IQuanLyKhoSach`, `KhoSachService` | TimCuon(phien, maCuon), DanhDauMuon(phien, maCuon, maDocGia, phienBan), DanhDauTra(phien, maCuon, maDong, tinhTrang, phienBan); phối hợp trạng thái cuốn, hai hàm cập nhật chỉ chạy trong giao dịch đang mở. |
| `IHangChoLienPhanHe`, `HangChoService` | XetLaiNguoiHai(phien, maCuon, maDocGia, maDongMoi), TamDungTrongGiaoDich(phien, maCuon, lyDo), ChuyenBanTrongGiaoDich(phien, maCuonCu, maCuonMoi, maSuCo): string; hai hàm TrongGiaoDich chạy trong giao dịch do bên gọi mở, không tự commit. |
| `IDonViTruongGateway`, `DonViTruongGiaLap` | DuDoiTuong, TinhTrang; dữ liệu giả lập ghi rõ là dữ liệu bài tập. |
| `IKenhThongBao`, `ThongBaoTrongHeThong` | Gui(thongBao); lưu/gửi thông báo trong ứng dụng, chưa gửi email/SMS thật. |
| `INhatKyService`, `NhatKyService` | Ghi(nhatKy); lưu người/thời điểm/đối tượng/căn cứ, không lưu mật khẩu. |
| `IThuVienObserver`, `ThuVienEventPublisher`, `SuKienThuVien`, hai Observer | Observer: DangKy, HuyDangKy, Phat, XuLyTonDong; mỗi observer có Ten và CapNhat(suKien). NhatKyObserver ghi dấu vết, ThongBaoObserver xử lý thông báo. |
| `CauHinhThuVien`, `ConfigurationLoader` | Nạp `appsettings.json`: ngày nghỉ đặc biệt, giờ đóng cửa, đơn giá phạt và đường dẫn dữ liệu tương đối; `KiemTra()` từ chối cấu hình sai trước khi chạy. |
| `IDongHo`, `DongHoHeThong` | BayGio, HomNay; nguồn thời gian chung theo giờ Việt Nam, kiểm thử thay bằng đồng hồ cố định. |
| `BoDieuPhoi` | Lenh (lệnh ghi), Doc (chỉ đọc); mở giao dịch, kiểm tra quyền, chống yêu cầu lặp, ghi sự kiện/nhật ký, commit rồi gọi xử lý sự kiện. |


`ITransactionManager` được service mở qua `BoDieuPhoi.Lenh` hoặc `BoDieuPhoi.Doc`; không mở giao dịch lồng. Các thao tác phụ thuộc cùng nhận phạm vi giao dịch đang mở; không tự commit riêng giữa một Use Case. `IRepository<T>.Luu/CapNhat` thay đổi bản dữ liệu của giao dịch, chỉ Commit mới công bố kết quả bền vững.

`ILichMoCua.CongNgayMoCua(ngayBatDau: DateOnly, soNgay: int): DateOnly` bỏ ngày bắt đầu, Chủ nhật và ngày nghỉ. `DemNgayMoCua(tuNgay: DateOnly, denNgay: DateOnly): int` đếm các ngày mở cửa sau tuNgay đến hết denNgay, trả 0 nếu denNgay không sau tuNgay. `HanNhanSauHaiNgay(lucCap: DateTimeOffset): DateTimeOffset` quy về ngày Việt Nam rồi chốt giờ đóng cửa của ngày mở cửa thứ hai sau đó.

Không dùng riêng trạng thái thẻ để thay thế kiểm tra ngày thực tế: thẻ có trạng thái hiện hành vẫn có thể đã hết hạn. Việc thay đổi lịch không tự sửa hạn đã giao; phép tính phạt dùng ngày mở cửa thực tế đã được xác nhận theo Q03.

### Cách các thành phần phối hợp trong một giao dịch

**Tạo hồ sơ độc giả.** Khi nhà trường đã xác nhận loại độc giả, Factory chọn lớp tương ứng và gọi `SinhVien(string maDocGia, string maTruong, string hoTen)` hoặc `GiangVien(string maDocGia, string maTruong, string hoTen)`. Factory trả kết quả về cho dịch vụ cấp thẻ qua kiểu cơ sở `DocGia`. Nhờ đó, hai loại độc giả dùng chung quy trình cấp thẻ nhưng vẫn có hạn mức và thời hạn mượn riêng.

**Tra cứu và cập nhật cuốn sách.** Phương thức `CuonSach? TimCuon(PhienLamViec phien, string maCuon)` trả về `null` khi kho không có mã cuốn cần tìm. Khi lập phiếu mượn hoặc nhận trả, `MuonTraService` cần xác định đúng cuốn để tiếp tục. Nếu không có cuốn, dịch vụ báo lỗi `KHONG_TIM_THAY` để thủ thư kiểm tra lại mã cuốn.

Kho sách dùng `void DanhDauMuon(PhienLamViec phien, string maCuon, string maDocGia, long phienBan)` khi giao sách và `void DanhDauTra(PhienLamViec phien, string maCuon, string maDong, TinhTrangSach tinhTrang, long phienBan)` khi nhận lại. Tham số `phienBan` là `PhienBanDuLieu` của cuốn sách tại thời điểm thủ thư chọn cuốn. Hai hàm này chỉ chạy trong giao dịch đang mở của `MuonTraService`. Trước khi ghi, kho đối chiếu phiên bản với dữ liệu hiện tại; nếu dữ liệu đã thay đổi, kho báo lỗi `DU_LIEU_CU`. Nếu cuốn còn dòng mượn chưa kết thúc, kho báo lỗi `DANG_MUON`; nếu cuốn đang giữ cho độc giả khác hoặc lượt giữ đã hết hạn, báo `QUYEN_NHAN`; nếu cuốn không ở trạng thái có thể giao, `CuonSach.DanhDauMuon` báo `KHONG_SAN_SANG`. Các mã lỗi được lưu trong `NghiepVuException.MaLoi` để giao diện hiển thị đúng nguyên nhân.

**Tính phạt và bồi thường.** Khi nhận trả, hệ thống đếm số ngày mở cửa quá hạn rồi gọi `decimal TinhPhat(int soNgay)` để tính tiền phạt. Khi xử lý sách mất hoặc hỏng, `decimal GiaTriSach(CuonSach cuon)` xác định giá trị cuốn sách làm căn cứ bồi thường. Hệ thống ưu tiên giá bìa. Nếu thiếu giá bìa, thư viện dùng giá định lại có phê duyệt và lưu mã phê duyệt để đối chiếu. Sự cố còn thiếu căn cứ giá vẫn ở trạng thái `ChoXuLy` cho đến khi quản lý duyệt giá (`SuCoService.DuyetDinhGia`).

**Lưu phiếu và phát sự kiện.** `MuonTraService` lưu phiếu mượn, các dòng mượn, trạng thái từng cuốn và lượt giữ chỗ liên quan trong cùng một giao dịch. Nếu một cuốn không đủ điều kiện giao, dịch vụ hủy toàn bộ yêu cầu. Chẳng hạn, khi hai thủ thư cùng chọn một cuốn đang sẵn sàng, chỉ yêu cầu lưu thành công trước mới lập được phiếu. Thủ thư còn lại phải tải lại trạng thái cuốn trước khi thử lại (UC03-E05).

Sau khi giao dịch được lưu thành công, hệ thống phát sự kiện gồm mã sự kiện, thao tác, thời điểm và mã đối tượng liên quan. Các Observer gọi `IKenhThongBao.Gui(ThongBao)` để gửi thông báo và `INhatKyService.Ghi(NhatKyThaoTac)` để ghi nhật ký. Nếu gửi thông báo thất bại, lần gửi lại dùng cùng mã sự kiện để tránh tạo thông báo trùng. Các trạng thái cần lưu khi nhận trả, báo mất và giao sách giữ chỗ được mô tả tại mục 4.2 của [tài liệu thiết kế lớp](03-thiet-ke-lop.md).

## 5. Giao diện và phân quyền

| Nhóm màn hình WinForms | Service được gọi | Người được thao tác |
| --- | --- | --- |
| Đăng nhập | TaiKhoanService | Người có tài khoản hợp lệ. |
| Thẻ và hồ sơ | TheService, HoSoService | Thủ thư xử lý thẻ; quản lý xác nhận/đóng/dừng quyền theo thẩm quyền. |
| Danh mục | SachService, SuCoService | Thủ thư cập nhật danh mục; quản lý duyệt định giá và thanh lý (`SuCoService.DuyetDinhGia`, `DuyetThanhLy`). |
| Mượn, trả và gia hạn | MuonTraService, GiaHanService | Thủ thư giao/nhận; độc giả chỉ tự gia hạn dòng của mình. |
| Hàng chờ | HangChoService | Độc giả quản lý đăng ký của mình; thủ thư xử lý trong quyền. |
| Sự cố, thay thế và thanh toán | SuCoService, ThanhToanService | Thủ thư ghi nhận/thu; quản lý phê duyệt phần được yêu cầu. |
| Tra cứu và thống kê | TraCuuThongKeService | Độc giả xem dữ liệu của mình/danh mục; nhân viên có quyền xem báo cáo tổng hợp. |

Mỗi service kiểm tra quyền khi thực thi, kể cả khi được gọi trực tiếp trong kiểm thử. Tài khoản quản lý không tự được bỏ qua quy tắc. Tác vụ nội bộ nhắc quá hạn/hết lượt phải có ngữ cảnh hệ thống hợp lệ; vẫn áp dụng cùng chính sách với thao tác thủ công. Giao diện không truy cập repository để cập nhật trực tiếp.

### 5.1. Phạm vi màn hình

| Nhóm giao diện | Dữ liệu hiển thị/nhập chính | Hành động cần kiểm soát |
| --- | --- | --- |
| Thẻ và hồ sơ | Mã trường, loại độc giả, hiệu lực thẻ, nghĩa vụ | Phân biệt cấp lại với khôi phục; đóng hồ sơ phải qua đối soát. |
| Danh mục | Đầu sách, từng cuốn, tác giả, thể loại, NXB, kệ và giá có căn cứ | Không cung cấp nút sửa trạng thái để biến sách đang mượn thành sẵn sàng. |
| Mượn/trả | Danh sách cuốn, tình trạng giao/nhận, hạn trả, khoản phát sinh | Hiển thị kết quả cho từng cuốn; phân biệt nhận trả với thanh toán. |
| Hàng chờ | Thứ tự, đợt, người có quyền hiện tại và hạn nhận | Đăng ký chưa phải quyền nhận; độc giả không tự chọn vị trí trong hàng. |
| Sự cố và thanh toán | Minh chứng, giá/tỷ lệ, phê duyệt, khoản phải thu, chứng từ | Tách khoản phạt/bồi thường và bản thay thế; không báo đã thu khi chưa nhận tiền. |
| Tra cứu/thống kê | Bộ lọc, khả dụng, nghĩa vụ cá nhân hoặc báo cáo theo quyền | Phân biệt số dự kiến, phải thu và thực thu; giới hạn thông tin của độc giả. |

Các hàng trên là nhóm chức năng, không bắt buộc mỗi hàng tương ứng một Form. Các Form đặt trong Presentation và gọi service theo bảng UC của file 03. Ẩn nút theo vai trò giúp sử dụng thuận tiện; kiểm tra quyền tại service mới quyết định thao tác được thực hiện.

## 6. Mẫu thiết kế

### 6.1. Factory Method — tạo độc giả

**Phụ trách:** Trần Thị Hà Lan (PH-A: cấp thẻ UC01, `TheService.CapThe`).

**Mục đích:** tạo đúng đối tượng SinhVien/GiangVien qua hợp đồng chung, giữ luồng cấp thẻ không phụ thuộc chi tiết khởi tạo từng loại.

| Vai trò | Lớp/phương thức |
| --- | --- |
| Product | DocGia: lớp trừu tượng với SoNgayMuon và GioiHanCuon. |
| Concrete Product | SinhVien, GiangVien. |
| Creator | DocGiaCreator: khai báo phương thức trừu tượng TaoDocGia(maDocGia: string, maTruong: string, hoTen: string): DocGia. |
| Concrete Creator | SinhVienCreator và GiangVienCreator ghi đè TaoDocGia, trả đúng lớp cụ thể. |
| Nơi sử dụng | TheService.CapThe sau xác minh tư cách và kiểm tra hồ sơ đã tồn tại. |

TheService chọn creator theo loại đã được nguồn trường xác minh. Nếu hồ sơ đã có thì dùng lại, không gọi factory để tạo hồ sơ trùng. Cấp lại thẻ không tạo lại độc giả. Factory kiểm tra dữ liệu khởi tạo; kiểm tra trùng toàn hệ thống và tư cách hiện tại vẫn do service đảm nhiệm.

Đây là Factory Method nhờ có lớp creator cơ sở và phương thức được ghi đè; không thay toàn bộ cấu trúc bằng một hàm static chỉ chứa switch. Chi phí là có thêm ba lớp creator, đổi lại tách được cách tạo từng loại độc giả.

**Kiểm chứng:** dùng SinhVienCreator và GiangVienCreator qua biến kiểu DocGiaCreator; kết quả có chính sách tương ứng 3/14 và 5/30. Ca cấp lại giữ nguyên mã độc giả và công nợ.

### 6.2. Strategy — tính phạt và xác định giá

**Phụ trách:** Hoàng Văn Quân (PH-B: tính phạt khi trả sách UC05, định giá bồi thường UC08).

| Nhóm | Hợp đồng | Hiện thực | Nơi sử dụng |
| --- | --- | --- | --- |
| Phạt quá hạn | IChinhSachPhat.TinhPhat(soNgay: int): decimal | PhatTheoNgay | MuonTraService khi nhận trả, SuCoService khi tính nghĩa vụ mất, ThanhToanService khi chốt lại khoản phạt, TraCuuThongKeService khi liệt kê dòng quá hạn. |
| Định giá | IChinhSachDinhGia.GiaTriSach(cuon: CuonSach): decimal | DinhGiaTheoGiaBia, DinhGiaThuVien | SuCoService.ChotBoiThuong. |

PhatTheoNgay nhận đơn giá qua constructor; `NghiepVuMuon` truyền `DonGiaPhat` trong `appsettings.json` (5.000 đồng), không trần. Số ngày mở cửa được ILichMoCua tính trước khi truyền vào. Chính sách không tự lấy ngày hệ thống hoặc quyết định ngày tất toán. Số ngày âm được tính như 0.

DinhGiaTheoGiaBia trả giá bìa có căn cứ. Khi thiếu giá bìa, service chọn DinhGiaThuVien và kiểm tra phê duyệt đúng cuốn; chính sách này trả giá định lại hợp lệ. Thiếu cả hai nguồn thì giữ sự cố chờ xử lý, không dùng 0 làm giá mặc định. Sau khi lấy giá, SuCoService áp dụng tỷ lệ 0%, 50% hoặc 100% và lưu giá/tỷ lệ vào sự cố; đổi giá danh mục không đổi số đã chốt.

`IChinhSachPhat` được truyền vào service qua constructor; một đối tượng `PhatTheoNgay` tạo trong `NghiepVuMuon` được dùng chung. `IChinhSachDinhGia` được `SuCoService.ChotBoiThuong` chọn lúc chạy: cuốn có giá bìa dùng `DinhGiaTheoGiaBia`, không có thì dùng `DinhGiaThuVien`; phần tính tiền phía sau chỉ gọi qua interface. Thay hiện thực không đổi luồng gọi. IChinhSachPhat hiện có một hiện thực; nhóm định giá có hai hiện thực để chứng minh khả năng thay đổi hành vi qua cùng interface.

**Kiểm chứng:** 2 ngày mở cửa quá hạn cho kết quả 10.000 đồng; không quá hạn là 0. Cuốn có giá bìa 100.000 dùng giá bìa; cuốn thiếu giá bìa có định giá được duyệt 120.000 dùng giá định lại. Hư nhẹ tương ứng 50.000/60.000; thiếu căn cứ giá bị từ chối chốt.

### 6.3. Observer — nhật ký và thông báo

**Phụ trách:** Trần Thị Hà Lan (PH-A: thông báo quyền nhận, hết lượt của hàng chờ). Dùng chung cho cả hai phân hệ: mọi lệnh ghi nhật ký qua `NhatKyObserver`; nhắc quá hạn của PH-B cũng do `ThongBaoObserver` gửi.

| Vai trò | Thành phần |
| --- | --- |
| Subject | ThuVienEventPublisher, cung cấp DangKy(observer), HuyDangKy(observer), Phat(suKien) và XuLyTonDong() để phát lại các sự kiện đã lưu. |
| Observer | IThuVienObserver: thuộc tính Ten (tên observer) và CapNhat(suKien: SuKienThuVien): void. |
| Concrete Observer | NhatKyObserver, ThongBaoObserver. |
| Dữ liệu sự kiện | SuKienThuVien: MaSuKien, LoaiSuKien, MaDoiTuong, MaDocGia nếu có, ThoiDiem, MaTaiKhoanThucHien nếu có, NoiDung và LoaiThongBao nếu sự kiện cần gửi thông báo. |
| Hợp đồng đầu ra | INhatKyService.Ghi và IKenhThongBao.Gui. |

`NghiepVuMuon` đăng ký hai observer vào publisher và gán `BoDieuPhoi.SauCommit = XuLyTonDong`. Sau mỗi lệnh commit thành công, publisher đọc các sự kiện đã lưu và chuyển cho từng observer. ThongBaoObserver chỉ tạo thông báo khi sự kiện có LoaiThongBao và MaDocGia; không phải mọi nhật ký đều phải gửi cho độc giả. Publisher bắt lỗi từng observer để một kênh lỗi không ngăn kênh khác.

Sự kiện và dấu vết bắt buộc được lưu bền vững cùng giao dịch. Trạng thái xử lý được lưu theo cặp mã sự kiện/tên observer (`XuLySuKien`). Nếu lỗi, sự kiện vẫn còn để xử lý lại; observer đã xử lý thành công thì được bỏ qua, và ThongBaoObserver tìm lại thông báo theo bộ mã sự kiện–người nhận–loại thông báo nên không tạo trùng khi khởi động lại. Không dùng observer để quyết định quyền nhận hoặc tính đúng/sai của giao dịch đã commit.

ThongBaoObserver có thêm TaoNhacQuaHan(ngay: DateOnly), GuiLai(phien, maYeuCau, maThongBao) và DanhSach(phien). Thủ thư hoặc quản lý chạy kiểm tra quá hạn (`TaoNhacQuaHan`) và xử lý lượt giữ chỗ hết hạn (`HangChoService.XuLyHetLuot`) từ giao diện. Mỗi dòng quá hạn chỉ được nhắc một lần cho một hạn trả; nếu hôm trước chưa chạy, lần chạy sau vẫn nhắc bù. Việc kiểm tra hạn tại service luôn dùng thời điểm hiện tại, không cho nhận sách bằng lượt đã hết hạn chỉ vì tác vụ chưa chạy.

**Kiểm chứng:** một giao dịch phát sự kiện cho cả hai observer; kênh thông báo lỗi vẫn giữ giao dịch và nhật ký. Chạy lại cùng sự kiện không tạo bản ghi trùng. Hủy đăng ký observer phải làm observer đó ngừng nhận sự kiện mới.

Observer giảm phụ thuộc trực tiếp giữa service nghiệp vụ và xử lý thông báo, nhưng cần theo dõi thứ tự, lỗi và yêu cầu lặp.

### 6.4. Đánh giá hiệu quả

| Mẫu | Lợi ích thấy được trong code | Hạn chế hiện tại |
| --- | --- | --- |
| Factory Method | `TheService.CapThe` chỉ làm việc với `DocGiaCreator` và kiểu `DocGia`; thêm loại độc giả mới chỉ cần một lớp con của `DocGia` và một creator mới. | Việc chọn creator vẫn là `switch` trong `TheService.CapThe`, và lớp con mới phải khai báo thêm `JsonDerivedType` trên `DocGia` để lưu JSON được. |
| Strategy | `PhatTheoNgay` được tạo một lần trong `NghiepVuMuon` và truyền qua constructor cho `MuonTraService`, `ThanhToanService`, `SuCoService`, `TraCuuThongKeService`; đổi cách tính phạt chỉ cần đổi một dòng ở `NghiepVuMuon`. | Chính sách định giá được chọn bằng `new` ngay trong `SuCoService.ChotBoiThuong`, nên thêm cách định giá mới vẫn phải sửa service. |
| Observer | Service không gọi trực tiếp nhật ký hay thông báo; thêm kênh mới chỉ cần một lớp hiện thực `IThuVienObserver` và một lệnh `DangKy` trong `NghiepVuMuon`. Một observer lỗi không làm hỏng giao dịch hay observer khác. | Observer chạy đồng bộ sau commit; sự kiện lỗi phải chờ `XuLyTonDong` ở lần commit sau mới được phát lại. |

## 7. Thiết kế lưu trữ JSON

### 7.1. Cấu trúc dữ liệu lưu

Sử dụng một tệp dữ liệu chính `Data/demo-thu-vien.json` (đường dẫn tương đối với thư mục chứa tệp chạy) chứa ảnh chụp đầy đủ trạng thái; cấu hình ở `appsettings.json` cùng thư mục với tệp chạy. Tệp chính có phiên bản cấu trúc (`PhienBanCauTruc`) và số phiên bản dữ liệu (`PhienBanDuLieu`) để kiểm tra khi nạp.

| Nhóm dữ liệu | Nội dung |
| --- | --- |
| Hồ sơ và danh mục | Độc giả, nhân viên, tài khoản, thẻ, đầu sách, cuốn, tác giả, thể loại, nhà xuất bản, kệ. |
| Lưu thông | Phiếu mượn và các dòng, đăng ký chờ, đợt và lượt giữ chỗ. |
| Sự cố và chứng từ | Sự cố, phê duyệt, khoản thu, phiếu/chi tiết thu, biên nhận thay thế, biên bản thanh lý. |
| Truy vết | Thông báo, nhật ký, yêu cầu đã xử lý và kết quả, sự kiện cùng trạng thái xử lý của từng observer. |

Mỗi thực thể chỉ có một bản lưu chính theo mã; mỗi loại thực thể là một bảng trong tệp. Phần lớn quan hệ lưu bằng mã liên kết (ví dụ `ChiTietMuon.MaPhieu` trỏ tới PhieuMuon). Hai trường hợp lưu lồng: LuotGiuCho nằm trong DotGiuCho và ChiTietThu nằm trong PhieuThu; hai lớp này không có bảng riêng. Không lưu cùng một đối tượng ở cả dạng lồng và dạng bảng. Bản ghi độc giả có trường phân loại `$loai` (SinhVien hoặc GiangVien) để khôi phục đúng lớp con; không tạo thêm bản DocGia trùng định danh. JSON giữ ngày theo định dạng thống nhất và thời điểm có độ lệch múi giờ.

### 7.2. Các lớp hiện thực lưu trữ

| Lớp | Trách nhiệm |
| --- | --- |
| JsonDataStore | Nạp dữ liệu, kiểm tra phiên bản/liên kết, giữ ảnh chụp dùng chung và ghi tệp chính. |
| JsonRepository<T> | Hiện thực IRepository<T> trên tập dữ liệu của giao dịch; dùng hàm lấy mã phù hợp từng thực thể. |
| JsonTransactionManager | Hiện thực ITransactionManager, bảo vệ phạm vi cập nhật và commit/rollback ảnh chụp. |

Cả hai phân hệ dùng cùng data store và transaction manager.

### 7.3. Lưu nhất quán và khôi phục

1. Bắt đầu giao dịch ghi trong vùng khóa chung; đọc lại phiên bản mới nhất và tạo bản làm việc tách khỏi ảnh chụp đã commit.
2. Repository thay đổi bản làm việc. Kiểm tra lại liên kết, mã duy nhất, hạn mức, quyền nhận và tổng tiền trước commit.
3. Ghi toàn bộ ảnh chụp mới vào tệp tạm cùng thư mục; đóng/flush dữ liệu và kiểm tra có thể đọc lại cấu trúc hợp lệ.
4. Thay thế tệp chính bằng thao tác thay tệp nguyên tử được nền tảng hỗ trợ; giữ bản dự phòng trước đó. Chỉ sau thành công mới công bố ảnh chụp trong bộ nhớ và trả kết quả thành công.
5. Nếu lỗi trước khi thay tệp chính, bỏ bản làm việc và giữ ảnh chụp cũ. Nếu không rõ việc thay tệp đã thành công hay chưa, đọc lại mã yêu cầu/kết quả trước khi thử lại; không tự ghi đè bằng bản cũ.
6. Lần mở tiếp theo kiểm tra tệp chính và bản dự phòng. Không coi tệp hỏng là kho dữ liệu rỗng; phục hồi có căn cứ và thông báo rõ nếu cần đối soát.

Trong phiên bản một máy, chỉ một tiến trình ứng dụng được mở tệp dữ liệu: JsonDataStore giữ tệp `.lock` suốt phiên chạy, tiến trình thứ hai bị từ chối ngay khi mở. Bên trong tiến trình, khóa giao dịch ngăn hai yêu cầu đồng thời vượt hạn mức hoặc nhận cùng cuốn. PhienBanDuLieu giúp phát hiện Form giữ dữ liệu cũ, nhưng không thay thế khóa giao dịch.

### 7.4. Chống xử lý lặp và giao nhận thật

Mỗi lệnh có MaYeuCau và nội dung đã chuẩn hóa. Nếu mã và nội dung trùng yêu cầu đã thành công, trả kết quả cũ; cùng mã khác nội dung báo xung đột. Mã/kết quả phải nằm trong tệp dữ liệu đã commit để còn hiệu lực sau khi khởi động lại.

Theo Q01, rollback dữ liệu không có nghĩa sách hoặc tiền thật đã quay lại người nộp. Nếu nhận thật rồi lỗi lưu, thủ thư giữ bằng chứng, đối soát và ghi đúng ngày nhận. Không thu lại hoặc nhận lại bản thay thế khi chưa rõ kết quả giao dịch trước. Tiền đã thu được tính từ ChiTietThu của PhieuThu đã xác nhận; không sửa chứng từ cũ để làm khớp một tổng tiền mới.

## 8. Cấu hình, lỗi và khởi tạo

ConfigurationLoader đọc `appsettings.json` thành CauHinhThuVien gồm ngày nghỉ đặc biệt, giờ đóng cửa 17:00, đơn giá phạt 5.000 đồng và đường dẫn dữ liệu. Lịch mở cửa thứ Hai–thứ Bảy được cố định trong LichMoCua. `CauHinhThuVien.KiemTra()` từ chối giờ đóng cửa khác 17:00, đơn giá khác 5.000 đồng, đường dẫn tuyệt đối hoặc ngày nghỉ trùng, nên giao diện không đổi được chính sách.

Khi khởi động, Program tạo `AppBootstrapper`: nạp và kiểm tra `appsettings.json` → tạo đồng hồ hệ thống → tính đường dẫn dữ liệu. Program gọi `KhoiTaoDemo.Mo(boot, duongDan)` với `duongDan` là `Data/demo-thu-vien.json`; hàm này tạo nguồn trường giả lập `DonViTruongGiaLap` rồi tạo `NghiepVuMuon`, nếu chưa có tệp dữ liệu thì tạo dữ liệu mẫu. `NghiepVuMuon` lần lượt: mở `JsonDataStore` (khóa `.lock`, kiểm tra tệp) → tạo `JsonTransactionManager` → tạo `LichMoCua` → tạo `TaiKhoanService` và `BoDieuPhoi` → tạo `PhatTheoNgay` và các service → tạo publisher, đăng ký hai observer. Sau đó Program mở Form đăng nhập; đăng nhập thành công thì mở màn hình chính theo vai trò. Khi thủ thư hoặc quản lý đăng nhập, chương trình tự gọi `ThongBaoObserver.TaoNhacQuaHan` và `HangChoService.XuLyHetLuot`. Factory không tạo sẵn lúc khởi động; `TheService.CapThe` tạo creator khi cần. Các service nhận đúng phụ thuộc qua constructor, cùng dùng dữ liệu và lịch của phiên chạy.

NghiepVuException biểu diễn vi phạm nghiệp vụ như hết hạn thẻ, vượt hạn mức hoặc không có quyền. Lỗi đọc/ghi file được xử lý riêng, giữ thông tin phục vụ đối soát; giao diện không hiển thị mật khẩu hoặc dữ liệu nhạy cảm trong thông báo lỗi. Không bắt mọi lỗi rồi trả thành công hoặc danh sách rỗng.

Ngày hiện tại lấy qua `IDongHo` (hiện thực `DongHoHeThong`, giờ Việt Nam); kiểm thử truyền đồng hồ cố định. Ngày nhận thực tế khi cập nhật bù phải có quyền và căn cứ, không cho người đọc tùy ý lùi ngày để giảm tiền phạt.

## 9. Kiểm chứng thiết kế

| Nội dung | Tình huống kiểm tra | Kết quả mong đợi |
| --- | --- | --- |
| Phân quyền | Độc giả gọi thẳng service để sửa dòng của người khác | Bị từ chối, dữ liệu giữ nguyên. |
| Mượn nhiều cuốn | Một cuốn trong danh sách không hợp lệ | Từ chối toàn bộ, không có phiếu hoặc trạng thái cập nhật một phần. |
| Gia hạn | Lượt đã từng gia hạn 3 ngày tiếp tục yêu cầu thêm | Bị từ chối lần hai. |
| Nhận trả và nợ | Nhận sách thành công nhưng thu tiền lỗi | Giữ ngày nhận, giữ nợ, không tăng phạt sau ngày nhận; thanh toán sau không tạo lần trả mới. |
| Mất sách | Bồi thường trước, phạt thanh toán ngày khác | Chỉ tất toán khi đủ; phạt đến ngày tất toán trừ phần đã thu. |
| Giữ chỗ | Cấp lượt thứ Bảy, không có ngày nghỉ bổ sung | Hạn nhận 17:00 thứ Ba; người thứ hai tính thời hạn riêng khi chuyển quyền. |
| Thay thế | Nhận bản mới cho cuốn có hàng chờ | Mã mới, biên nhận có duyệt; chỉ chuyển đăng ký hiệu lực đã đồng ý, giữ thứ tự. |
| Đóng hồ sơ | Còn sách, nợ hoặc sự cố chờ đối soát | Không xác nhận hết nghĩa vụ/đóng như đã hoàn tất. |
| Factory Method | Tạo hai loại độc giả qua hai creator | Đúng kiểu và chính sách mượn tương ứng. |
| Strategy | Đổi chính sách định giá theo căn cứ giá | Trả đúng giá; thiếu căn cứ thì không chốt. |
| Observer | Một observer lỗi, phát lại cùng sự kiện | Giao dịch không mất, observer khác xử lý; không tạo bản ghi trùng. |
| JSON | Lỗi ghi tệp tạm; mở lại; gửi lại mã yêu cầu | Dữ liệu không dở; đọc được trạng thái hợp lệ và không xử lý thành công hai lần. |

Mỗi ca ghi dữ liệu đầu vào, điều kiện, kết quả mong đợi và kết quả thực tế sau khi chạy, các ca chưa chạy ghi “Chưa thực hiện”. 

### 9.1. Kết quả chạy kiểm thử

Chạy bằng `dotnet run -- --test` ngày 17/12/2026: **13 bộ, 88 ca, 0 lỗi**.

| Bộ kiểm thử | Phân hệ / UC | Người viết | Số ca | Kết quả |
| --- | --- | --- | --- | --- |
| KiemThuNenTang | Nền tảng chung | Lan | 12 | Đạt |
| KiemThuTheThuVien | UC01, UC02 | Lan | 4 | Đạt |
| KiemThuTheService | UC01, UC02 | Lan, Quân | 7 | Đạt |
| KiemThuSachService | UC11 | Lan | 7 | Đạt |
| KiemThuHangChoService | UC06, UC07 | Lan | 7 | Đạt |
| KiemThuHoSoService | UC10 | Lan | 5 | Đạt |
| KiemThuMuonGiaHan | UC03, UC04, UC05 | Quân | 6 | Đạt |
| KiemThuSuCoService | UC08, UC09 | Quân | 5 | Đạt |
| KiemThuTraCuuThongKeService | UC12 | Quân | 8 | Đạt |
| KiemThuTichHop | 8 nhóm chức năng | Quân | 1 | Đạt |
| KiemThuTaiKhoanService | Đăng nhập, tài khoản | Quân | 7 | Đạt |
| KiemThuSuaLoiLan2 | Nhiều UC | Quân | 8 | Đạt |
| KiemThuBoSungQuan | UC04, UC05, UC06, UC08 | Quân | 11 | Đạt |

Lan 42 ca, Quân 46 ca (KiemThuTheService tính cho Lan).