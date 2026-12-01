#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
destination="$root/GooglePackages"
mkdir -p "$destination"

while read -r hash archive; do
    if [[ ! "$hash" =~ ^[a-f0-9]{64}$ || ! "$archive" =~ ^(com\.google\.[a-z.-]+)-[0-9]+\.[0-9]+\.[0-9]+\.tgz$ ]]; then
        echo "Invalid Firebase package pin." >&2
        exit 1
    fi
    package="${BASH_REMATCH[1]}"
    if [[ -f "$destination/$archive" ]]; then
        (cd "$destination" && printf '%s  %s\n' "$hash" "$archive" | sha256sum --check)
        continue
    fi
    temporary="$(mktemp "$destination/.firebase-download.XXXXXX")"
    trap 'rm -f -- "$temporary"' EXIT
    curl --fail --silent --show-error --location --retry 2 \
        "https://dl.google.com/games/registry/unity/$package/$archive" --output "$temporary"
    printf '%s  %s\n' "$hash" "$temporary" | sha256sum --check
    mv -- "$temporary" "$destination/$archive"
    trap - EXIT
done < "$root/tools/google-packages.sha256"
