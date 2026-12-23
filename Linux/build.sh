#!/usr/bin/env bash
# Build a portable directory without changing the existing Proton prefix.
set -euo pipefail
cd "$(dirname "$0")/.."
dest=${1:-"$PWD/bin/linux-x64"}
mkdir -p "$dest"
cc -O2 -Wall -Wextra Linux/overlay.c -o "$dest/rift-present" \
    $(pkg-config --cflags --libs xcb xcb-shm xcb-shape)
dotnet publish RiftAssistant.csproj -c Release -r win-x64 --self-contained true \
    -p:EnableWindowsTargeting=true -p:PublishSingleFile=false -o "$dest/app"
install -m755 Linux/riftassistant "$dest/riftassistant"
printf 'Launcher: %s/riftassistant\n' "$dest"
