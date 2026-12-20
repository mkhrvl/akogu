#!/usr/bin/env sh
# Rejects edits to migrations already on the shared branch, because a database may have applied them.
set -eu

base="${MIGRATION_BASE:-origin/main}"

# Before the first push no shared branch exists.
[ -n "$(git for-each-ref --count=1 refs/remotes)" ] || exit 0

git rev-parse --verify --quiet "$base^{commit}" >/dev/null || {
  echo "Cannot check migrations: $base does not exist. Fetch it, or set MIGRATION_BASE." >&2
  exit 1
}

changed=$(git diff --name-only --no-renames --diff-filter=MD "$(git merge-base "$base" HEAD)" HEAD -- \
  ':(glob)**/Migrations/*.cs' ':(exclude,glob)**/*ModelSnapshot.cs')

[ -z "$changed" ] && exit 0

printf '%s\n' "These migrations are already on $base. Correct deployed history with a new migration:" "$changed" >&2
[ "${ALLOW_MIGRATION_EDITS:-}" = 1 ] && exit 0
echo "If no database has applied them, push with ALLOW_MIGRATION_EDITS=1." >&2
exit 1
