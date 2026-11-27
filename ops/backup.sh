#!/usr/bin/env bash
# Sauvegarde quotidienne de la base AppCoiffure : mysqldump compressé, 7 jours conservés.
# Lancé par app-coiffure-backup.timer. Aucun mot de passe sur l'hôte : mysqldump utilise
# celui du conteneur MySQL (variable MYSQL_ROOT_PASSWORD de son environnement).
set -euo pipefail

CONTAINER="${CONTAINER:-app-coiffure-mysql}"
DATABASE="${DATABASE:-appcoiffure}"
BACKUP_DIR="${BACKUP_DIR:-/var/backups/app-coiffure}"
RETENTION_DAYS="${RETENTION_DAYS:-7}"

mkdir -p "$BACKUP_DIR"
chmod 700 "$BACKUP_DIR"

timestamp="$(date +%Y-%m-%d_%H%M%S)"
target="$BACKUP_DIR/$DATABASE-$timestamp.sql.gz"
partial="$target.partial"

# --single-transaction : copie cohérente sans bloquer l'application (tables InnoDB).
docker exec "$CONTAINER" sh -c \
  'exec mysqldump -uroot -p"$MYSQL_ROOT_PASSWORD" --single-transaction --routines --triggers "$0"' \
  "$DATABASE" | gzip -9 > "$partial"

# Un fichier vide ou corrompu ne doit jamais remplacer une bonne sauvegarde.
gzip -t "$partial"
mv "$partial" "$target"
chmod 600 "$target"

find "$BACKUP_DIR" -name "$DATABASE-*.sql.gz" -mtime +"$((RETENTION_DAYS - 1))" -delete
echo "Sauvegarde écrite : $target ($(du -h "$target" | cut -f1))"
