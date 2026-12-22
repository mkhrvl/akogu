#!/usr/bin/env bash
# The CI build stage. --all adds the integration tests, which need Docker.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."

case "${1:-}" in
  "" | --all) ;;
  *)
    echo "Usage: ./scripts/verify.sh [--all]" >&2
    exit 2
    ;;
esac

dotnet tool restore
dotnet csharpier check .
dotnet build __NAME__.slnx -c Release -p:TreatWarningsAsErrors=true
for project in tests/*.Tests.Unit/*.csproj tests/*.Tests.Architecture/*.csproj; do
  [[ -f "$project" ]] || continue
  dotnet test --project "$project" -c Release --no-build --results-directory artifacts/test --report-xunit-trx
done

if [[ "${1:-}" == --all ]]; then
  for project in tests/*.Tests.Integration/*.csproj; do
    [[ -f "$project" ]] || continue
    name="$(basename "$project" .Tests.Integration.csproj)"
    scripts/test-integration.sh "${name##*.}"
  done
fi
