#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(awk '{print $2}' ProjectSettings/ProjectVersion.txt)
editor="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
mkdir -p Builds
unity() {
    local log=$1
    shift
    "$editor" -batchmode -projectPath "$PWD" -logFile "$PWD/Builds/$log.log" "$@"
}
unity generate -quit -executeMethod Siegebound.Build.Generate
for mode in EditMode PlayMode; do
    unity "$mode" -runTests -testPlatform "$mode" -testResults "$PWD/Builds/$mode.xml"
    python3 -c 'import sys,xml.etree.ElementTree as ET
r=ET.parse(sys.argv[1]).getroot()
assert r.get("result")=="Passed" and int(r.get("passed"))>0' "Builds/$mode.xml"
done
unity export -buildTarget iOS -quit -executeMethod Siegebound.Build.Export
xcodebuild -project Builds/iOS/Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release -sdk iphoneos -destination 'generic/platform=iOS' ARCHS=arm64 CODE_SIGNING_ALLOWED=NO build
