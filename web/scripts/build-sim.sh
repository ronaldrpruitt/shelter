#!/bin/sh
# Compiles the C# simulation to WebAssembly and drops it in web/public/sim.
set -e
cd "$(dirname "$0")/../.."
DOTNET="$(command -v dotnet || echo "$HOME/.dotnet/dotnet")"
OUT="$(mktemp -d)"
"$DOTNET" publish -p:DebugType=none -p:PathMap="$PWD=/shelter" sim/Shelter.Web -c Release -o "$OUT" -v q --nologo
rm -rf web/public/sim && mkdir -p web/public/sim
cp "$OUT"/wwwroot/_framework/* web/public/sim/
rm -rf "$OUT"
du -sh web/public/sim
