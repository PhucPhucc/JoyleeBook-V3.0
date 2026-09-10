#!/usr/bin/env bash
set -euo pipefail
# Restrict SQLCMD substitution to characters safe in SQL literals and connection strings.
for key in MSSQL_SA_PASSWORD AUTHENTICATION_DB_PASSWORD SERIES_DB_PASSWORD CHAPTERS_DB_PASSWORD LIBRARY_DB_PASSWORD COMMUNITY_DB_PASSWORD NOTIFICATION_DB_PASSWORD; do
    value="${!key:-}"
    if [[ ! "$value" =~ ^[a-zA-Z0-9_!@#%-]{16,128}$ ]] || [[ ! "$value" =~ [A-Z] ]] || [[ ! "$value" =~ [a-z] ]] || [[ ! "$value" =~ [0-9] ]]; then
        echo "Invalid $key: use 16-128 allowed characters including uppercase, lowercase and digits." >&2
        exit 1
    fi
done
export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"
exec /opt/mssql-tools18/bin/sqlcmd -S sqlserver -U sa -C -b -i /init/init.sql

