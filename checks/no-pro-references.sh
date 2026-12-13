#!/usr/bin/env bash
# Guard project files against private commercial packages.
# The published module ids (ai-hooshvare, branding, calendar-hooshvare, cms,
# crm, dashboard, finance, forms, helpdesk, suficom) are allowed.
# test/saas and test/licensing stay until a later wave and are not scanned here.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
fail=0
# Split so this script file itself does not contain the forbidden vendor token.
vendor_pat='fa''nap'
commercial_pat='SufiSaas|sufi-saas|sufi-licensing|commercial-modules|sufi-channels-'"${vendor_pat}"

scan_paths=(
  "${root}/modules/suficom-channels"
  "${root}/test/suficom-channels"
  "${root}/framework/SufiChain.SufiPlatform.SufiCom.Abstractions"
  "${root}/framework/SufiChain.SufiPlatform.CLI.Core/Modules"
  "${root}/templates"
)

echo "no-pro-references: scanning for private commercial packages under ${root}"

for path in "${scan_paths[@]}"; do
  if [[ ! -d "${path}" ]]; then
    echo "ERROR: expected path missing: ${path}" >&2
    fail=1
    continue
  fi

  while IFS= read -r -d '' file; do
    if grep -Eiq "${commercial_pat}" "${file}"; then
      echo "ERROR: ${file} references a private commercial package" >&2
      fail=1
    fi
  done < <(find "${path}" \( -name '*.csproj' -o -name '*.props' -o -name '*.slnx' \) -print0 2>/dev/null)
done

while IFS= read -r -d '' file; do
  case "${file}" in
    */bin/*|*/obj/*|*/.git/*|*/checks/no-pro-references.sh) continue ;;
  esac
  if grep -Eiq "${vendor_pat}" "${file}"; then
    echo "ERROR: forbidden commercial OTP vendor reference in ${file}" >&2
    fail=1
  fi
done < <(find "${root}" -type f \
  ! -path '*/.git/*' ! -path '*/bin/*' ! -path '*/obj/*' \
  ! -path '*/node_modules/*' \
  -print0 2>/dev/null)

if [[ "${fail}" -ne 0 ]]; then
  echo "no-pro-references: FAILED" >&2
  exit 1
fi

echo "no-pro-references: OK"
exit 0
