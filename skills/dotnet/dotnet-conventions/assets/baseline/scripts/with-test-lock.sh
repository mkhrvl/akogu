#!/usr/bin/env bash
# Runs a command that starts test containers, one at a time across every repository on this machine.
# Every repository must use the same lock path.
set -euo pipefail

lock="/tmp/dotnet-container-tests-$UID.lock"

# Git Bash on Windows has no flock.
command -v flock >/dev/null || exec "$@"

exec 9>>"$lock"
if ! flock --nonblock 9; then
  echo "Waiting for another integration test run to finish: $(cat "$lock")" >&2
  flock 9
fi
echo "$PWD, started $(date +%H:%M)" >"$lock"

# Build servers can outlive the tests, so they must not inherit the lock.
"$@" 9>&-
