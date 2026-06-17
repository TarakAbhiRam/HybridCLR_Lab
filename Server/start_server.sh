#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

cleanup() {
	if [[ -n "${STATIC_PID:-}" ]] && kill -0 "$STATIC_PID" >/dev/null 2>&1; then
		kill "$STATIC_PID" >/dev/null 2>&1 || true
	fi
	if [[ -n "${ADMIN_PID:-}" ]] && kill -0 "$ADMIN_PID" >/dev/null 2>&1; then
		kill "$ADMIN_PID" >/dev/null 2>&1 || true
	fi
}

trap cleanup EXIT INT TERM

echo "[server] Content server: http://127.0.0.1:8000"
python3 -m http.server 8000 --bind 127.0.0.1 --directory Server &
STATIC_PID=$!

echo "[server] Admin server:   http://127.0.0.1:8001"
python3 Server/admin.py &
ADMIN_PID=$!

wait "$STATIC_PID" "$ADMIN_PID"
