#!/usr/bin/env bash
set -euo pipefail

cd -- "$(dirname -- "${BASH_SOURCE[0]}")"
version=1.0.0
uuid=stay-awake@stay-awake.local
output=${1:-"dist/stay-awake_${version}_all.deb"}
maintainer=${PACKAGE_MAINTAINER:-"Stay Awake Project <stay-awake@localhost>"}

if [[ "$maintainer" == *$'\n'* || "$maintainer" == *$'\r'* ]]; then
    echo "PACKAGE_MAINTAINER must be a single line." >&2
    exit 1
fi

stage=$(mktemp -d)
trap 'rm -rf -- "$stage"' EXIT
extension="$stage/usr/share/gnome-shell/extensions/$uuid"
install -d -m 0755 "$stage/DEBIAN" "$extension/backend" "$stage/usr/share/doc/stay-awake"
install -m 0644 extension/extension.js extension/metadata.json "$extension"
install -m 0644 README.md "$stage/usr/share/doc/stay-awake/README.md"

dotnet publish backend/StayAwake.csproj --configuration Release --self-contained false \
    --disable-build-servers -p:NuGetAudit=false -p:DebugType=none --output "$extension/backend"

cat > "$stage/DEBIAN/control" <<CONTROL
Package: stay-awake
Version: $version
Architecture: all
Maintainer: $maintainer
Section: gnome
Priority: optional
Depends: gnome-shell (>= 46~), gnome-shell (<< 52~), dotnet-runtime-10.0, libglib2.0-0t64
Description: One-click automatic suspend toggle for GNOME
 Stay Awake adds a top-bar button that temporarily inhibits automatic
 suspend while allowing the screen to blank and lock normally.
CONTROL

chmod 0755 "$stage"
find "$stage" -type d -exec chmod 0755 {} +
find "$stage" -type f -exec chmod 0644 {} +
mkdir -p -- "$(dirname -- "$output")"
dpkg-deb --root-owner-group --build "$stage" "$output"
