#!/usr/bin/env bash
# Exercise the installed baseline without modifying a consumer repository.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
skill="$here/../../skills/dotnet/dotnet-conventions"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
cd "$work"
"$skill/scripts/install-baseline.sh" "$work" Sample >/dev/null
tests=tests/Sample.Tests.Architecture
app=src/Sample.Web
mkdir -p "$app" src/Module
cat >global.json <<'JSON'
{"sdk":{"version":"10.0.100","rollForward":"latestFeature"},"test":{"runner":"Microsoft.Testing.Platform"}}
JSON
cat >Sample.slnx <<'XML'
<Solution>
  <Project Path="src/Sample.Web/Sample.Web.csproj" />
  <Project Path="src/Module/Module.csproj" />
  <Project Path="tests/Sample.Tests.Architecture/Sample.Tests.Architecture.csproj" />
</Solution>
XML
cat >"$app/Sample.Web.csproj" <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" />
    <PackageReference Include="ErrorOr" />
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <InternalsVisibleTo Include="Sample.Tests.Architecture" />
    <ProjectReference Include="../Module/Module.csproj" />
  </ItemGroup>
</Project>
XML
echo '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><InternalsVisibleTo Include="Sample.Tests.Architecture" /></ItemGroup></Project>' >src/Module/Module.csproj
echo 'namespace Module.Features; internal sealed class Marker;' >src/Module/Marker.cs
sed -i 's/typeof(Program).Assembly/typeof(Program).Assembly, typeof(Module.Features.Marker).Assembly/' "$tests/ApplicationCode.cs"
# Load SQL Server model metadata without connecting to a server.
sed -i '/<ItemGroup>/a\    <PackageVersion Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.15" />\n    <PackageVersion Include="ErrorOr" Version="2.1.1" />' Directory.Packages.props
sed -i '/throw new NotImplementedException(/,/);/c\        [new Sample.Web.Infrastructure.OrderContext()];' "$tests/PersistenceModelTests.cs"
cp "$here/Model.cs" "$app/"
cp "$here/Accepted.cs" "$app/"
echo 'namespace Sample.Web.Features; internal sealed class Generated;' >"$app/Tool.g.cs"
echo 'namespace Sample.Web.Features; internal sealed partial class Partial;' >"$app/Partial.Mapping.cs"
run_tests() {
  dotnet artifacts/bin/Sample.Tests.Architecture/debug/Sample.Tests.Architecture.dll
}
dotnet build -m:1 -p:UseSharedCompilation=false -p:TreatWarningsAsErrors=true
run_tests
echo 'namespace Sample.Tests.Architecture; internal static class RandomData { internal static Guid Id => Guid.NewGuid(); internal static DateTime Now => DateTime.UtcNow; }' >"$tests/RandomData.cs"
sed -i '/order.Property/d' "$app/Model.cs"
echo '@inject IServiceProvider Provider' >"$app/Page.razor"
cp "$here/Rejected.cs" "$app/"
echo 'namespace Sample.Web.Features; internal sealed class Misnamed;' >"$app/Wrong.cs"
echo 'namespace Sample.Tests.Architecture; public sealed class BadName { [Fact] public void Example() => Assert.True(true); }' >"$tests/BadName.cs"
sed -i 's/Module.Features/Module.Wrong/g' src/Module/Marker.cs "$tests/ApplicationCode.cs"
dotnet build -m:1 --no-restore -p:UseSharedCompilation=false >build.log || { cat build.log; exit 1; }
for api in Guid.NewGuid DateTime.UtcNow; do
  grep -E "RandomData.cs.*RS0030.*$api" build.log >/dev/null || { cat build.log; exit 1; }
done
# Exercise repository checks without restoring a rejected package or building an orphan.
sed -i '/<ItemGroup>/a\    <PackageVersion Include="AutoMapper" Version="15.0.0" />' Directory.Packages.props
touch src/Orphan.csproj
if run_tests >failures 2>&1; then
  echo 'Expected invalid examples to fail.' >&2
  exit 1
fi
# Every baseline test must identify a violation through its assertion, never crash.
sed -n 's/^    public void \([A-Za-z_]*\)().*/\1/p' "$tests"/*Tests.cs >rules
"$skill/scripts/list-enforced-rules.sh" | sed -n 's/^  //p' >remedies
"$skill/scripts/list-enforced-rules.sh" --tests >test-rules
grep -Fq 'Guid.NewGuid' test-rules
grep -Fq 'DateTime.UtcNow' test-rules
grep -Fq 'Fact and Theory' test-rules
if grep -Eq 'Task.Run|Members follow' test-rules; then exit 1; fi
"$skill/scripts/list-enforced-rules.sh" --summary >summary
sed 's/_/ /g;s/^/- /' rules >headings
grep -Fxv -f summary headings && exit 1
test -s rules
test "$(wc -l <rules)" -eq "$(wc -l <remedies)"
while read -r rule; do
  grep -Fq ".$rule [FAIL]" failures || { cat failures; echo "Missed $rule" >&2; exit 1; }
done <rules
while read -r remedy; do
  grep -Fq "$remedy" failures || { cat failures; echo "Missing diagnostic: $remedy" >&2; exit 1; }
done <remedies
for violation in Orders.AccidentalController InvalidRequest.Code IPort.GetOrders Repository.Get Repository.FromContext Domain.Code '  Module' 'Rejected.cs: BadCommandHandler' 'Rejected.cs: MisplacedHelper' 'Rejected.cs: InjectedLoggerEndpoint' Wrong.cs BadName.cs; do
  grep -Fq "$violation" failures || { cat failures; echo "Missing $violation" >&2; exit 1; }
done
echo 'Rejected examples detected.'
