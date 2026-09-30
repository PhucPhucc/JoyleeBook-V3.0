
# BE
## Khi bắt đầu code (lần đầu)

- Tạo model(entity)
- chạy docker sql 
``` text
	docker compose up -d sqlserver // chạy container sql server, -d để chạy nền không chiếm terminal
	
	docker compose run -rm sql-init // chạy lệnh để tạo các database riêng (chạy cho cả các service mình không code)
	
	// sau này khi đã có database thì không cần chạy sql-init nữa   
```


- cập nhật database từ model

``` text
	dotnet ef migrations add Init 

	dotnet ef database update
```

- lúc này database đã có table giống với model
- tạo DTO (Create, Update... Response)
- tạo mapper 
- tạo repository
- tạo services
- khi tạo mới repo,service, mapper thì nhớ DI vào program.cs 


## Khi một người nhận service đã code trước đó

- đồng bộ database 

``` text
	dotnet ef database update
```

## Khi thêm chức năng cần chỉnh sửa DB

- chỉnh sửa model
- cập nhật db
``` text
	dotnet ef migrations add <Name-feature> // nó sẽ tạo thành 1 list kiểu Init -> Name-feature nên nếu có lỗi có thể rollback về DB cũ

	dotnet ef  database update // cập nhật db theo tính năng mới
```