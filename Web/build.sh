#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet publish Web/Field.csproj -c Release -o "$PWD/Builds/browser"
mkdir -p docs/_framework
cp Builds/browser/wwwroot/_framework/*.{js,json,wasm} docs/_framework/
python3 Web/cache.py
