#!/usr/bin/env bash
set -euo pipefail

PORTS=(5155 7260)
KILL=false

if [[ "${1:-}" == "--kill" ]]; then
  KILL=true
fi

for port in "${PORTS[@]}"; do
  if command -v lsof >/dev/null 2>&1; then
    PIDS=$(lsof -tiTCP:"$port" -sTCP:LISTEN || true)
  elif command -v ss >/dev/null 2>&1; then
    PIDS=$(ss -ltnp "sport = :$port" | awk 'NR>1 {print $6}' | sed -E 's/.*pid=([0-9]+).*/\1/' | grep -E '^[0-9]+$' || true)
  else
    echo "No supported tool found (need lsof or ss)."
    exit 1
  fi

  if [[ -z "${PIDS}" ]]; then
    echo "Port $port: free"
    continue
  fi

  if $KILL; then
    echo "Port $port in use, killing PIDs: ${PIDS}"
    echo "$PIDS" | xargs -r kill -9
  else
    echo "Port $port in use by PID(s): ${PIDS}"
  fi
done

echo "Done. Re-run the application with dotnet run --project ReelRoom --launch-profile http."
