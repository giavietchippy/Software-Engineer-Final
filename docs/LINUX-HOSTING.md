# SaigonBite on a Linux server

Run **SaigonBite.Web** on Ubuntu/Debian (or any Linux with .NET 8) behind **nginx** and **SQL Server**.

## What you need

| Piece | Notes |
|--------|--------|
| **.NET 8 ASP.NET runtime** | `https://dotnet.microsoft.com/download/dotnet/8.0` |
| **SQL Server** | Azure SQL, managed instance, or Docker (`mcr.microsoft.com/mssql/server:2022-latest`) |
| **HTTPS** | Let's Encrypt on nginx; Kestrel listens on HTTP locally |
| **Seed passwords** | All eight `SAIGONBITE_SEED_*_PASSWORD` variables in Production (see README) |

## Quick start (Docker Compose)

Check the CPU first (especially on a **second machine** / VPS / Mac):

```bash
chmod +x scripts/linux/check-host.sh
./scripts/linux/check-host.sh
```

On the server:

```bash
cd scripts/linux
cp saigonbite.env.example saigonbite.env
# Edit saigonbite.env — SQL password, PublicBaseUrl, seed passwords
```

| Host CPU | Compose file |
|----------|----------------|
| **x86_64** (typical VPS) | `docker compose -f docker-compose.yml up -d --build` |
| **ARM64** (aarch64, Apple Silicon) | `docker compose -f docker-compose.arm.yml up -d --build` |
| **ARM** but DB is remote | `docker compose -f docker-compose.web-only.yml up -d --build` |

Run from `scripts/linux` (paths inside the files are relative to repo root via `context: ../..`).

### `exec format error` on SQL Server

```text
exec /opt/mssql/bin/launch_sqlservr.sh: exec format error
```

Microsoft’s **`mcr.microsoft.com/mssql/server`** image is **amd64 only**. Docker pulled it on an **ARM** host, so the SQL binary cannot run.

**Fix (pick one):**

1. **ARM native:** `docker compose -f scripts/linux/docker-compose.arm.yml …` (uses **Azure SQL Edge**, compatible enough for SaigonBite).
2. **Remote DB:** use **web-only** compose and set `ConnectionStrings__SaigonBite` to SQL Server on an **x86_64** Windows/Linux host or **Azure SQL**.
3. **x86_64 VPS:** use default `docker-compose.yml` (already sets `platform: linux/amd64`). On ARM Mac, that uses emulation (slower); prefer **arm** compose instead.

After switching compose files, remove the broken volume once:

```bash
docker compose -f docker-compose.yml down
docker volume rm saigonbite_sqldata 2>/dev/null || true
# then start with the correct -f file
```

App: `http://SERVER_IP:8080` (put nginx + TLS in front for production).

First run with migrations:

```bash
SAIGONBITE_APPLY_MIGRATIONS=1 docker compose -f scripts/linux/docker-compose.yml up -d --build
```

## Manual publish (no Docker)

From your build machine (or the server with SDK):

```bash
./scripts/linux/publish.sh
```

Copy `dist/linux/saigonbite/` to the server (e.g. `/opt/saigonbite`).

On the server:

```bash
sudo cp scripts/linux/saigonbite.service /etc/systemd/system/
sudo cp scripts/linux/saigonbite.env.example /etc/saigonbite/saigonbite.env
sudo nano /etc/saigonbite/saigonbite.env   # connection string, passwords, PublicBaseUrl
sudo systemctl daemon-reload
sudo systemctl enable --now saigonbite
sudo journalctl -u saigonbite -f
```

## Environment variables

| Variable | Purpose |
|----------|---------|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ASPNETCORE_URLS` | e.g. `http://127.0.0.1:8080` (nginx proxies to this) |
| `ConnectionStrings__SaigonBite` | SQL connection (overrides `appsettings.Production.json`) |
| `Payments__PublicBaseUrl` | Public `https://your-domain` for MoMo/VNPay/PayPal return URLs |
| `Payments__Mode` | `Mock` or `Live` |
| `SAIGONBITE_SEED_ADMIN_PASSWORD` | … and the other seven `SAIGONBITE_SEED_*` keys (README) |
| `SAIGONBITE_DATAPROTECTION_PATH` | Persist auth/checkout tickets across restarts (default `/var/lib/saigonbite/dataprotection` on Linux Production) |
| `SAIGONBITE_APPLY_MIGRATIONS` | `1` to run EF migrations on startup (handy for first deploy; optional after that) |

## nginx (HTTPS example)

See `scripts/linux/nginx-saigonbite.conf`. After Certbot:

```bash
sudo ln -sf /path/to/repo/scripts/linux/nginx-saigonbite.conf /etc/nginx/sites-available/saigonbite
sudo ln -sf /etc/nginx/sites-available/saigonbite /etc/nginx/sites-enabled/
sudo nginx -t && sudo systemctl reload nginx
```

## Uploads and APK

User uploads live under `wwwroot/uploads/`. Keep that directory on a volume or backup path when redeploying.

The phone APK at `wwwroot/downloads/saigonbite.apk` is optional; build it on Windows and copy over if needed.

## Payments on a public server

Unlike localhost dev, a real domain can use **Live** mode with gateway sandboxes or production keys. Set `Payments__PublicBaseUrl` to your public **https** origin (same host nginx serves). See `scripts/LIVE-PAYMENTS.txt`.

## Windows vs Linux

| | Windows (dev) | Linux (server) |
|---|---------------|----------------|
| Start | `scripts\run-web.cmd` | `systemd` or Docker |
| Database | LocalDB | SQL Server |
| Migrations | Auto in Development | `SAIGONBITE_APPLY_MIGRATIONS=1` or `dotnet ef database update` |
| Phones on Wi‑Fi | LAN banner in console | Use public URL or VPN |