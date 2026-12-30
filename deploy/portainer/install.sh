#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
if [[ $EUID != 0 ]]; then
    echo "Run this installer with sudo." >&2
    exit 1
fi
for command in curl git systemctl; do
    command -v "$command" >/dev/null || { echo "Missing $command" >&2; exit 1; }
done
read -rs -p "Internal Portainer Git webhook URL: " url
printf '\n'
if [[ ! "$url" =~ ^https?://[a-zA-Z0-9._:-]+/api/stacks/webhooks/[a-fA-F0-9-]+$ ]]; then
    echo "Expected the Git stack webhook URL from Portainer." >&2
    exit 1
fi
install -d -m 0700 /etc/shoparoon-test
install -d -m 0755 /usr/local/lib/shoparoon-test
install -m 0600 /dev/null /etc/shoparoon-test/webhook
printf '%s\n' "$url" > /etc/shoparoon-test/webhook
install -m 0644 refresh.sh /usr/local/lib/shoparoon-test/refresh.sh
install -m 0644 shoparoon-test.{service,timer} /etc/systemd/system/
systemctl daemon-reload
systemctl enable --now shoparoon-test.timer
systemctl start shoparoon-test.service
systemctl status shoparoon-test.timer --no-pager
