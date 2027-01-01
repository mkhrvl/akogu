#!/usr/bin/env bash
# Prints the rules the baseline enforces, read from the checks themselves.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../assets/baseline"

mode=${1:---all}
case "$mode" in
  --all|--summary|--tests) ;;
  *) echo "usage: $0 [--summary|--tests|--all]" >&2; exit 2 ;;
esac

files=(BannedSymbols.txt BannedSymbols.Clock.txt)
if [[ $mode == --tests ]]; then
  files=(BannedSymbols.Clock.txt)
fi
echo "Banned APIs"
awk -F';' '{
  api = $1
  sub(/^[A-Z]:/, "", api); sub(/\(.*/, "", api); gsub(/`+[0-9]+/, "", api)
  n = split(api, part, "."); api = part[n - 1] "." part[n]
  if ($1 ~ /#ctor/) api = "new " part[n - 1] "()"
  if ($1 ~ /^T:/) api = part[n]
  if (!seen[$2, api]++) { if (!($2 in apis)) order[++count] = $2; apis[$2] = apis[$2] (apis[$2] ? ", " : "") api }
} END { for (i = 1; i <= count; i++) print "- " order[i] ": " apis[order[i]] }' "${files[@]}"
echo "Tests only"
awk -F';' '{print "- " substr($1, 3) ": " $2}' BannedSymbols.Tests.txt

echo
echo "Architecture tests"
# The last argument of each baseline ShouldBeEmpty call is its remediation.
awk -v mode="$mode" '
  /public void / {
    rule = $3; sub(/\(.*/, "", rule)
    show = mode != "--tests" || rule ~ /^(Empty_strings_|Fact_and_Theory|Packages_|Every_project_)/
    gsub(/_/, " ", rule)
    if (show) print "- " rule
  }
  /ShouldBeEmpty\(/ { checking = 1 }
  checking && /^            ".*"$/ { message = $0; sub(/^ +"/, "", message); sub(/"$/, "", message) }
  /^        \);/ && message { if (show && (mode != "--summary" || rule ~ /^Members follow/)) print "  " message; message = ""; checking = 0 }
' tests/*/*Tests.cs

echo
echo "Analyzers and naming: see $PWD/.editorconfig"
