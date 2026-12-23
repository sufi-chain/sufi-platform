#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
props="$root/versions.props"

read_prop() {
  local name="$1"
  sed -n "s:.*<${name}>\\(.*\\)</${name}>.*:\\1:p" "$props" | tail -n 1 | tr -d '[:space:]'
}

sufi_version="$(read_prop SufiVersion)"
blazor_version="$(read_prop SufiBlazorVersion)"

if [ -z "$sufi_version" ] || [ -z "$blazor_version" ]; then
  echo "versions.props must declare SufiVersion and SufiBlazorVersion." >&2
  exit 1
fi

if [ -n "${GITHUB_OUTPUT:-}" ]; then
  {
    echo "sufi_version=$sufi_version"
    echo "blazor_version=$blazor_version"
  } >> "$GITHUB_OUTPUT"
fi

printf 'SufiVersion=%s\n' "$sufi_version"
printf 'SufiBlazorVersion=%s\n' "$blazor_version"
