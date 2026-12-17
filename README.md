# ExamWeb

## Tài khoản và lớp học

- **Quản trị hệ thống** vào `/admin` để tạo tài khoản giáo viên. Trong **Lớp và học sinh**, Admin chọn một giáo viên để quản lý các lớp, hồ sơ học sinh và danh sách thành viên của từng lớp. **Bỏ khỏi lớp** chỉ gỡ tư cách thành viên.
- **Giáo viên** vào `/giao-vien` để quản lý lớp, học sinh, tài liệu, đề thi và kết quả của mình. Mỗi tài khoản học sinh thuộc một giáo viên.
- **Học sinh** vào `/hoc-sinh` bằng tài khoản được cấp và truy cập lớp hoặc đề được giao.

## Nâng cấp từ bản chỉ có một giáo viên

Ứng dụng áp dụng migration EF Core khi khởi động. Tài khoản Admin hiện tại tiếp tục đăng nhập vào khu vực quản trị. Khi tạo tài khoản giáo viên cho người quản lý dữ liệu cũ, chọn **Chuyển dữ liệu lớp học cũ cho giáo viên này**. Lớp, học sinh, đề thi, tài liệu và kết quả hiện có được chuyển trong cùng một giao dịch. Tùy chọn chỉ thực hiện được một lần. Trước khi chuyển, dữ liệu cũ vẫn ở trong cơ sở dữ liệu và tài khoản học sinh cũ chưa truy cập được.

Khi ứng dụng dùng một cơ sở dữ liệu mới, đặt `BootstrapAdmin__Username` và `BootstrapAdmin__Password` (ít nhất 12 ký tự) để tạo tài khoản quản trị đầu tiên.
