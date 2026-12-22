#!/bin/bash
# Build off to the side so a failed Unity run leaves both playable versions intact.
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(awk '/^m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)
unity="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
if [[ -e Temp/UnityLockfile ]]; then
    echo "Close the Wing Riot editor before building." >&2
    exit 1
fi

mkdir -p Builds/Previous Logs
stage=$(mktemp -d "$PWD/Builds/.wing-riot.XXXXXX")
app="Wing Riot.app"
trap 'rm -rf "$stage"' EXIT
"$unity" -batchmode -quit -projectPath "$PWD" -logFile "$PWD/Logs/MacBuild.log" \
    -buildOSXUniversalPlayer "$stage/$app"
if [[ ! -x "$stage/$app/Contents/MacOS/Wing Riot" ]]; then
    echo "Missing Mac player. See Logs/MacBuild.log" >&2
    exit 1
fi

# Preserve the staging directory for recovery if a rename fails during rotation.
trap - EXIT
mkdir "$stage/retired"
for item in "$app" "Wing Riot_BackUpThisFolder_ButDontShipItWithYourGame"; do
    if [[ -e "Builds/$item" ]]; then
        if [[ -e "Builds/Previous/$item" ]]; then
            mv "Builds/Previous/$item" "$stage/retired/"
        fi
        mv "Builds/$item" Builds/Previous/
    fi
    if [[ -e "$stage/$item" ]]; then
        mv "$stage/$item" Builds/
    fi
done
rm -rf "$stage"
