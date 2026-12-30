#!/usr/bin/env bash
# Guard the open-source tree against private module paths and package references.
# The portal user-kind claim "SufiSaas.UserKind" is a wire value, not a project
# reference, and is removed before the type scan. Message keys that use the
# same prefix (SufiSaas:...) stay as contracts for a commercial host.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
fail=0
# Split so this script file itself does not contain the forbidden vendor token.
vendor_pat='fa''nap'
path_pat='pro-modules|commercial-modules|sufi-run-server|sufi-licensing|sufi-saas|SufiLicensing|SufiChain\.SufiPlatform\.SufiSaas'

echo "no-pro-references: scanning ${root}"

while IFS= read -r -d '' file; do
  case "${file}" in
    */bin/*|*/obj/*|*/.git/*|*/.vs/*|*/.cursor/*|*/.o/*|*/Logs/*|*/logs/*|*/checks/no-pro-references.sh) continue ;;
  esac

  if grep -Eiq "${vendor_pat}" "${file}"; then
    echo "ERROR: forbidden commercial OTP vendor reference in ${file}" >&2
    fail=1
  fi

  if grep -Eiq "${path_pat}" "${file}"; then
    echo "ERROR: private module path or package reference in ${file}" >&2
    fail=1
  fi

  # Remaining SufiSaas tokens must be wire contracts: the portal claim,
  # invoice/error prefixes, template keys, or a quoted product key.
  if grep -q 'SufiSaas' "${file}"; then
    stripped="$(sed -E \
      -e 's/SufiSaas\.UserKind//g' \
      -e 's/SufiSaas\.AiCredit//g' \
      -e 's/SufiSaas\.TenantProvisioning//g' \
      -e 's/TextTemplate:SufiSaas//g' \
      -e 's/SufiSaas://g' \
      -e 's/"SufiSaas"//g' \
      "${file}")"
    if grep -q 'SufiSaas' <<<"${stripped}"; then
      echo "ERROR: SufiSaas type or project reference in ${file}" >&2
      fail=1
    fi
  fi
done < <(find "${root}" -type f \
  ! -path '*/.git/*' ! -path '*/bin/*' ! -path '*/obj/*' \
  ! -path '*/.vs/*' ! -path '*/.cursor/*' ! -path '*/.o/*' \
  ! -path '*/Logs/*' ! -path '*/logs/*' \
  ! -path '*/node_modules/*' \
  -print0 2>/dev/null)

if [[ "${fail}" -ne 0 ]]; then
  echo "no-pro-references: FAILED" >&2
  exit 1
fi

echo "no-pro-references: OK"
exit 0
