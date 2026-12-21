# Đặc tả Phác thảo Giao diện & Nghiệp vụ (Business Specification) — Hệ thống Quản lý Thư viện SLib (`SLib23T1020578`)

Tài liệu này tổng hợp đầy đủ **phác thảo giao diện (UI Wireframes)**, **hành động của người dùng trên từng màn hình**, và **đặc tả nghiệp vụ (Business Rules, luồng xử lý, giao dịch CSDL, vòng đời trạng thái và ngoại lệ)** bám sát kiến trúc thực tế của ứng dụng `SLib.DesktopApp` và cơ sở dữ liệu `LibraryManagementDB`.

---

## 1. Tổng quan hệ thống & Tác nhân (Actors)

### 1.1. Các tác nhân sử dụng hệ thống

| Tác nhân | Vai trò | Phạm vi chức năng |
|---|---|---|
| **Thủ thư / Nhân viên thư viện (Staff)** | Người vận hành chính trên ứng dụng Desktop | Toàn quyền quản trị danh mục, biên mục đầu sách, quản lý bản sách vật lý, nhập kho hàng loạt từ Excel, quản lý hồ sơ & phân loại độc giả, lập phiếu mượn, nhận trả sách, đổi trạng thái hàng loạt, xuất CSV, xem báo cáo/thống kê và cấu hình kết nối SQL Server. |
| **Độc giả (Reader)** | Người mượn sách *(đã được thiết kế tầng nghiệp vụ & bảo mật trong `SqlLibrary.Readers.cs`)* | Đăng nhập bằng tài khoản liên kết thẻ (`MemberId`), đổi mật khẩu; **chỉ xem (read-only)** danh mục sách đang hoạt động kèm số bản sẵn sàng, hồ sơ cá nhân của chính mình và lịch sử mượn/trả của chính mình. Mọi thao tác quản lý bị chặn tuyệt đối ở tầng nghiệp vụ. |

### 1.2. Bản đồ điều hướng hệ thống (Navigation Map)

```mermaid
flowchart LR
    Main["FormMain (Giao diện chính)"]
    Main --> Sys["Hệ thống"]
    Sys --> Conn["Kết nối SQL Server"]
    Sys --> Exit["Thoát ứng dụng"]

    Main --> Cat["Danh mục chuẩn"]
    Cat --> Pub["Nhà xuất bản"]
    Cat --> Auth["Tác giả"]
    Cat --> Genre["Thể loại sách"]
    Cat --> Lang["Ngôn ngữ"]
    Cat --> Loc["Nơi lưu trữ sách"]
    Cat --> MType["Phân loại độc giả"]

    Main --> BookMod["Quản lý sách"]
    BookMod --> Books["Đầu sách (Books)"]
    BookMod --> Recv["Nhận sách hàng loạt"]
    BookMod --> Copies["Bản sách (BookCopies)"]
    BookMod --> BA["Tác giả của sách"]
    BookMod --> BC["Thể loại của sách"]

    Main --> MemMod["Quản lý độc giả"]
    MemMod --> Members["Hồ sơ độc giả (Members)"]

    Main --> LoanMod["Quản lý mượn - trả"]
    LoanMod --> Borrow["Lập phiếu mượn (Loans)"]
    LoanMod --> Return["Trả sách / Chi tiết mượn (LoanItems)"]

    Main --> Search["Tra cứu dữ liệu (Read-only)"]
    Main --> Report["Báo cáo - Thống kê (Tổng quan & Quá hạn)"]
```

---

## 2. Phác thảo giao diện (UI Wireframes) & Người dùng làm gì trong từng giao diện

### 2.1. Màn hình Khung chính (`FormMain`)

```text
+---------------------------------------------------------------------------------------------------+
| Quản lý thư viện                                                                       [_] [□] [X]|
+--------------------+------------------------------------------------------------------------------+
|                    | Hệ thống | Danh mục | Quản lý sách | Độc giả | Mượn trả | Tra cứu | Thống kê |
|  SLIB              +------------------------------------------------------------------------------+
|  QUẢN LÝ THƯ VIỆN  | [Sách] [Độc giả] | [Lập phiếu mượn] [Trả sách] [Tra cứu] [Thống kê]          |
|                    +------------------------------------------------------------------------------+
|  > Quản lý sách    |                                                                              |
|  > Hồ sơ độc giả   |                                                                              |
|  > Lập phiếu mượn  |                       VÙNG LÀM VIỆC TRUNG TÂM                                |
|  > Trả sách        |                           (Workspace)                                        |
|                    |        Hiển thị động từng màn hình chức năng (DatabaseView,                  |
|  DANH MỤC          |        BookReceivingView, StatisticsView) theo mục người dùng chọn           |
|  - Nhà xuất bản    |                                                                              |
|  - Tác giả         |                                                                              |
|  - Thể loại sách   |                                                                              |
|  - Ngôn ngữ        |                                                                              |
|  - Nơi lưu trữ     |                                                                              |
|  - Phân loại ĐG    |                                                                              |
|  - Bản sách        |                                                                              |
|  - Tác giả của sách|                                                                              |
|  - Thể loại sách   |                                                                              |
|  - Chi tiết mượn   |                                                                              |
+--------------------+------------------------------------------------------------------------------+
| SQL Server • LibraryManagementDB  |  01/12/2026 13:45:00                  SLib • Quản lý thư viện |
+---------------------------------------------------------------------------------------------------+
```

**Trong giao diện này người dùng làm gì?**

| Thao tác người dùng | Thành phần UI | Phản hồi & kết quả |
|---|---|---|
| Chọn chức năng thường dùng | Thanh điều hướng trái hoặc Thanh thao tác nhanh | Tải màn hình tương ứng (`DatabaseView`, `BookReceivingView`, `StatisticsView`) vào vùng trung tâm; giải phóng màn hình cũ tránh rò rỉ tài nguyên. |
| Mở danh mục / tra cứu / nhập lô | Thanh menu trên (`Hệ thống`, `Danh mục`, `Quản lý sách`, `Tra cứu dữ liệu`…) | Mở màn hình đúng chế độ (quản lý đầy đủ, chỉ đọc cho tra cứu, hoặc chế độ nhận trả sách). |
| Theo dõi trạng thái kết nối | Thanh trạng thái dưới cùng | Cập nhật theo từng giây tên database đang kết nối và đồng hồ hệ thống. |

---

### 2.2. Màn hình Quản lý Đầu sách (`Books`) & Hộp thoại Biên mục sách

#### Phác thảo danh sách Đầu sách (`DatabaseView` — chế độ quản lý)

```text
+---------------------------------------------------------------------------------------------------+
| SÁCH                                                                                              |
+---------------------------------------------------------------------------------------------------+
| Tìm kiếm [____________________] [Thêm mới] [Sửa] [Xóa] [Ngừng hoạt động] [Kích hoạt]              |
|                                 [Chọn tất cả] [Làm mới] [Xuất CSV]                                |
+------+-----------------+--------------+-----------+--------+-------+------+-----+-------+---------+
| Mã   | ISBN            | Tên sách     | Phụ đề    | Mã NXB | Mã NN | Năm  | Lần | Trang | Hoạtđộng|
+------+-----------------+--------------+-----------+--------+-------+------+-----+-------+---------+
| 1    | 978-604-2-18641 | Tuổi thơ...  | Tiểu th...| 6      | 2     | 2020 | 12  | 668   |   [x]   |
| 2    | 978-604-58-8789 | Đắc nhân tâm | Nghệ th...| 7      | 2     | 2021 | 20  | 320   |   [x]   |
+------+-----------------+--------------+-----------+--------+-------+------+-----+-------+---------+
| 10 / 10 bản ghi • Đã chọn 1 • Ctrl/Shift: chọn nhiều, Ctrl+A: chọn tất cả                         |
+---------------------------------------------------------------------------------------------------+
```

#### Phác thảo Hộp thoại Thêm / Sửa Đầu sách

```text
+------------------------------------------------------------+
| Thêm / Sửa Sách                                        [X] |
+------------------------------------------------------------+
| Tác giả           | [x] Phùng Quán                         |
|                   | [ ] Nguyễn Nhật Ánh                    |
|                   | [ ] Tô Hoài                       (v)  |
| ISBN              | [ 978-604-2-18641-2                 ]  |
| Tên sách *        | [ Tuổi thơ dữ dội                   ]  |
| Phụ đề            | [ Tiểu thuyết về đội thiếu niên...  ]  |
| Mã Publisher      | [ 6 — NXB Kim Đồng                v ]  |
| Mã Language       | [ 2 — Việt Nam                    v ]  |
| Năm xuất bản      | [ 2020                              ]  |
| Lần xuất bản      | [ Tái bản lần 12                    ]  |
| Mô tả             | [ Tiểu thuyết lịch sử cảm động...   ]  |
| Số trang          | [ 668                               ]  |
| Đường dẫn ảnh bìa | [ covers/tuoi-tho-du-doi.jpg        ]  |
| Hoạt động         | [x]                                    |
+------------------------------------------------------------+
|                                                    [ Lưu ] |
+------------------------------------------------------------+
```

**Trong giao diện này người dùng làm gì?**

| Thao tác người dùng | Xử lý của hệ thống |
|---|---|
| **Gõ từ khóa vào ô Tìm kiếm** | Lọc tức thì (real-time) trên toàn bộ cột đang hiển thị và cập nhật bộ đếm `x / tổng bản ghi`. |
| **Bấm Thêm mới / Sửa** | Mở form nhập tự sinh theo schema SQL; riêng màn hình Sách tích hợp danh sách tích chọn nhiều **Tác giả** (`CheckedListBox`) và danh sách tra cứu khóa ngoại cho **NXB**, **Ngôn ngữ**. Khi bấm **Lưu**, ghi đồng thời `Books` và `BookAuthors` trong cùng 1 transaction. |
| **Bấm Xóa** | Yêu cầu chọn đúng 1 dòng + hộp thoại xác nhận. Chặn xóa nếu sách đã có bản sách hoặc lịch sử liên quan (`SqlException 547`). |
| **Chọn nhiều dòng (`Ctrl`/`Shift`/`Ctrl+A`) → Ngừng hoạt động / Kích hoạt** | Xác nhận số bản ghi cần đổi trạng thái rồi cập nhật hàng loạt cột `IsActive` trong 1 transaction (all-or-nothing). |
| **Bấm Làm mới / Xuất CSV** | Nạp lại dữ liệu trực tiếp từ SQL Server hoặc xuất danh sách đang lọc ra file `.csv` chuẩn UTF-8 BOM mở tốt trong Excel. |

---

### 2.3. Màn hình Nhận sách hàng loạt (`BookReceivingView`)

```text
+---------------------------------------------------------------------------------------------------+
| Ngày nhận [ 01/12/2026 v ]   [Dán từ Excel]   [Kiểm tra]   [Nhập kho]                             |
+---------------------------------------------------------------------------------------------------+
| Mỗi dòng là một tựa sách. Nhập tên và số cuốn, hoặc dán hai cột từ Excel (bỏ tiêu đề).            |
| Ví dụ: Tuổi thơ dữ dội | 10     và     Doraemon | 5 ở hai dòng riêng.                             |
+-----------------------------------------+-------------+-------------------------------------------+
| Tên hoặc mã sách                        | Số cuốn     | Kết quả                                   |
+-----------------------------------------+-------------+-------------------------------------------+
| Tuổi thơ dữ dội                         | 5           | Có sẵn: Tuổi thơ dữ dội (#1)              |
| Doraemon tập 1                          | 10          | Tựa mới sẽ được tạo                       |
| Sách ngừng bán                          | 2           | [!] Đầu sách đã ngừng hoạt động.          |
+-----------------------------------------+-------------+-------------------------------------------+
| 2 dòng hợp lệ (15 cuốn), 1 dòng lỗi.                                                              |
+---------------------------------------------------------------------------------------------------+
```

**Trong giao diện này người dùng làm gì?**

1. **Chọn Ngày nhận** (`AcquisitionDate`) cho lô sách nhập kho.
2. **Nhập dữ liệu**: gõ trực tiếp từng dòng (`Tên hoặc mã sách`, `Số cuốn`) hoặc sao chép 2 cột từ Excel rồi bấm **Dán từ Excel**.
3. **Bấm Kiểm tra**: hệ thống đối chiếu từng dòng với bảng `Books` để phân loại:
   - Khớp mã/tên sẵn có đang hoạt động → báo `Có sẵn: <Tên> (#<Id>)`.
   - Chưa có trong danh mục → báo `Tựa mới sẽ được tạo`.
   - Có lỗi (rỗng, số cuốn ≤ 0, tên > 300 ký tự, trùng tên nhiều bản ghi, đầu sách ngừng hoạt động, tựa mới bị lặp dòng) → tô lỗi từng dòng và khóa nhập kho.
4. **Bấm Nhập kho**: xác nhận tổng số dòng và tổng số cuốn → hệ thống tạo mới tựa sách (nếu chưa có) và tự động sinh đúng số lượng bản sách (`BookCopies`) với mã vạch duy nhất `SL-<GUID>`.

---

### 2.4. Màn hình Quản lý Danh mục & Phân loại Độc giả (`Publishers`, `Authors`, `Categories`, `Languages`, `Locations`, `MemberTypes`)

Các danh mục dùng chung bố cục lưới tiêu chuẩn (`Tìm kiếm`, `Thêm mới`, `Sửa`, `Xóa`, `Ngừng hoạt động`, `Kích hoạt`, `Chọn tất cả`, `Làm mới`, `Xuất CSV`). Riêng **Phân loại độc giả (`MemberTypes`)** có hộp thoại nghiệp vụ chuyên biệt:

```text
+------------------------------------------------------------+
| Thêm / Sửa loại độc giả                                [X] |
+------------------------------------------------------------+
| Tên loại độc giả *       | [ Sinh viên                  ]  |
| Số bản mượn tối đa       | [ 5                       ^v ]  |
| Thời hạn mượn (ngày)     | [ 14                      ^v ]  |
| Số lần gia hạn tối đa    | [ 1                       ^v ]  |
| Hoạt động                | [x]                             |
+------------------------------------------------------------+
|                                            [ Lưu ] [ Hủy ] |
+------------------------------------------------------------+
```

**Trong giao diện này người dùng làm gì?**
- Khai báo và chuẩn hóa dữ liệu gốc trước khi biên mục sách và phát hành thẻ độc giả.
- Định nghĩa **chính sách mượn** cho từng nhóm độc giả (Sinh viên, Giảng viên, Bạn đọc ngoài…) gồm giới hạn số cuốn mượn đồng thời, số ngày mượn và số lần gia hạn.
- Nếu loại độc giả đang được hồ sơ độc giả sử dụng, hệ thống không cho xóa mà hướng dẫn dùng **Ngừng hoạt động**.

---

### 2.5. Màn hình Hồ sơ Độc giả (`Members`) & Bản sách (`BookCopies`)

#### Hộp thoại Thêm / Sửa Hồ sơ Độc giả (`Members`)

```text
+------------------------------------------------------------+
| Thêm / Sửa Độc giả                                     [X] |
+------------------------------------------------------------+
| Mã thẻ *         | [ DG0001                             ]  |
| Loại độc giả *   | [ 1 — Sinh viên       v ] [Thêm loại…]  |
| Họ tên *         | [ Nguyễn Văn An                      ]  |
| Ngày sinh        | [x] [ 15/08/2005                   v ]  |
| Giới tính        | [ Male                             v ]  |
| Email            | [ an.nv@example.com                  ]  |
| Điện thoại       | [ 0905123456                         ]  |
| Địa chỉ          | [ 77 Nguyễn Huệ, TP. Huế             ]  |
| Đơn vị           | [ Khoa CNTT - ĐHKH                   ]  |
| Ngày hết hạn     | [x] [ 31/12/2027                   v ]  |
| Trạng thái thẻ * | [ Active                           v ]  |
| Ghi chú          | [                                    ]  |
+------------------------------------------------------------+
|                                                    [ Lưu ] |
+------------------------------------------------------------+
```

**Trong giao diện này người dùng làm gì?**
- **Tại Hồ sơ Độc giả**: Tạo mới / cập nhật thông tin thẻ độc giả, gia hạn `Ngày hết hạn`, khóa/mở thẻ qua `Trạng thái thẻ` (`Active`, `Suspended`, `Expired`, `Closed`). Nếu thiếu phân loại phù hợp, bấm ngay nút **`Thêm loại…`** để tạo mới loại độc giả và tự động chọn lại vào ô mà không cần đóng form.
- **Tại Bản sách (`BookCopies`)**: Quản lý từng cuốn vật lý (`Barcode`, `BookId`, vị trí kệ `LocationId`, ngày nhập, giá nhập, `Tình trạng`, `Trạng thái bản sách`). Khi một cuốn đang được mượn (`CopyStatus = 'OnLoan'`), hệ thống tự động **khóa** 3 trường `BookId`, `CopyStatus`, `CopyCondition` để nhân viên không sửa sai lệch trạng thái lưu thông.

---

### 2.6. Màn hình Lập phiếu mượn (`Loans`) & Nhận trả sách (`LoanItems`)

#### Phác thảo Hộp thoại Lập phiếu mượn

```text
+----------------------------------------------------------------------+
| Lập phiếu mượn                                                   [X] |
+----------------------------------------------------------------------+
| Độc giả  | [ 1 — Nguyễn Văn An                                   v ] |
| Bản sách | [ 12 — SL-A1B2C3 — Tuổi thơ dữ dội                    v ] |
| Hạn trả  | [ 15/12/2026                                          v ] |
+----------------------------------------------------------------------+
| [ Lập phiếu ]                                                        |
+----------------------------------------------------------------------+
```

#### Phác thảo Màn hình Trả sách & Hộp thoại xác nhận tình trạng trả

```text
+---------------------------------------------------------------------------------------------------+
| TRẢ SÁCH / CHI TIẾT MƯỢN                                                                          |
+---------------------------------------------------------------------------------------------------+
| Tìm kiếm [____________________] [Nhận trả sách] [Làm mới] [Xuất CSV]                              |
+----------+--------+------------+-------------+-------------+------------+-------------+-----------+
| Mã dòng  | Mã PM  | Mã bản sách| Hạn trả     | Ngày trả    | Trạng thái | TT khi trả  | Ghi chú   |
+----------+--------+------------+-------------+-------------+------------+-------------+-----------+
| 1        | 1      | 12         | 15/12/2026  |             | Borrowed   |             |           |
+----------+--------+------------+-------------+-------------+------------+-------------+-----------+

                    +----------------------------------------+
                    | Tình trạng sách khi trả            [X] |
                    +----------------------------------------+
                    | [ Good                             v ] |  (New / Good / Fair / Damaged)
                    |                                        |
                    | [            Xác nhận trả            ] |
                    +----------------------------------------+
```

**Trong giao diện này người dùng làm gì?**
- **Lập phiếu mượn**:
  1. Chọn độc giả (danh sách tự lọc chỉ những thẻ `Active` và chưa quá hạn).
  2. Hệ thống tự động tra cứu `LoanPeriodDays` của loại độc giả đó và điền gợi ý **Hạn trả**.
  3. Chọn bản sách vật lý (danh sách tự lọc chỉ bản `Available`, không `Damaged`, và đầu sách `IsActive = 1`).
  4. Bấm **Lập phiếu** → hệ thống kiểm tra toàn bộ quy tắc mượn và ghi phiếu trong 1 giao dịch.
- **Nhận trả sách**:
  1. Tìm dòng mượn theo mã phiếu, mã bản sách hoặc lọc nhanh trong ô tìm kiếm.
  2. Chọn đúng 1 dòng đang ở trạng thái `Borrowed` → bấm **Nhận trả sách**.
  3. Đánh giá tình trạng vật lý của cuốn sách khi nhận lại (`New`, `Good`, `Fair`, `Damaged`) → bấm **Xác nhận trả**.

---

### 2.7. Màn hình Báo cáo - Thống kê (`StatisticsView`) & Cấu hình SQL Server (`ConfigureDatabase`)

```text
+--------------------------------------------------------------------+
| [ Tổng quan ] [ Quá hạn ]                                          |
+------------------------------------------------+-------------------+
| Chỉ tiêu                                       | Số lượng          |
+------------------------------------------------+-------------------+
| Đầu sách                                       | 10                |
| Bản sách                                       | 50                |
| Sẵn sàng                                       | 42                |
| Độc giả                                        | 15                |
| Đang mượn                                      | 6                 |
| Quá hạn                                        | 2                 |
| Đã trả                                         | 18                |
+------------------------------------------------+-------------------+
```

**Trong giao diện này người dùng làm gì?**
- **Thống kê**: Chuyển giữa tab **Tổng quan** (7 chỉ số vận hành tức thời của thư viện) và tab **Quá hạn** (danh sách `Mã phiếu`, `Độc giả`, `Điện thoại`, `Sách`, `Mã vạch`, `Hạn trả` để thủ thư liên hệ thu hồi sách quá hạn).
- **Kết nối SQL Server**: Nhập `Máy chủ`, `Database`, chọn **Tài khoản Windows** hoặc **Tài khoản SQL** (`Tên đăng nhập`, `Mật khẩu`), chọn **Ghi nhớ trên máy này** (mã hóa an toàn bằng Windows DPAPI) rồi bấm **Kết nối và lưu** (chỉ lưu khi kiểm tra truy vấn `dbo.Books` thành công).

---

## 3. Đặc tả Nghiệp vụ chuyên sâu (Business Analysis & Business Logic)

### 3.1. Kiến trúc dữ liệu nghiệp vụ (Entity-Relationship Diagram)

Cốt lõi thiết kế nghiệp vụ của **SLib** là **tách bạch giữa Đầu sách biên mục (`Books`) và Bản sách vật lý (`BookCopies`)**: một đầu sách có thể có nhiều bản sao vật lý nằm ở các kệ khác nhau, có mã vạch riêng, tình trạng riêng và trạng thái cho mượn độc lập.

```mermaid
erDiagram
    Publishers ||--o{ Books : "xuất bản"
    Languages ||--o{ Books : "ngôn ngữ"
    Books ||--o{ BookAuthors : "có tác giả"
    Authors ||--o{ BookAuthors : "viết"
    Books ||--o{ BookCategories : "thuộc thể loại"
    Categories ||--o{ BookCategories : "phân loại"
    Categories ||--o{ Categories : "thể loại cha"
    Books ||--o{ BookCopies : "có các bản sao"
    Locations ||--o{ BookCopies : "lưu trữ tại"
    MemberTypes ||--o{ Members : "quy định chính sách"
    Members ||--o| ReaderAccounts : "tài khoản tra cứu"
    Members ||--o{ Loans : "lập phiếu"
    Loans ||--|{ LoanItems : "gồm chi tiết"
    BookCopies ||--o{ LoanItems : "được mượn trong"
```

---

### 3.2. Bộ Quy tắc Nghiệp vụ (Business Rules Catalogue)

#### A. Nghiệp vụ Biên mục & Quản lý Đầu sách

| Mã | Quy tắc nghiệp vụ | Cơ chế cưỡng chế (App & SQL) |
|---|---|---|
| **BR-01** | Mã `ISBN` (nếu có) phải là duy nhất trên toàn bộ kho sách; cho phép để trống đối với tài liệu nội bộ. | Filtered Unique Index `UX_Books_ISBN` (`WHERE ISBN IS NOT NULL`). |
| **BR-02** | Năm xuất bản phải hợp lệ (`1000..9999`), số trang phải dương (`> 0`). | `CHECK` constraint `CK_Books_PublicationYear`, `CK_Books_PageCount`. |
| **BR-03** | Lưu thông tin đầu sách và danh sách nhiều tác giả phải là **một thao tác nguyên tử**. Khi gắn thêm tác giả, thứ tự `AuthorOrder` tự tăng liên tiếp và không trùng cặp `(BookId, AuthorId)`. | `SqlLibrary.SaveBook()` chạy trong `SqlTransaction` với `WITH (UPDLOCK, HOLDLOCK)`. |
| **BR-04** | Thể loại hỗ trợ phân cấp cha–con nhưng không được tự làm cha của chính mình. | `CK_Categories_NotOwnParent` (`ParentCategoryId <> CategoryId`). |
| **BR-05** | Ngày mất của tác giả (nếu có) không được nhỏ hơn ngày sinh. | `CK_Authors_Dates` (`DeathDate >= BirthDate`). |

#### B. Nghiệp vụ Nhập kho hàng loạt (`BookReceiving`)

| Mã | Quy tắc nghiệp vụ | Cơ chế cưỡng chế |
|---|---|---|
| **BR-06** | Mỗi đợt nhập kho phải có tối thiểu **1** bản sách và tối đa **10.000** bản sách; từng dòng phải có `Số cuốn > 0`. | Kiểm tra tại `BookReceivingView.ValidateLines()` và `SqlLibrary.ReceiveBooks()`. |
| **BR-07** | Khi nhập theo tên sách: nếu tên trùng nhiều đầu sách khác nhau trong kho, hệ thống buộc dùng **Mã sách (`BookId`)** để tránh nhập nhầm. Tựa sách mới không được lặp trên nhiều dòng trong cùng 1 đợt nhập. | Kiểm tra đối chiếu trước khi lưu; chặn ở cả client lẫn SQL (`THROW 50002`). |
| **BR-08** | Không được nhập thêm bản sách cho đầu sách đã `Ngừng hoạt động` (`IsActive = 0`). | Kiểm tra ở bước `Kiểm tra` và kiểm tra lại trong SQL (`THROW 50001`). |
| **BR-09** | Mỗi bản sách mới nhập kho được cấp tự động `Barcode` duy nhất (`SL-<32 ký tự GUID>`), `CopyCondition = 'Good'`, `CopyStatus = 'Available'`, và `AcquisitionDate = Ngày nhận`. Toàn bộ lô nhập chạy trong giao dịch `IsolationLevel.Serializable` (**thành công tất cả hoặc hủy tất cả**). | `SqlLibrary.ReceiveBooks()` dùng `Serializable` transaction + `UQ_BookCopies_Barcode`. |

#### C. Nghiệp vụ Độc giả & Chính sách Mượn

| Mã | Quy tắc nghiệp vụ | Cơ chế cưỡng chế |
|---|---|---|
| **BR-10** | Mỗi `MemberTypes` quy định chính sách lưu thông: `MaxActiveLoans >= 0`, `LoanPeriodDays > 0`, `MaxRenewals >= 0`, tên loại không trùng. Loại đang được độc giả sử dụng không được phép xóa mà phải chuyển sang `Ngừng hoạt động`. | `UQ_MemberTypes_TypeName`, `CHECK` constraints, bắt `SqlException 547` hướng dẫn ngừng hoạt động. |
| **BR-11** | Mã thẻ độc giả (`MemberCode`) duy nhất; ngày hết hạn thẻ `ExpiredAt` phải lớn hơn hoặc bằng ngày đăng ký `RegisteredAt`. | `UQ_Members_MemberCode`, `CK_Members_ExpiredAt`. |
| **BR-12** | Hồ sơ độc giả không áp dụng bật/tắt `IsActive` hàng loạt mà quản lý chặt theo 4 trạng thái thẻ: `Active`, `Suspended`, `Expired`, `Closed`. | `CK_Members_Status` và `SqlLibrary.SupportsActive()` loại trừ bảng `Members`. |

#### D. Nghiệp vụ Mượn sách (`Borrow`) — Tránh cho mượn trùng & vượt hạn mức

| Mã | Quy tắc nghiệp vụ | Cơ chế cưỡng chế |
|---|---|---|
| **BR-13** | **Điều kiện thẻ độc giả**: Thẻ phải ở trạng thái `Active`, chưa hết hạn (`ExpiredAt IS NULL OR ExpiredAt >= Today`), và loại độc giả của thẻ phải đang hoạt động (`MemberTypes.IsActive = 1`). | Khóa bản ghi độc giả bằng `WITH (UPDLOCK, HOLDLOCK)` trong giao dịch `Serializable`. |
| **BR-14** | **Kiểm tra hạn mức mượn**: Tổng số bản sách độc giả đang mượn (`ItemStatus = 'Borrowed' AND ReturnedAt IS NULL`) phải **nhỏ hơn** `MaxActiveLoans`. | Đếm trực tiếp trong transaction đã khóa thẻ độc giả → chống race condition khi 2 quầy lập phiếu cùng lúc cho 1 độc giả. |
| **BR-15** | **Kiểm tra hạn trả**: `DueAt` phải từ **hôm nay** đến tối đa **hôm nay + `LoanPeriodDays`** (tính đến 23:59:59 của ngày hạn trả). | Ràng buộc logic tại `SqlLibrary.Borrow()`. |
| **BR-16** | **Điều kiện bản sách vật lý**: Bản sách phải `CopyStatus = 'Available'`, `CopyCondition <> 'Damaged'`, và đầu sách `Books.IsActive = 1`. Một bản sách tại một thời điểm chỉ thuộc tối đa **1 lượt mượn đang mở**. | Khóa dòng bản sách `WITH (UPDLOCK, HOLDLOCK)` + Filtered Unique Index `UX_LoanItems_ActiveCopy` (`WHERE ReturnedAt IS NULL AND ItemStatus = 'Borrowed'`). |

#### E. Nghiệp vụ Trả sách (`Return`) & Bảo toàn Lịch sử Kiểm toán

| Mã | Quy tắc nghiệp vụ | Cơ chế cưỡng chế |
|---|---|---|
| **BR-17** | Chỉ được thực hiện trả đối với dòng chi tiết đang `ItemStatus = 'Borrowed'` và `ReturnedAt IS NULL`. | `WITH (UPDLOCK, HOLDLOCK)` + `THROW 50001` nếu đã trả trước đó. |
| **BR-18** | **Tự động chuyển trạng thái bản sách theo tình trạng khi trả**: Nếu `ReturnCondition` là `New` / `Good` / `Fair` → `BookCopies.CopyStatus = 'Available'` (quay lại kho sẵn sàng cho mượn). Nếu `ReturnCondition` là `Damaged` → `BookCopies.CopyStatus = 'Withdrawn'` (tự động loại khỏi lưu thông để sửa chữa/thanh lý). | Cập nhật đồng thời trong 1 giao dịch `Serializable` tại `SqlLibrary.Return()`. |
| **BR-19** | **Tự động hoàn tất phiếu mượn**: Khi tất cả `LoanItems` thuộc cùng `LoanId` đều đã có `ReturnedAt IS NOT NULL`, tự động cập nhật `Loans.LoanStatus = 'Completed'`. | Truy vấn kiểm tra ngay trong transaction trả sách. |
| **BR-20** | **Bảo toàn lịch sử mượn trả (Audit Trail)**: Cấm thêm/sửa/xóa trực tiếp trên `Loans` và `LoanItems` qua màn hình CRUD thông thường; mọi biến động chỉ đi qua nghiệp vụ `Borrow()` và `Return()`. Bản sách đang `OnLoan` bị khóa chỉnh sửa `BookId`, `CopyStatus`, `CopyCondition`. | Chặn tại `SqlLibrary.Save()`, `SqlLibrary.Delete()` và `DatabaseView.Edit()`. |

#### F. Nghiệp vụ Hàng loạt, Phân quyền & Bảo mật

| Mã | Quy tắc nghiệp vụ | Cơ chế cưỡng chế |
|---|---|---|
| **BR-21** | **Đổi trạng thái hàng loạt (`SetActive`)**: Chỉ áp dụng trên 7 bảng có `IsActive` (`Authors`, `Publishers`, `Categories`, `Languages`, `Locations`, `MemberTypes`, `Books`); tự động khử ID trùng; nếu bất kỳ bản ghi nào đã bị xóa bởi phiên khác thì **rollback toàn bộ** (không cập nhật nửa vời). | `SqlLibrary.SetActive()` dùng `SqlTransaction` và kiểm tra `ExecuteNonQuery() == 1` cho từng ID. |
| **BR-22** | **Phân quyền Độc giả & Bảo mật**: Mật khẩu tối thiểu 8 ký tự, băm `PBKDF2-SHA256` (100.000 vòng lặp, salt ngẫu nhiên 16 byte), so sánh bằng `FixedTimeEquals`. Mọi dữ liệu cá nhân/lịch sử của độc giả đều lọc theo `MemberId` ngay trên SQL Server; nếu thẻ bị khóa (`Suspended`) hoặc hết hạn, phiên độc giả lập tức bị vô hiệu hóa ở mọi yêu cầu kế tiếp. Chuỗi kết nối SQL lưu cục bộ được mã hóa bằng Windows DPAPI (`CurrentUser`). | `SqlLibrary.Readers.cs` (`ValidateReader`, `RequireStaff`, `ReaderList`) và `FormMain.Database.cs`. |

---

### 3.3. Sơ đồ Vòng đời Trạng thái (State Diagrams)

#### Vòng đời Bản sách vật lý (`BookCopies.CopyStatus`)

```mermaid
stateDiagram-v2
    [*] --> Available : Nhập kho / Thêm bản sách mới
    Available --> OnLoan : Lập phiếu mượn (Borrow)
    Available --> Reserved : Đặt giữ chỗ
    Reserved --> OnLoan : Độc giả đến nhận sách
    Reserved --> Available : Hủy giữ chỗ
    OnLoan --> Available : Trả sách (New / Good / Fair)
    OnLoan --> Withdrawn : Trả sách bị hỏng (Damaged)
    OnLoan --> Lost : Ghi nhận mất sách
    Available --> Withdrawn : Thanh lý / loại khỏi kho
    Withdrawn --> [*]
```

#### Vòng đời Phiếu mượn (`Loans.LoanStatus`) & Dòng mượn (`LoanItems.ItemStatus`)

```mermaid
stateDiagram-v2
    [*] --> Active_Borrowed : Lập phiếu mượn (Loan=Active, Item=Borrowed, ReturnedAt=NULL)
    Active_Borrowed --> Overdue : Quá hạn (SYSDATETIME > DueAt và chưa trả)
    Active_Borrowed --> Completed_Returned : Trả sách đúng hạn (Item=Returned, ReturnedAt=NOW)
    Overdue --> Completed_Returned : Trả sách trễ hạn (Item=Returned, ReturnedAt=NOW)
    Active_Borrowed --> Lost_Closed : Xử lý báo mất sách (Item=Lost, ReturnedAt=NOW)
    Overdue --> Lost_Closed : Xử lý báo mất sách quá hạn
    Completed_Returned --> [*]
    Lost_Closed --> [*]
```

---

### 3.4. Sơ đồ Tuần tự Các Luồng Nghiệp vụ Chính (Sequence Diagrams)

#### Luồng 1: Nghiệp vụ Lập phiếu mượn sách (`Borrow`)

```mermaid
sequenceDiagram
    actor Staff as Thủ thư
    participant UI as Hộp thoại Lập phiếu mượn
    participant BL as SqlLibrary.Borrow()
    participant DB as SQL Server (Serializable TX)

    Staff->>UI: Mở "Lập phiếu mượn"
    UI->>DB: Nạp độc giả Active chưa hết hạn & bản sách Available
    Staff->>UI: Chọn Độc giả
    UI->>DB: Đọc LoanPeriodDays theo MemberTypeId
    UI-->>Staff: Tự động gợi ý Hạn trả = Hôm nay + LoanPeriodDays
    Staff->>UI: Chọn Bản sách, xác nhận Hạn trả, bấm "Lập phiếu"
    UI->>BL: Borrow(memberId, copyId, dueDate)
    BL->>DB: BEGIN TRANSACTION (Serializable)
    BL->>DB: Khóa & kiểm tra thẻ độc giả (UPDLOCK, HOLDLOCK)
    BL->>DB: Kiểm tra loại độc giả Active & đếm số sách đang mượn < MaxActiveLoans
    BL->>DB: Kiểm tra Hạn trả thuộc [Hôm nay .. Hôm nay + LoanPeriodDays]
    BL->>DB: Khóa & kiểm tra Bản sách Available, không Damaged, Đầu sách Active
    alt Tất cả điều kiện hợp lệ
        BL->>DB: INSERT Loans (LoanCode='PM...') → lấy LoanId
        BL->>DB: INSERT LoanItems + UPDATE BookCopies SET CopyStatus='OnLoan'
        BL->>DB: COMMIT TRANSACTION
        BL-->>UI: Thành công
        UI-->>Staff: Làm mới danh sách phiếu mượn
    else Vi phạm bất kỳ quy tắc nào
        BL->>DB: ROLLBACK TRANSACTION
        BL-->>UI: Trả thông báo lỗi nghiệp vụ rõ ràng
        UI-->>Staff: Hiển thị cảnh báo (không thay đổi dữ liệu)
    end
```

#### Luồng 2: Nghiệp vụ Nhận trả sách (`Return`)

```mermaid
sequenceDiagram
    actor Staff as Thủ thư
    participant UI as Màn hình Trả sách
    participant BL as SqlLibrary.Return()
    participant DB as SQL Server (Serializable TX)

    Staff->>UI: Chọn 1 dòng đang mượn (Borrowed), bấm "Nhận trả sách"
    UI-->>Staff: Mở hộp thoại chọn Tình trạng sách khi trả (New/Good/Fair/Damaged)
    Staff->>UI: Chọn tình trạng & bấm "Xác nhận trả"
    UI->>BL: Return(loanItemId, returnCondition)
    BL->>DB: BEGIN TRANSACTION (Serializable)
    BL->>DB: Khóa & kiểm tra LoanItem còn Borrowed & ReturnedAt IS NULL
    BL->>DB: UPDATE LoanItems SET ItemStatus='Returned', ReturnedAt=SYSDATETIME(), ReturnCondition
    alt Tình trạng trả = Damaged
        BL->>DB: UPDATE BookCopies SET CopyStatus='Withdrawn', CopyCondition='Damaged'
    else Tình trạng trả = New / Good / Fair
        BL->>DB: UPDATE BookCopies SET CopyStatus='Available', CopyCondition=@condition
    end
    BL->>DB: Nếu không còn LoanItem chưa trả trong LoanId → UPDATE Loans SET LoanStatus='Completed'
    BL->>DB: COMMIT TRANSACTION
    BL-->>UI: Hoàn tất
    UI-->>Staff: Làm mới lưới chi tiết mượn trả
```

#### Luồng 3: Nghiệp vụ Nhập sách hàng loạt (`ReceiveBooks`)

```mermaid
sequenceDiagram
    actor Staff as Thủ thư
    participant UI as BookReceivingView
    participant BL as SqlLibrary.ReceiveBooks()
    participant DB as SQL Server (Serializable TX)

    Staff->>UI: Chọn Ngày nhận & Dán 2 cột từ Excel (Tên/Mã | Số cuốn)
    UI->>DB: Đọc danh mục Books hiện có (BookId, Title, IsActive)
    UI-->>Staff: Phân loại từng dòng (Có sẵn / Tựa mới / Lỗi) & thống kê tổng
    Staff->>UI: Sửa lỗi (nếu có) & bấm "Nhập kho" → Xác nhận
    UI->>BL: ReceiveBooks(lines, receivedOn)
    BL->>DB: BEGIN TRANSACTION (Serializable)
    loop Từng dòng hợp lệ trong lô
        alt Là tựa mới
            BL->>DB: Kiểm tra chưa trùng Title (UPDLOCK) → INSERT Books(Title)
        else Là tựa có sẵn
            BL->>DB: Kiểm tra BookId tồn tại & IsActive=1
        end
        BL->>DB: INSERT hàng loạt N dòng BookCopies (Barcode='SL-'+GUID, AcquisitionDate)
    end
    BL->>DB: COMMIT TRANSACTION
    BL-->>UI: Thành công
    UI-->>Staff: Xóa lưới nhập & thông báo tổng số bản sách đã nhập kho
```

---

### 3.5. Ma trận Xử lý Ngoại lệ & Tình huống biên (Edge Cases & Exception Matrix)

| Tình huống biên / Ngoại lệ | Phản ứng nghiệp vụ của hệ thống |
|---|---|
| Hai thủ thư cho mượn **cùng 1 bản sách** tại cùng 1 thời điểm | Giao dịch `Serializable` + khóa `UPDLOCK, HOLDLOCK` + Unique Index `UX_LoanItems_ActiveCopy` đảm bảo chỉ 1 phiếu thành công; phiếu thứ 2 bị từ chối với thông báo *"Bản sách không sẵn sàng."* |
| Độc giả đạt giới hạn `MaxActiveLoans` nhưng vẫn yêu cầu mượn thêm | Từ chối lập phiếu và báo *"Độc giả đã đạt giới hạn mượn."* |
| Độc giả có thẻ hết hạn hoặc bị tạm khóa (`Suspended`) | Không xuất hiện trong danh sách chọn lập phiếu; nếu vẫn gọi trực tiếp tầng dịch vụ sẽ bị từ chối cả khi mượn sách lẫn khi đăng nhập/tra cứu tài khoản độc giả. |
| Thủ thư cố tình xóa NXB / Tác giả / Loại độc giả / Đầu sách đang được tham chiếu | Khóa ngoại SQL (`Error 547`) chặn xóa để bảo vệ toàn vẹn dữ liệu; hệ thống hiển thị thông báo tiếng Việt và hướng dẫn chuyển sang **Ngừng hoạt động**. |
| Sách trả về trong tình trạng **Hỏng (`Damaged`)** | Tự động đổi `CopyStatus` sang `Withdrawn` để bản sách đó không bị cho độc giả tiếp theo mượn nhầm. |
| Trong thao tác **Đổi trạng thái hàng loạt** hoặc **Nhập kho hàng loạt**, 1 bản ghi ở giữa bị lỗi / bị xóa bởi người khác | Toàn bộ transaction được `ROLLBACK` hoàn toàn (all-or-nothing), giữ nguyên trạng thái nhất quán và yêu cầu người dùng bấm **Làm mới**. |
| Nhân viên cố sửa/xóa bản ghi lịch sử trong `Loans` / `LoanItems` | Tầng giao diện ẩn nút Sửa/Xóa; tầng nghiệp vụ `SqlLibrary` tiếp tục chặn cứng để đảm bảo không ai sửa lịch sử mượn trả. |
| Độc giả đăng nhập thử gọi trực tiếp chức năng quản lý hoặc xem dữ liệu độc giả khác | `RequireStaff()` ném `UnauthorizedAccessException`; mọi câu lệnh `ReaderList()` đều ràng buộc `WHERE MemberId = @id` ở tầng SQL Server. |
