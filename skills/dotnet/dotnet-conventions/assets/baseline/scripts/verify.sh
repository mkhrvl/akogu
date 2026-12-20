#!/usr/bin/env sh
# The CI build stage. Integration tests need Docker and run separately.
set -eu
dotnet tool restore
dotnet csharpier check .
dotnet build __NAME__.slnx -c Release -p:TreatWarningsAsErrors=true
for project in tests/*.Tests.Unit/*.csproj tests/*.Tests.Architecture/*.csproj; do
  [ -f "$project" ] || continue
  dotnet test --project "$project" -c Release --no-build
done
