#!/usr/bin/env bash
# Prints the rules the baseline enforces, read from the checks themselves.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../assets/baseline"

echo "Banned APIs"
awk -F';' '{
  api = $1
  sub(/^[A-Z]:/, "", api); sub(/\(.*/, "", api); gsub(/`+[0-9]+/, "", api)
  n = split(api, part, "."); api = part[n - 1] "." part[n]
  if ($1 ~ /#ctor/) api = "new " part[n - 1] "()"
  if ($1 ~ /^T:/) api = part[n]
  if (!seen[$2, api]++) { if (!($2 in apis)) order[++count] = $2; apis[$2] = apis[$2] (apis[$2] ? ", " : "") api }
} END { for (i = 1; i <= count; i++) print "- " order[i] ": " apis[order[i]] }' BannedSymbols.txt

echo
echo "Architecture tests"
grep -hoE 'public void \w+' tests/*/*Tests.cs | sed -E 's/public void /- /; s/_/ /g'

echo
echo "Analyzers and naming: see $PWD/.editorconfig"
