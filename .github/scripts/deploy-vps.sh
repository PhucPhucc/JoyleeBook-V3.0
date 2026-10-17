#!/usr/bin/env bash
# Runs on the VPS over SSH from .github/workflows/deploy.yml.
# Usage: deploy-vps.sh <app-dir> <commit-sha>
# Follows docs/Deploy.md: build images one by one (4 GB RAM), then `docker compose up -d`.
# Never touches .env or the sql-data volume.
set -euo pipefail

app_dir="${1/#\~/$HOME}"
sha="$2"

cd "$app_dir"

echo "==> Updating code to $sha"
git fetch --prune origin main
git checkout main
# Refuses to deploy if the VPS checkout has local commits or edits that diverge from main.
git merge --ff-only "$sha"

echo "==> Checking .env has every variable from .env.example"
missing=$(comm -23 \
  <(grep -o '^[A-Z_][A-Z0-9_]*=' .env.example | sort -u) \
  <(grep -o '^[A-Z_][A-Z0-9_]*=' .env | sort -u))
if [[ -n "$missing" ]]; then
  echo "Missing variables in .env (add them on the VPS, then rerun Deploy):"
  echo "$missing"
  exit 1
fi

docker compose config --quiet

echo "==> Building images"
for service in $(docker compose config --services); do
  docker compose build "$service"
done

echo "==> Starting stack"
docker compose up -d
docker compose ps -a

echo "==> Waiting for gateway and frontend"
for url in http://127.0.0.1:5081/health/live http://127.0.0.1:5080/health/live; do
  for attempt in $(seq 1 30); do
    if curl -fsS "$url" >/dev/null; then
      echo "OK $url"
      break
    fi
    if [[ "$attempt" == 30 ]]; then
      echo "Health check failed: $url"
      docker compose ps -a
      exit 1
    fi
    sleep 5
  done
done

docker image prune -f >/dev/null
echo "==> Deployed $(git rev-parse --short HEAD)"
