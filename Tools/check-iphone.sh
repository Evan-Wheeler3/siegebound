#!/bin/bash
# Type-check player scripts against the pinned iOS device APIs before Unity import.
set -euo pipefail
cd "$(dirname "$0")/.."
cache="${RUNNER_TEMP:-/tmp}/siegebound-6000.0.85f2"
mkdir -p "$cache"
archive="$cache/ios.tar.xz"
if [[ ! -f "$archive" ]]; then
    curl --retry 2 -fsSL 'https://download.unity3d.com/download_unity/b028303d8e7d/LinuxEditorTargetInstaller/UnitySetup-iOS-Support-for-Editor-6000.0.85f2.tar.xz' -o "$archive.part"
    mv "$archive.part" "$archive"
fi
echo "b4d947f1bbdabd83ee2eae395e61c27de11ac595ae9779ba7b6bb56aa1bbc6a6  $archive" | sha256sum -c -
refs=Editor/Data/PlaybackEngines/iOSSupport/Variations/il2cpp/Releasearm64_managed
tar -xJf "$archive" -C "$cache" --wildcards "./$refs/UnityEngine*.dll"
dotnet build Tools/iPhone/Player.csproj -c Release -p:UnityReferences="$cache/$refs"
