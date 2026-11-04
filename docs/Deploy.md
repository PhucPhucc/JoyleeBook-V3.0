## Kiến trúc khi deploy

```
Trình duyệt ──HTTPS──> Caddy (port 80/443 trên VM)
                         ├─ <domain>        → 127.0.0.1:5080 (frontend - Blazor Server, app Public)
                         ├─ admin.<domain>  → 127.0.0.1:5082 (admin - Blazor Server, app Admin)
                         └─ api.<domain>    → 127.0.0.1:5081 (gateway - YARP)
                                                  └─> các API ─> SQL Server (container)
```

Chỉ Caddy mở ra Internet. Frontend, admin, gateway và SQL Server chỉ bind `127.0.0.1`; các API không publish port, chỉ nằm trong mạng Docker.

---

## 1. Tạo `.env`

```sh
if [ -e .env ]; then echo ".env đã tồn tại, bỏ qua"; else
gen() { echo "$(tr -dc 'A-Za-z0-9' </dev/urandom | head -c 29)Aa1"; }
cat > .env <<EOF
COMPOSE_FILE=docker-compose.yml:docker-compose.vps.yml
MSSQL_SA_PASSWORD=$(gen)
SERVICES_DB_PASSWORD=$(gen)
JWT_SIGNING_KEY=$(gen)$(gen)
GATEWAY_TRUST_KEY=$(gen)$(gen)
RABBITMQ_USER=joyleebook
RABBITMQ_PASSWORD=$(gen)
ADMIN_USERNAME=admin
ADMIN_PASSWORD=
CLOUDINARY_CLOUD_NAME=
CLOUDINARY_API_KEY=
CLOUDINARY_API_SECRET=
EOF
chmod 600 .env; fi
nano .env
```

- `if [ -e .env ]`: không bao giờ ghi đè `.env` đã có, tránh mất secret đang dùng với database hiện tại.
- `gen`: sinh chuỗi ngẫu nhiên chỉ gồm chữ và số, thêm `Aa1` ở cuối. `infrastructure/sqlserver/init.sh` yêu cầu password SQL dài 16–128 ký tự, có chữ hoa, chữ thường, số và chỉ dùng `a-zA-Z0-9_!@#%-`, nên **không dùng** `openssl rand -base64` (sinh ra `+` và `/`).
- `chmod 600`: chỉ user hiện tại đọc được file.
- `nano .env`: tự điền các giá trị còn trống (lưu bằng `Ctrl+O`, `Enter`, thoát bằng `Ctrl+X`).

| Biến | Ý nghĩa |
|---|---|
| `COMPOSE_FILE` | Mọi lệnh `docker compose` tự gộp thêm `docker-compose.vps.yml`, không cần gõ `-f`. |
| `MSSQL_SA_PASSWORD` | Mật khẩu tài khoản quản trị `sa`, chỉ dùng cho quản trị. |
| `SERVICES_DB_PASSWORD` | Mật khẩu chung của các SQL login service; mỗi login chỉ truy cập database của mình. |
| `JWT_SIGNING_KEY` | Khóa ký/xác thực JWT. Lộ khóa này thì có thể giả mạo token. |
| `GATEWAY_TRUST_KEY` | Khóa để các API nhận biết request đi qua Gateway. Bắt buộc, tối thiểu 32 byte, khác `JWT_SIGNING_KEY`; Gateway không khởi động nếu thiếu. |
| `RABBITMQ_USER`, `RABBITMQ_PASSWORD` | Tài khoản RabbitMQ cho hàng đợi tương tác (Analytics). Bắt buộc có `RABBITMQ_PASSWORD`; chỉ áp dụng khi volume `rabbitmq-data` được tạo lần đầu. VM đã có `.env` cũ thì thêm hai dòng này trước khi deploy bản có Analytics. |
| `ADMIN_USERNAME`, `ADMIN_PASSWORD` | Tài khoản admin để đăng nhập web. **Bắt buộc điền** `ADMIN_PASSWORD` khi có `ADMIN_USERNAME`, nếu không service `authentication` không khởi động. |
| `CLOUDINARY_*` | Thông tin Cloudinary cho Media API (upload ảnh bìa/avatar). Để trống thì upload trả 503. |

Không dùng ký tự `$` trong giá trị `.env` vì Compose hiểu đó là biến. Không commit hay chia sẻ `.env`.

---

## 2. Tên miền

### DuckDNS

1. Đăng nhập https://www.duckdns.org bằng Google/GitHub.
2. Tạo subdomain, ví dụ `joyleebook` → `joyleebook.duckdns.org`.
3. Nhập IP tĩnh của VM vào **current ip** → **update ip**.

DuckDNS tự trỏ các tên con (ví dụ `api.joyleebook.duckdns.org`, `admin.joyleebook.duckdns.org`) về cùng IP. IP của VM là IP tĩnh nên không cần script tự cập nhật.

Nếu dùng tên miền riêng, tạo 3 bản ghi **A**: `@`, `api` và `admin`, cùng trỏ về IP của VM.

```sh
DOMAIN=joyleebook.duckdns.org
WEB=$DOMAIN
API=api.$DOMAIN
ADMIN=admin.$DOMAIN
getent hosts $WEB $API $ADMIN
```

Đặt biến cho các bước sau và kiểm tra DNS: cả ba dòng phải ra IP của VM. Biến shell mất khi thoát SSH, cần đặt lại nếu đăng nhập lại.

Chưa có tên miền thì có thể dùng tạm sslip.io (`203.0.113.10` → `203-0-113-10.sslip.io`):

```sh
IP=$(curl -s -H "Metadata-Flavor: Google" http://metadata.google.internal/computeMetadata/v1/instance/network-interfaces/0/access-configs/0/external-ip)
WEB=${IP//./-}.sslip.io
API=api.${IP//./-}.sslip.io
ADMIN=admin.${IP//./-}.sslip.io
```

Lệnh `curl` lấy IP public của VM từ metadata server của GCP.

---

## 6. `docker-compose.vps.yml`

`docker-compose.yml` dành cho máy dev và hardcode `localhost`. Thay vì sửa file gốc (gây conflict khi `git pull`), tạo file ghi đè riêng cho VM:

```sh
cat > docker-compose.vps.yml <<EOF
x-dotnet-env: &dotnet-env
  DOTNET_gcServer: "0"
  ASPNETCORE_ENVIRONMENT: Production

services:
  sqlserver-db:   { restart: unless-stopped }
  authentication: { environment: *dotnet-env, restart: unless-stopped }
  series:         { environment: *dotnet-env, restart: unless-stopped }
  chapters:       { environment: *dotnet-env, restart: unless-stopped }
  library:        { environment: *dotnet-env, restart: unless-stopped }
  community:      { environment: *dotnet-env, restart: unless-stopped }
  notification:   { environment: *dotnet-env, restart: unless-stopped }
  media:          { environment: *dotnet-env, restart: unless-stopped }
  user:           { environment: *dotnet-env, restart: unless-stopped }
  export:         { environment: *dotnet-env, restart: unless-stopped }
  analytics:      { environment: *dotnet-env, restart: unless-stopped }
  rabbitmq:       { restart: unless-stopped }
  gateway:
    restart: unless-stopped
    environment:
      <<: *dotnet-env
      Frontend__Origin: https://$WEB
  frontend:
    restart: unless-stopped
    environment: &frontend-env
      <<: *dotnet-env
      Apps__PublicUrl: https://$WEB
      Apps__AdminUrl: https://$ADMIN
  admin:
    restart: unless-stopped
    environment: *frontend-env
EOF
docker compose config --quiet && echo "Cấu hình OK"
```

| Cấu hình | Ý nghĩa |
|---|---|
| `DOTNET_gcServer: "0"` | Dùng Workstation GC thay cho Server GC, giảm đáng kể RAM mỗi container .NET. |
| `restart: unless-stopped` | Container tự khởi động lại khi crash hoặc khi VM reboot. |
| `ASPNETCORE_ENVIRONMENT: Production` (mọi service .NET) | `docker-compose.yml` đặt Development cho máy dev; trên VPS phải ghi đè thành Production để frontend hiện trang `/Error` thay vì stack trace, bật HSTS, tắt seed dữ liệu demo, và đặc biệt là tắt Swagger: Gateway chỉ nạp route `/docs/<service>/swagger/...` khi chạy Development, còn API chỉ bật Swagger khi `app.Environment.IsDevelopment()`. |
| `Apps__PublicUrl`, `Apps__AdminUrl` | URL công khai của app Public và Admin, dùng cho link qua lại giữa hai app (menu Quản trị, link hồ sơ, link nội dung bị báo cáo). |
| `Frontend__Origin` | Origin duy nhất được Gateway cho phép CORS; phải khớp chính xác URL frontend trên trình duyệt, không có `/` ở cuối. |
| `docker compose config --quiet` | Kiểm tra cú pháp và biến của các file Compose sau khi gộp. |

Chỉ chạy **một** container `frontend` và **một** container `admin`. Cookie đăng nhập (`JoyleeBook.Public.Session`, `JoyleeBook.Admin.Session`) chỉ chứa khóa phiên; token và mã đăng nhập dùng một lần nằm trong bộ nhớ tiến trình (`SessionStore`, `LoginCodeStore`). Restart/redeploy container thì người dùng phải đăng nhập lại; chạy nhiều bản sau load balancer thì request tới bản không có phiên sẽ bị coi là chưa đăng nhập. Muốn scale ngang phải chuyển hai store này sang `IDistributedCache` (ví dụ Redis) trước. Cookie có cờ `Secure` khi request là HTTPS hoặc Caddy gửi `X-Forwarded-Proto: https`.

Không đặt tên `docker-compose.override.yml` vì Compose tự nạp file đó cả trên máy dev. Khi `main` thêm service API mới, thêm một dòng tương ứng vào file này.

---

## 7. Build và chạy

### build image
```sh
for s in $(docker compose config --services); do docker compose build "$s" || break; done
```

Build image lần lượt từng service. Build song song toàn bộ trên máy 4GB dễ hết RAM. `|| break` dừng ngay khi một service build lỗi. Lần đầu mất khoảng 15–30 phút.

### chạy container
```sh
docker compose up -d
```

Chạy stack ở chế độ nền theo thứ tự phụ thuộc:

1. `sqlserver-db` khởi động và chạy `init.sh` tạo database, login, user cho từng service.
2. Các job `*-migrations` áp dụng migration EF Core rồi thoát với mã 0; các API chạy Development tự seed dữ liệu demo khi khởi động (`demo.reader`/`demo.author`/`demo.admin`, mật khẩu `DemoPassword123@`).
3. `sqlserver` là bước điều phối, chỉ hoàn tất khi mọi job migration thành công.
4. Các API, `gateway` và `frontend` khởi động sau đó.

```sh
docker compose ps -a
```

Các job `*-migrations` và `sqlserver` phải ở trạng thái `Exited (0)` (bình thường); các service còn lại phải `Up`.

```sh
docker compose logs <service> --tail 50
docker stats --no-stream
free -h
```

Xem log khi một service lỗi; xem RAM/CPU từng container và RAM tổng của VM.

---

## 8. Caddy: reverse proxy và HTTPS

```sh
sudo apt install -y caddy
sudo tee /etc/caddy/Caddyfile >/dev/null <<EOF
$WEB {
    reverse_proxy 127.0.0.1:5080
}
$API {
    reverse_proxy 127.0.0.1:5081
}
$ADMIN {
    reverse_proxy 127.0.0.1:5082
}
EOF
sudo systemctl reload caddy
```

Caddy:

- tự xin và gia hạn chứng chỉ HTTPS miễn phí từ Let's Encrypt cho từng tên miền trong `Caddyfile`;
- chuyển request tới đúng container theo tên miền: web → frontend (5080), admin → admin (5082), api → gateway (5081);
- hỗ trợ sẵn WebSocket, cần thiết cho Blazor Server.

`systemctl reload` đọc lại cấu hình mà không ngắt kết nối đang mở. Lần đầu xin chứng chỉ có thể mất 10–30 giây.

---

## 9. Kiểm tra

```sh
curl -s https://$API/health/live
curl -s https://$WEB/health/live
curl -s https://$ADMIN/health/live
curl -sI https://$WEB | head -1
```

- Hai lệnh đầu mong đợi `{"status":"Healthy"}`: gateway, frontend và HTTPS đều hoạt động.
- Lệnh cuối mong đợi `HTTP/2 200`: frontend phục vụ được trang.

Trên trình duyệt:

1. Mở `https://<domain>`: có ổ khóa HTTPS, không cảnh báo chứng chỉ.
2. Đăng nhập bằng `ADMIN_USERNAME` / `ADMIN_PASSWORD`, thử vài trang và nút bấm.
3. `F12 → Network → WS`: kết nối `_blazor?id=...` có trạng thái **101**; tab **Console** không có lỗi WebSocket hay CORS.

---

## Xử lý sự cố

| Triệu chứng | Nguyên nhân thường gặp | Cách xử lý |
|---|---|---|
| `curl` trả rỗng, trình duyệt báo lỗi kết nối/chứng chỉ | `Caddyfile` không có tên miền đang truy cập, hoặc DNS chưa trỏ đúng | `cat /etc/caddy/Caddyfile`, `getent hosts <domain>`, `sudo journalctl -u caddy --no-pager -n 40` |
| `502 Bad Gateway` | Container frontend/gateway chưa chạy | `docker compose ps -a`, `docker compose logs frontend gateway --tail 50` |
| Vẫn mở được `/docs/<service>/swagger/index.html` | `docker-compose.vps.yml` chưa ghi đè `ASPNETCORE_ENVIRONMENT: Production` cho `gateway` và các API, nên Gateway vẫn nạp `appsettings.Development.json` | Thêm `ASPNETCORE_ENVIRONMENT: Production` vào anchor `x-dotnet-env`, `docker compose up -d gateway series chapters library community notification user media export analytics`, rồi kiểm tra lại `docker compose exec gateway printenv ASPNETCORE_ENVIRONMENT` |
| Trang tải được nhưng bấm không phản hồi | Frontend không gọi được Gateway (`Gateway__BaseUrl` sai hoặc gateway chưa chạy) | `docker compose logs frontend --tail 50`, `docker compose config \| grep Gateway__BaseUrl` |
| Job migration `Exited (1)` hoặc `authentication` restart liên tục | Password SQL sai định dạng, hoặc có `ADMIN_USERNAME` mà thiếu `ADMIN_PASSWORD` | `docker compose logs <tên-job> --tail 50`, sửa `.env`, chạy lại `docker compose up -d` |
| Build bị kill | Hết RAM | Kiểm tra swap bằng `free -h`; build lần lượt từng service như bước 7 |

### Đổi tên miền

```sh
OLD=203-0-113-10.sslip.io      # tên miền cũ
NEW=joyleebook.duckdns.org     # tên miền mới
getent hosts $NEW api.$NEW
sed -i "s/$OLD/$NEW/g" docker-compose.vps.yml
sudo sed -i "s/$OLD/$NEW/g" /etc/caddy/Caddyfile
grep Origin docker-compose.vps.yml; cat /etc/caddy/Caddyfile
docker compose up -d
sudo systemctl reload caddy
```

- `sed -i "s/$OLD/$NEW/g"`: thay mọi chỗ tên miền cũ bằng tên miền mới ngay trong file. Phải sửa **cả hai** file: Compose (CORS và URL public) và Caddyfile (HTTPS và định tuyến).
- `grep`/`cat`: xác nhận không còn tên miền cũ.
- `docker compose up -d`: tạo lại `gateway` và `frontend` vì biến môi trường thay đổi (phải thấy `Recreated`).

---

## Vận hành

### Cập nhật code mới từ `main`

```sh
cd ~/joyleebook && git pull
for s in $(docker compose config --services); do docker compose build "$s" || break; done
docker compose up -d
```

`git pull` lấy code mới; vòng `for` build lại image; `up -d` chỉ tạo lại container có image hoặc cấu hình thay đổi và chạy migration mới. Dữ liệu trong volume `sql-data` được giữ nguyên.

Sau khi pull, so sánh `.env.example` với `.env` để thêm biến mới, và thêm service API mới (nếu có) vào `docker-compose.vps.yml`. Bản thêm Analytics cần `RABBITMQ_USER`/`RABBITMQ_PASSWORD` trong `.env` (script deploy dừng nếu thiếu) và hai dòng `analytics`, `rabbitmq` trong file ghi đè; RabbitMQ dùng thêm khoảng 150 MB RAM, cổng 5672/15672 chỉ bind `127.0.0.1`:

```sh
diff <(grep -o '^[A-Z_]*=' .env.example | sort) <(grep -o '^[A-Z_]*=' .env | sort)
```

Lệnh này chỉ so sánh tên biến, không in giá trị secret. Dòng bắt đầu bằng `<` là biến có trong `.env.example` nhưng chưa có trong `.env`.

### Lệnh hằng ngày

```sh
docker compose ps -a                      # trạng thái container
docker compose logs -f gateway frontend   # theo dõi log trực tiếp (Ctrl+C để thoát)
docker compose restart <service>          # khởi động lại một service
docker compose stop                       # dừng stack, giữ container và dữ liệu
docker compose up -d                      # chạy lại stack
docker system df                          # dung lượng image/volume đang dùng
docker image prune -f                     # xóa image cũ không còn dùng sau khi build lại
```

### Không được làm

- **Không chạy `docker compose down -v`**: `-v` xóa volume `sql-data`, mất toàn bộ database.
- Không ghi đè `.env` đang dùng: password SQL đã ghi vào volume, đổi password sẽ làm service không kết nối được database.
- Không commit hoặc chia sẻ `.env`, private key SSH hay deploy key.

### Chi phí GCP

- Stop VM vẫn tính tiền ổ đĩa và IP tĩnh. Muốn ngừng hoàn toàn phải xóa VM và release IP (backup database trước).
- Khi credit hết hoặc hết hạn mà chưa nâng cấp tài khoản, tài nguyên bị dừng.
- Theo dõi trong **Billing → Budgets & alerts**.
