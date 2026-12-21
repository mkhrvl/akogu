#!/usr/bin/env bash
# Copies the enforcement baseline into a repository. Existing files are kept and listed for merging by hand.
#
#   install-baseline.sh <repository> <Name> [<application project>]
#
# <Name> is the solution name; the application project defaults to <Name>.Web.
set -euo pipefail

if (($# < 2)); then
  sed -n '2,7s/^# \{0,1\}//p' "$0" >&2
  exit 2
fi

repository="$(cd "$1" && pwd)"
name="$2"
app="${3:-$name.Web}"
baseline="$(cd "$(dirname "${BASH_SOURCE[0]}")/../assets/baseline" && pwd)"

(cd "$baseline" && find . -type d \( -name bin -o -name obj \) -prune -o -type f -print | sort) | while IFS= read -r file; do
  file="${file#./}"
  target="$repository/${file//__NAME__/$name}"
  # The suffix keeps editors from restoring and building the project inside the skill.
  target="${target%.template}"
  if [[ -e "$target" ]]; then
    echo "kept     ${target#"$repository"/}  (merge from $baseline/$file)"
    continue
  fi
  mkdir -p "$(dirname "$target")"
  sed -e "s/__NAME__/$name/g" -e "s/__APP__/$app/g" "$baseline/$file" >"$target"
  [[ -x "$baseline/$file" ]] && chmod +x "$target"
  echo "created  ${target#"$repository"/}"
done
