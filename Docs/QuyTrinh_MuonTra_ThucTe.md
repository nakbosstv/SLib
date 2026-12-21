# Phân tích Quy trình Mượn – Trả Thực tế & Thiết kế Giao diện Quầy Lưu thông (`SLib`)

Xem chi tiết toàn bộ quy trình nghiệp vụ mượn – trả thực tế áp dụng trong `LoanDeskView.cs`, `ReturnDeskView.cs` và `SqlLibrary.Circulation.cs`:

1. **Luồng độc giả mang sách đến quầy**: Quét/gõ mã vạch (`Barcode`) nhấn `Enter` → kiểm tra trạng thái bản sách (`Available`, không `Damaged`, đầu sách `Active`) → đưa ngay vào **Giỏ mượn** (cho phép mượn nhiều cuốn trong 1 phiếu `Loans`).
2. **Luồng độc giả tìm không thấy sách**: Tra cứu nhanh theo Tên sách / Tác giả / ISBN → hiển thị số bản `Sẵn sàng / Tổng` và **Chỉ dẫn vị trí cụ thể (`Tầng · Phòng · Kệ`)** của các bản sẵn sàng; nếu tạm hết thì tự động báo **Ngày dự kiến có sách sớm nhất (`MIN(DueAt)`)**; nếu bản sách chưa gắn vị trí kệ thì cảnh báo thủ thư kiểm tra kho tiếp nhận.
3. **Kiểm tra điều kiện độc giả tại quầy**: Tự kiểm tra trạng thái thẻ (`Active`), hạn thẻ (`ExpiredAt`), loại độc giả hoạt động, **sách quá hạn chưa trả**, và **hạn mức còn lại (`MaxActiveLoans - ActiveLoans`)**.
4. **Quy trình nhận trả sách**: Lọc nhanh `Đang mượn / Quá hạn / Tất cả`, hiển thị **số ngày quá hạn** và **vị trí kệ cần xếp lại (`Tầng · Phòng · Kệ`)**, hỗ trợ **Nhận trả sách** (`New/Good/Fair → Available`, `Damaged → Withdrawn`) và **Báo mất sách** (`ItemStatus = 'Lost'`, `CopyStatus = 'Lost'`).
