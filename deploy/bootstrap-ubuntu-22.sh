#!/usr/bin/env bash
# Автоматизация деплоя на Ubuntu 22.04 (Docker + compose + nginx HTTP + приложение).
# Сначала клонируй репозиторий на сервер, затем из корня проекта:
#   cd /opt/diplom
#   sudo DOMAIN=твой.домен bash deploy/bootstrap-ubuntu-22.sh
#
# После скрипта: certbot --nginx -d твой.домен
# Файрвол: ufw allow OpenSSH && ufw allow 'Nginx Full' && ufw enable

set -euo pipefail

SCRIPT_PATH="${BASH_SOURCE[0]:-$0}"
REPO_ROOT="$(cd "$(dirname "$SCRIPT_PATH")/.." && pwd)"
DOMAIN="${DOMAIN:-}"
# По умолчанию — корень репозитория (где docker-compose.yml); иначе: INSTALL_DIR=/opt/diplom sudo -E ...
INSTALL_DIR="${INSTALL_DIR:-$REPO_ROOT}"

if [[ -z "$DOMAIN" ]]; then
  echo "Укажи домен, например:"
  echo "  sudo DOMAIN=instance96357.waicore.network bash deploy/bootstrap-ubuntu-22.sh"
  exit 1
fi

if [[ "${EUID:-}" -ne 0 ]]; then
  echo "Запусти от root: sudo bash deploy/bootstrap-ubuntu-22.sh"
  exit 1
fi

export DEBIAN_FRONTEND=noninteractive
apt-get update -qq
apt-get install -y -qq ca-certificates curl git nginx certbot python3-certbot-nginx openssl

# Docker Engine + compose plugin
if ! command -v docker &>/dev/null; then
  install -m 0755 -d /etc/apt/keyrings
  curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
  chmod a+r /etc/apt/keyrings/docker.asc
  echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu $(. /etc/os-release && echo "$VERSION_CODENAME") stable" > /etc/apt/sources.list.d/docker.list
  apt-get update -qq
  apt-get install -y -qq docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
  systemctl enable --now docker
fi

if [[ ! -f "$INSTALL_DIR/docker-compose.yml" ]]; then
  echo "Нет проекта в $INSTALL_DIR. Скопируй репозиторий туда или задай GIT_URL=..."
  exit 1
fi

cd "$INSTALL_DIR"

# .env с случайными секретами (если нет — не перезаписываем существующий)
if [[ ! -f .env ]]; then
  JWT_SECRET="$(openssl rand -base64 48 | tr -d '\n')"
  POSTGRES_PASSWORD="$(openssl rand -hex 24)"
  {
    echo "POSTGRES_PASSWORD=${POSTGRES_PASSWORD}"
    echo "JWT_SECRET=${JWT_SECRET}"
    echo "JWT_ISSUER=Diplom.API"
    echo "JWT_AUDIENCE=Diplom.API"
  } > .env
  echo "Создан .env с случайными POSTGRES_PASSWORD и JWT_SECRET."
fi

docker compose up -d --build

# nginx: только HTTP, certbot потом добавит HTTPS
TEMPLATE="$INSTALL_DIR/deploy/nginx.initial.conf.template"
if [[ ! -f "$TEMPLATE" ]]; then
  echo "Не найден $TEMPLATE"
  exit 1
fi

sed "s/__DOMAIN__/${DOMAIN}/g" "$TEMPLATE" > /etc/nginx/sites-available/diplom
ln -sf /etc/nginx/sites-available/diplom /etc/nginx/sites-enabled/diplom
rm -f /etc/nginx/sites-enabled/default
nginx -t
systemctl reload nginx

echo ""
echo "=== Готово ==="
echo "Проверка API: curl -sS http://127.0.0.1:8080/health"
curl -sS http://127.0.0.1:8080/health && echo "" || true
echo "Сайт по HTTP: http://${DOMAIN}/"
echo ""
echo "Дальше выпусти сертификат (интерактивно, укажешь email):"
echo "  certbot --nginx -d ${DOMAIN}"
echo ""
echo "Рекомендуется: ufw allow OpenSSH && ufw allow 'Nginx Full' && ufw enable"
