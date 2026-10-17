# CI/CD và quy trình nhánh

## Luồng nhánh

```
feature/<tên>  ──PR (squash)──>  dev  ──PR release (merge)──>  main  ──tự động──>  Deploy VPS
fix/<tên>      ──PR (squash)──>  dev
hotfix/<tên>   ──PR (merge)───────────────────────────────>  main, sau đó PR main → dev
```

- Không ai push thẳng vào `dev` hay `main`; mọi thay đổi đi qua Pull Request.
- Tạo nhánh từ `dev` mới nhất: `git switch dev && git pull && git switch -c feature/series-search`.
- PR vào `dev` dùng **Squash and merge**: tên PR trở thành commit trên `dev`, nên phải theo Conventional Commits: `feat(series): add search by tag`, `fix(auth): handle expired refresh token`. Loại hợp lệ: `feat fix refactor perf docs style test build ci chore revert`.
- Release: mở PR `dev → main`, dùng **Create a merge commit** (không squash, để `dev` và `main` không lệch lịch sử).
- Hotfix: nhánh `hotfix/<tên>` tạo từ `main`, PR vào `main`, sau đó mở PR `main → dev` để `dev` có bản sửa.

## CI (`.github/workflows/ci.yml`)

Chạy trên mọi PR vào `dev`/`main` và khi push lên hai nhánh này.

| Check | Nội dung |
|---|---|
| `Build & verify` | restore, build Release, `dotnet test`, kiểm tra mỗi service có migration khớp entity (`dotnet ef migrations has-pending-model-changes`), `docker compose config` |
| `Docker (<project>)` | build image của project có thay đổi (gồm EF migration bundle). Đổi `global.json`, `.config/`, `.dockerignore` hoặc `ci.yml` thì build tất cả |
| `Docker images` | gộp kết quả các job Docker thành một check cố định để ruleset yêu cầu |

`PR policy` (`.github/workflows/pr-policy.yml`):

| Check | Nội dung |
|---|---|
| `PR title` | PR vào `dev` phải có tên theo Conventional Commits |
| `Source branch` | PR vào `main` chỉ được từ `dev` hoặc `hotfix/*` |

Check `Build & verify` báo "Missing migration" nghĩa là entity/DbContext đã đổi nhưng chưa có migration; tạo migration mới theo `AGENTS.md`.

## Ruleset

File nguồn nằm ở `.github/rulesets/`. Áp dụng: **Settings → Rules → Rulesets → New ruleset → Import a ruleset** và chọn file JSON, hoặc qua API.

| | `dev` | `main` |
|---|---|---|
| Bắt buộc PR, cấm push thẳng | ✔ | ✔ |
| Số approve | 1 | 1 |
| Commit mới sau khi approve thì mất approve | ✔ | ✔ |
| Người push cuối không tự approve được | – | ✔ |
| Phải resolve hết comment review | ✔ | ✔ |
| Check bắt buộc | `Build & verify`, `Docker images`, `PR title` | `Build & verify`, `Docker images`, `Source branch` |
| Nhánh phải cập nhật với base trước khi merge | – | ✔ |
| Kiểu merge | squash, merge | merge |
| Cấm force push, cấm xóa nhánh | ✔ | ✔ |

Admin repo chỉ được bypass trong PR (merge khẩn cấp khi chưa đủ approve), không được push thẳng.

Repo private của tài khoản cá nhân cần GitHub Pro (miễn phí với GitHub Student Developer Pack) thì ruleset mới có hiệu lực; repo public thì không cần.

## Deploy (`.github/workflows/deploy.yml`)

Push vào `main` (trừ thay đổi chỉ ở tài liệu) hoặc bấm **Actions → Deploy → Run workflow**. Workflow SSH vào VPS và chạy `.github/scripts/deploy-vps.sh`: fast-forward code tới đúng commit, kiểm tra `.env` có đủ biến trong `.env.example`, build lần lượt từng image, `docker compose up -d`, đợi `/health/live` của gateway và frontend. Không đụng tới `.env` hay volume `sql-data`.

Deploy tắt mặc định. Bật một lần sau khi VPS đã cài theo `docs/Deploy.md`:

1. Trên VPS, tạo user/key riêng cho deploy (user cần quyền chạy `docker`), thêm public key vào `~/.ssh/authorized_keys`.
2. Lấy known hosts từ máy đã tin cậy: `ssh-keyscan -t ed25519 <ip-vps>`; đối chiếu fingerprint với VPS.
3. **Settings → Environments → New environment** tên `production`; có thể thêm *Required reviewers* để mỗi lần deploy cần người duyệt.
4. Trong environment `production` (hoặc **Settings → Secrets and variables → Actions**) thêm:

| Loại | Tên | Giá trị |
|---|---|---|
| Secret | `VPS_HOST` | IP hoặc tên miền VPS |
| Secret | `VPS_USER` | user SSH deploy |
| Secret | `VPS_SSH_KEY` | private key của user deploy |
| Secret | `VPS_KNOWN_HOSTS` | output của `ssh-keyscan` ở bước 2 |
| Variable | `VPS_APP_DIR` | thư mục repo trên VPS, mặc định `~/joyleebook` |
| Variable | `PUBLIC_WEB_URL` | ví dụ `https://joyleebook.duckdns.org` (tùy chọn) |
| Variable | `PUBLIC_API_URL` | ví dụ `https://api.joyleebook.duckdns.org` (tùy chọn) |

5. Thêm repository variable `DEPLOY_ENABLED` = `true`.

Thêm biến mới vào `.env.example` thì phải thêm vào `.env` trên VPS trước khi merge vào `main`, nếu không deploy dừng lại và in tên biến thiếu.
