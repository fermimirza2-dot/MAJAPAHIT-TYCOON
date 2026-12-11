#!/usr/bin/env bash
# Majapahit Tycoon offline QC: compile matrix against Unity API stubs + behavioural tests.
# Needs Mono (mcs, mono). Run from anywhere: ./QC/run_qc.sh
set -u
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
S="$ROOT/Assets/_Project/Scripts"
ST="$ROOT/QC/stubs"
OUT="$(mktemp -d)"
RT=$(find "$S" -name '*.cs' -not -path '*/Editor/*')
ED=$(find "$S/Editor" -name '*.cs' -not -path '*/Defines/*')
DF=$(find "$S/Editor/Defines" -name '*.cs')
FAIL=0

compile() {
  local name=$1; shift
  local log
  log=$(mcs -langversion:Latest -target:library -out:"$OUT/$name.dll" "$@" 2>&1)
  local rc=$?
  echo "[$name] rc=$rc errors=$(echo "$log" | grep -c 'error CS') warnings=$(echo "$log" | grep -c 'warning CS')"
  if [ $rc -ne 0 ]; then echo "$log" | grep -E 'error CS' | head -20; FAIL=1; fi
}

compile A_runtime "$ST/UnityStubs.cs" "$ST/SdkStubs.cs" $RT
compile B_iap_ads -define:UNITY_PURCHASING -define:GOOGLE_MOBILE_ADS "$ST/UnityStubs.cs" "$ST/SdkStubs.cs" $RT
compile C_receipts -define:UNITY_PURCHASING -define:GOOGLE_MOBILE_ADS -define:MAJAPAHIT_RECEIPT_VALIDATION "$ST/UnityStubs.cs" "$ST/SdkStubs.cs" "$ST/TangleStubs.cs" $RT
compile D_editor -define:UNITY_EDITOR "$ST/UnityStubs.cs" "$ST/SdkStubs.cs" "$ST/UnityEditorStubs.cs" $RT $ED
compile E_editor_android -define:UNITY_EDITOR -define:UNITY_ANDROID "$ST/UnityStubs.cs" "$ST/SdkStubs.cs" "$ST/UnityEditorStubs.cs" $RT $ED
compile F_defines -define:UNITY_EDITOR "$ST/UnityStubs.cs" "$ST/UnityEditorStubs.cs" $DF

mcs -langversion:Latest -define:UNITY_EDITOR -nowarn:0162,0168,0219,0414,0649 -out:"$OUT/tests.exe" \
  "$ST/UnityStubs.cs" "$ST/SdkStubs.cs" "$ST/UnityEditorStubs.cs" $RT $ED "$ROOT"/QC/*.cs || FAIL=1
if [ -f "$OUT/tests.exe" ]; then
  ART_ROOT="$ROOT/Assets/_Project/Art" PROJECT_ROOT="$ROOT" mono "$OUT/tests.exe" | grep -E 'RESULT|FAIL' || true
  ART_ROOT="$ROOT/Assets/_Project/Art" PROJECT_ROOT="$ROOT" mono "$OUT/tests.exe" > /dev/null || FAIL=1
fi
rm -rf "$OUT"
[ $FAIL -eq 0 ] && echo "QC PASSED" || echo "QC FAILED"
exit $FAIL
