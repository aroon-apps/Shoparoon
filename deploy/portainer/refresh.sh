#!/usr/bin/env bash
set -euo pipefail

repo=https://github.com/aroon-apps/Shoparoon.git
ref=refs/heads/deploy-test
state="${STATE_DIRECTORY:?}/last-commit"
hash=$(git ls-remote --exit-code "$repo" "$ref" | cut -f1)
[[ "$hash" =~ ^[0-9a-f]{40}$ ]] || exit 1
if [[ -f "$state" && $(<"$state") == "$hash" ]]; then
    exit 0
fi

# Read the URL from a systemd credential and keep it out of process arguments.
url=$(<"${CREDENTIALS_DIRECTORY:?}/webhook")
if [[ ! "$url" =~ ^https?://[a-zA-Z0-9._:-]+/api/stacks/webhooks/[a-fA-F0-9-]+$ ]]; then
    echo "Invalid Portainer Git webhook URL." >&2
    exit 1
fi
status=$(printf 'url = "%s"\n' "$url" | curl --disable --config - --silent --show-error \
    --request POST --max-time 120 --output /dev/null --write-out '%{http_code}')
if [[ "$status" != 2?? ]]; then
    echo "Portainer returned HTTP $status. Retrying on the next run." >&2
    exit 1
fi
printf '%s\n' "$hash" > "$state.tmp"
mv "$state.tmp" "$state"
echo "Portainer accepted the deployment request for $hash."
