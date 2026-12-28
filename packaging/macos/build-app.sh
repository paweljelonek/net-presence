#!/usr/bin/env bash
# Builds "Net Presence.app" for macOS.
# Usage: packaging/macos/build-app.sh <rid: osx-arm64|osx-x64> <version> [output dir]
set -euo pipefail

RID="${1:?runtime identifier required (osx-arm64 or osx-x64)}"
VERSION="${2:?version required, e.g. 0.1.0}"
OUT_DIR="${3:-publish}"

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
APP="$OUT_DIR/Net Presence.app"

rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"

dotnet publish "$ROOT/NetPresence.csproj" -c Release -r "$RID" --self-contained \
  -o "$APP/Contents/MacOS"

sed "s/__VERSION__/$VERSION/g" "$ROOT/packaging/macos/Info.plist" > "$APP/Contents/Info.plist"

# Ad-hoc signature so the bundle runs on Apple Silicon; not notarized
codesign --force --deep --sign - "$APP"

echo "Built $APP"
