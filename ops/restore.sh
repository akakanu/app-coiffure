#!/usr/bin/env bash
# Restauration d'une sauvegarde dans une base (par défaut une base de test, jamais la production).
#   sudo ./restore.sh /var/backups/app-coiffure/appcoiffure-AAAA-MM-JJ_HHMMSS.sql.gz [base_cible]
set -euo pipefail

BACKUP="${1:?Chemin de la sauvegarde .sql.gz attendu}"
TARGET_DB="${2:-appcoiffure_restauration}"
CONTAINER="${CONTAINER:-app-coiffure-mysql}"

if [[ "$TARGET_DB" == "appcoiffure" && "${CONFIRM:-}" != "oui" ]]; then
  echo "Restaurer par-dessus la base de production : relancer avec CONFIRM=oui." >&2
  exit 1
fi

gzip -t "$BACKUP"
docker exec "$CONTAINER" sh -c \
  'exec mysql -uroot -p"$MYSQL_ROOT_PASSWORD" -e "CREATE DATABASE IF NOT EXISTS \`$0\`"' "$TARGET_DB"
gunzip -c "$BACKUP" | docker exec -i "$CONTAINER" sh -c \
  'exec mysql -uroot -p"$MYSQL_ROOT_PASSWORD" "$0"' "$TARGET_DB"
docker exec "$CONTAINER" sh -c \
  'exec mysql -uroot -p"$MYSQL_ROOT_PASSWORD" -N -e "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = \"$0\""' \
  "$TARGET_DB" | xargs -I{} echo "Base $TARGET_DB restaurée : {} tables."
