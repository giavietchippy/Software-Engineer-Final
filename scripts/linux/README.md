# Linux deploy files

All Docker / systemd files for a **Linux server** are in **this folder** (`scripts/linux/`), not `scripts/`.

```bash
cd ~/work/Software-Engineer-Final/scripts/linux

cp saigonbite.env.example saigonbite.env
nano saigonbite.env   # passwords, SAIGONBITE_SEED_*, PublicBaseUrl

uname -m
# x86_64  → docker compose -f docker-compose.yml up -d --build
# aarch64 → docker compose -f docker-compose.arm.yml up -d --build

docker compose -f docker-compose.arm.yml up -d --build   # example on ARM
```

Full guide: [`docs/LINUX-HOSTING.md`](../../docs/LINUX-HOSTING.md)

If `scripts/linux` is missing on the server, update the repo:

```bash
cd ~/work/Software-Engineer-Final
git pull
```