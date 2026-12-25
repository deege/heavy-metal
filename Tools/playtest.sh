#!/bin/bash
# Build only the managed rules and console driver. No Unity process, audio device or player build.
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(awk '/^m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)
unity=${UNITY_APP:-"/Applications/Unity/Hub/Editor/$version/Unity.app"}
if [[ ! -d "$unity/Contents/Resources/Scripting/Managed/UnityEngine" ||
      ! -f Library/ScriptAssemblies/Unity.InputSystem.dll ]]; then
    echo "Requires Unity $version and one existing project import for Unity.InputSystem." >&2
    exit 1
fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet build Tools/Playtest/WingRiot.Playtest.csproj -c Release -p:UnityEditor="$unity" -v:q
exec dotnet Tools/Playtest/bin/Release/net10.0/WingRiot.Playtest.dll "$@"
