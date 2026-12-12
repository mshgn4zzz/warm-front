#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
output="../../Assets/WarmFront/Art/Fleet/Finishes"
mkdir -p "$output"
for source in *.svg; do
    resvg "$source" "$output/${source%.svg}.png"
done
