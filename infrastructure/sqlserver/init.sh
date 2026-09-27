#!/usr/bin/env bash
set -euo pipefail
# Restrict SQLCMD substitution to characters safe in SQL literals and connection strings.
for key in MSSQL_SA_PASSWORD SERVICES_DB_PASSWORD; do
    value="${!key:-}"
    if [[ ! "$value" =~ ^[a-zA-Z0-9_!@#%-]{16,128}$ ]] || [[ ! "$value" =~ [A-Z] ]] || [[ ! "$value" =~ [a-z] ]] || [[ ! "$value" =~ [0-9] ]]; then
        echo "Invalid $key: use 16-128 allowed characters including uppercase, lowercase and digits." >&2
        exit 1
    fi
done
if [[ "${1:-}" == "--validate-only" ]]; then
    exit 0
fi
export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"
# SQL errors can include the expanded password from CREATE/ALTER LOGIN.
if ! /opt/mssql-tools18/bin/sqlcmd -S "${SQL_INIT_HOST:-sqlserver-db}" -U sa -C -b -l 5 -i /init/init.sql > /dev/null 2>&1; then
    echo "Database initialization failed. Check SQL availability, credentials and init.sql; SQL output is suppressed to protect secrets." >&2
    exit 1
fi
echo "Service databases and logins initialized successfully."
