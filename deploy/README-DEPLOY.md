# Деплой Diplom на VPS и привязка домена

Стек: **PostgreSQL** + **ASP.NET 8** (раздаёт API, SignalR и статику React из `wwwroot`) + **nginx** (HTTPS, домен).

## Автоматический скрипт (Ubuntu 22.04)

На **чистом** сервере с Ubuntu 22.04, от **root**:

1. Клонируй проект на сервер: `git clone <url> /opt/diplom` (или залей через `rsync`).
2. Выполни (подставь свой домен):

```bash
cd /opt/diplom
chmod +x deploy/bootstrap-ubuntu-22.sh
sudo DOMAIN=instance96357.waicore.network bash deploy/bootstrap-ubuntu-22.sh
```

Скрипт ставит Docker, nginx, поднимает `docker compose`, создаёт `.env` со случайными секретами, настраивает nginx (HTTP). Потом **вручную**:

```bash
certbot --nginx -d твой.домен
```

## 1. Домен и DNS

- У регистратора создай **A-запись**: `example.com` → публичный IP сервера.
- По желанию: `www` → тот же IP (или CNAME на `example.com`).

## 2. Сервер (Ubuntu 22.04+)

```bash
sudo apt update && sudo apt install -y docker.io docker-compose-plugin nginx certbot python3-certbot-nginx
sudo systemctl enable docker --now
```

## 3. Код на хост

```bash
cd /opt
sudo git clone <твой-репозиторий> diplom
cd diplom
```

Создай `.env` из примера:

```bash
cp .env.example .env
nano .env   # JWT_SECRET ≥ 32 символов, сильный POSTGRES_PASSWORD
```

Запуск:

```bash
sudo docker compose up -d --build
```

- API слушает **127.0.0.1:8080** (снаружи только через nginx).
- Миграции и сиды выполняются при старте приложения.
- Учётные записи по умолчанию: `Admin`/`Admin`, `Boss`/`Boss`, … (смени пароли после первого входа).

## 4. nginx + SSL (Let's Encrypt)

```bash
sudo cp deploy/nginx-diplom.conf.example /etc/nginx/sites-available/diplom
sudo nano /etc/nginx/sites-available/diplom   # замени example.com, раскомментируй ssl_* после certbot
sudo ln -sf /etc/nginx/sites-available/diplom /etc/nginx/sites-enabled/
sudo nginx -t && sudo systemctl reload nginx
sudo certbot --nginx -d example.com -d www.example.com
```

Certbot сам пропишет пути к сертификатам. Проверь, что в конфиге есть заголовки **`X-Forwarded-Proto`** и блок **`/hubs/`** с WebSocket — иначе SignalR не поднимется.

## 5. Переменные окружения (важно)

| Переменная | Описание |
|------------|----------|
| `ConnectionStrings__DefaultConnection` | Строка PostgreSQL (в compose уже настроена на сервис `postgres`) |
| `Jwt__Secret` | Секрет ≥ 32 символов, **никогда** не коммить |
| `Jwt__Issuer` / `Jwt__Audience` | Должны совпадать с тем, что при выпуске токена (по умолчанию `Diplom.API`) |
| `FileStorage__BasePath` | В Docker: `/app/uploads` (том `diplom_uploads`) |

## 6. Без Docker (вручную)

1. Установи .NET 8 runtime, PostgreSQL, nginx.
2. `cd client && npm ci && npm run build`
3. Скопируй `client/dist/*` в `src/Diplom.API/wwwroot/`
4. `dotnet publish src/Diplom.API -c Release -o /var/diplom`
5. Запуск: `ASPNETCORE_URLS=http://127.0.0.1:8080 dotnet Diplom.API.dll` (systemd unit по желанию)
6. nginx как в примере, `proxy_pass` на `127.0.0.1:8080`

## 7. Обновление версии

```bash
cd /opt/diplom
git pull
sudo docker compose up -d --build
```

---

**Безопасность:** закрой порт PostgreSQL снаружи (в `docker-compose.yml` уже `127.0.0.1:5432`). Регулярно обновляй систему и образы.
