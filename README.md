# GameBackendAPI - LAB 7 & 8 (ASP.NET Core .NET 10)

Project Backend phục vụ cho bài Lab 7, Lab 8 và ASM 2 (GAM106).

## Cấu trúc CSDL (6 bảng)
1. `Roles`: Phân quyền Admin / Player.
2. `Accounts`: Tài khoản người dùng, mã tài khoản chuyển khoản (`AccountCode`), số dư `Balance`.
3. `CharacterClasses`: Lớp nhân vật (Warrior, Mage, Archer) và các chỉ số gốc/tăng theo cấp.
4. `Characters`: Nhân vật của người chơi (Tên, cấp, HP, Công, Thủ).
5. `TopupPackages`: Các gói nạp tiền demo.
6. `TopupOrders`: Đơn nạp tiền chờ duyệt / đã duyệt / từ chối.

## Chạy ứng dụng
1. Cấu hình chuỗi kết nối MySQL trong `appsettings.json`.
2. Chạy lệnh:
   ```bash
   dotnet restore
   dotnet run
   ```
3. Truy cập Swagger UI tại: `http://localhost:5080/swagger`
