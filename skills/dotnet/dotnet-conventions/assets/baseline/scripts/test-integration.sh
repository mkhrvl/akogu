#!/usr/bin/env bash
# Runs integration tests from one project, waiting while another run on this machine holds the test lock.
#
#   ./scripts/test-integration.sh [<project>] [<dotnet test options>]
#
# <project> is the name before .Tests.Integration, needed only when the repository has several. Examples:
#   ./scripts/test-integration.sh --filter-class "Namespace.Type"
#   ./scripts/test-integration.sh Orders --filter-method "Namespace.Type.Method"
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."

if [[ "${1:-}" == -h || "${1:-}" == --help ]]; then
  sed -n '2,8s/^# \{0,1\}//p' "${BASH_SOURCE[0]}"
  exit 0
fi

name=
if (($# > 0)) && [[ "$1" != -* ]]; then
  name="$1"
  shift
fi

mapfile -t projects < <(
  git ls-files --cached --others --exclude-standard -- "*${name:+[./]$name}.Tests.Integration.csproj"
)
if ((${#projects[@]} != 1)); then
  echo "Name one integration test project. Found ${#projects[@]} matching '${name:-any}':" >&2
  git ls-files --cached --others --exclude-standard -- '*.Tests.Integration.csproj' |
    sed -E 's#.*/##; s#\.Tests\.Integration\.csproj$##; s#.*\.##; s#^#  #' >&2
  exit 2
fi

# Build before taking the lock, so a compile error or slow build does not hold up other runs.
dotnet build "${projects[0]}" --nologo --verbosity quiet

# --timeout only requests cancellation, so a hung host shutdown ignores it. The hang dump kills the process.
scripts/with-test-lock.sh dotnet test --project "${projects[0]}" --no-build --no-progress \
  --results-directory artifacts/test --report-xunit-trx \
  --hangdump --hangdump-timeout 10m --hangdump-type Heap \
  "$@"
