#!/bin/sh
# Serves the local demo build (release build with room jumps, Builds/WebGL-demo) and opens it in the browser.
# Usage: tools/demo-local.sh [browser]   e.g. tools/demo-local.sh "Google Chrome"   (default: Safari)
# Stop with Ctrl+C.
cd "$(dirname "$0")/.." || exit 1
DIR=Builds/WebGL-demo
[ -f "$DIR/index.html" ] || { echo "No demo build in $DIR (make one: BuildScript.BuildWebGL -echoesDemo)."; exit 1; }
PORT=8000
( sleep 1; open -a "${1:-Safari}" "http://localhost:$PORT/" ) &
echo "Demo build at http://localhost:$PORT/  (Ctrl+C to stop)"
exec python3 -m http.server "$PORT" --directory "$DIR"
