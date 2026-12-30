#!/bin/bash
# Retakes the manual's pictures from the demo. Run on each release, then build again so the new pictures go inside the app.
set -e; cd "$(dirname "$0")/.."; out=$(mktemp -d)
dotnet run --project src -- --screenshots "$out"
rm -f "$out"/_*; cp "$out"/*.png manual/
for f in $(grep -oE '\]\([a-z-]+\.png\)' manual/manual.md | tr -d ']()'); do [ -f "manual/$f" ] || { echo "The manual needs $f"; exit 1; }; done
