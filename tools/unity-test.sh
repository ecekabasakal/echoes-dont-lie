#!/usr/bin/env bash
# Run Unity tests in batchmode (macOS). Usage: tools/unity-test.sh [EditMode|PlayMode] [results-dir]
# Override the editor with UNITY=/path/to/Unity. Runs are always muted (-echoesMute).
set -u
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PLATFORM="${1:-EditMode}"
OUT="${2:-$ROOT/Logs/TestResults}"
VERSION="$(sed -n 's/^m_EditorVersion: //p' "$ROOT/ProjectSettings/ProjectVersion.txt")"
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/MacOS/Unity}"
mkdir -p "$OUT"
"$UNITY" -batchmode -nographics -echoesMute -projectPath "$ROOT" -runTests -testPlatform "$PLATFORM" \
  -testResults "$OUT/$PLATFORM.xml" -logFile "$OUT/$PLATFORM.log"
CODE=$?
python3 - "$OUT/$PLATFORM.xml" <<'PY'
import sys, xml.etree.ElementTree as ET
try:
    r = ET.parse(sys.argv[1]).getroot()
except Exception as e:
    print(f"No test results ({e})"); sys.exit(0)
print(f"{r.get('result')}: total={r.get('total')} passed={r.get('passed')} failed={r.get('failed')} skipped={r.get('skipped')}")
for t in r.iter('test-case'):
    if t.get('result') != 'Passed':
        msg = t.find('failure/message')
        print(f"  {t.get('result')}: {t.get('fullname')}: {msg.text.strip() if msg is not None and msg.text else ''}")
PY
exit $CODE
