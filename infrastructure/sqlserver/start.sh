#!/usr/bin/env bash
set -euo pipefail

ready_file=/tmp/joyleebook-sql-initialized
rm -f "$ready_file"
bash /init/init.sh --validate-only

sql_pid=
init_pid=
cleanup() {
    local status=$?
    trap - EXIT TERM INT
    rm -f "$ready_file"
    if [[ -n "$init_pid" ]]; then
        kill -TERM "$init_pid" 2>/dev/null || true
        wait "$init_pid" 2>/dev/null || true
    fi
    if [[ -n "$sql_pid" ]]; then
        kill -TERM "$sql_pid" 2>/dev/null || true
        wait "$sql_pid" 2>/dev/null || true
    fi
    exit "$status"
}
trap cleanup EXIT
trap 'exit 143' TERM
trap 'exit 130' INT

/opt/mssql/bin/sqlservr &
sql_pid=$!
export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"
deadline=$((SECONDS + 180))
echo "Waiting for SQL Server before initializing service databases..."
# A connection to master can succeed while existing databases are still recovering.
# Wait for tempdb and all databases before running USE/ALTER statements in init.sql.
while ! /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -d tempdb -C -b -l 2 -t 2 -Q "IF EXISTS (SELECT 1 FROM sys.databases WHERE state <> 0) THROW 51000, 'Databases are still recovering', 1; SELECT 1;" > /dev/null 2>&1; do
    if ! kill -0 "$sql_pid" 2>/dev/null; then
        echo "SQL Server exited before initialization." >&2
        exit 1
    fi
    if (( SECONDS >= deadline )); then
        echo "SQL Server initialization timed out after 180 seconds." >&2
        exit 1
    fi
    sleep 1
done

remaining=$((deadline - SECONDS))
if (( remaining <= 0 )); then
    echo "SQL Server initialization timed out after 180 seconds." >&2
    exit 1
fi
SQL_INIT_HOST=localhost timeout --kill-after=5s "${remaining}s" bash /init/init.sh &
init_pid=$!
if wait "$init_pid"; then
    init_pid=
else
    status=$?
    init_pid=
    echo "SQL Server initialization failed or timed out (exit $status)." >&2
    exit "$status"
fi
touch "$ready_file"
echo "SQL Server is ready with all service databases."
wait "$sql_pid"
