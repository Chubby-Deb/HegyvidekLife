#!/bin/bash
# Fast private compile check with Unity's bundled Roslyn (seconds, no Unity launch, no lock needed).
# It type-checks C# sources against the Unity engine/editor DLLs and the package assemblies already compiled
# into Library/ScriptAssemblies. It does NOT replace the real Unity compile (tools/unity.sh), but catches
# almost all syntax/type errors.
#   tools/check.sh                 # all runtime code under Assets/Scripts (excluding Editor/ and Tests/ folders)
#   tools/check.sh --editor        # runtime + Editor code
#   tools/check.sh --tests         # runtime + Editor + Tests code
#   tools/check.sh dirA dirB ...   # only the listed folders/files (list every folder your code depends on)
PROJ="$(cd "$(dirname "$0")/.." && pwd)"
S="/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/Resources/Scripting"
DOTNET="$S/DotNetSdk/dotnet"
CSC="$(ls "$S"/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll | head -1)"
MODE=runtime; DIRS=()
for a in "$@"; do case "$a" in --editor) MODE=editor;; --tests) MODE=tests;; *) DIRS+=("$a");; esac; done
RSP="$(mktemp -t hlcheck).rsp"
{
  echo "-nologo -preferreduilang:en-US -target:library -nostdlib+ -langversion:9.0 -unsafe+ -nowarn:CS1701,CS1702,CS0169,CS0649,CS0414,CS0067 -out:/dev/null"
  echo "-define:UNITY_6000;UNITY_6000_0_OR_NEWER;UNITY_2022_1_OR_NEWER;UNITY_2023_1_OR_NEWER;UNITY_EDITOR;UNITY_EDITOR_OSX;UNITY_STANDALONE;UNITY_STANDALONE_OSX;ENABLE_INPUT_SYSTEM;UNITY_INCLUDE_TESTS;TRACE;DEBUG"
  echo "-r:\"$S/NetStandard/ref/2.1.0/netstandard.dll\""
  for f in "$S"/NetStandard/Extensions/2.0.0/*.dll "$S"/NetStandard/compat/2.1.0/shims/netfx/*.dll "$S"/NetStandard/compat/2.1.0/shims/netstandard/*.dll; do [ -f "$f" ] && echo "-r:\"$f\""; done
  for f in "$S"/Managed/UnityEngine/*.dll; do echo "-r:\"$f\""; done
  for f in "$PROJ"/Library/ScriptAssemblies/*.dll; do
    b="$(basename "$f")"; case "$b" in HL.*) continue;; esac; echo "-r:\"$f\""
  done
  nf=$(ls "$PROJ"/Library/PackageCache/com.unity.ext.nunit*/net4*/unity-custom/nunit.framework.dll "$S"/../PackageManager/BuiltInPackages/com.unity.ext.nunit/net4*/unity-custom/nunit.framework.dll 2>/dev/null | head -1)
  [ -n "$nf" ] && echo "-r:\"$nf\""
  if [ ${#DIRS[@]} -gt 0 ]; then
    for d in "${DIRS[@]}"; do if [ -d "$d" ]; then find "$d" -name "*.cs" | sed 's/.*/"&"/'; else echo "\"$d\""; fi; done
  else
    case "$MODE" in
      runtime) find "$PROJ/Assets/Scripts" -name "*.cs" -not -path "*/Editor/*" -not -path "*/Tests/*" | sed 's/.*/"&"/';;
      editor)  find "$PROJ/Assets/Scripts" -name "*.cs" -not -path "*/Tests/*" | sed 's/.*/"&"/';;
      tests)   find "$PROJ/Assets/Scripts" -name "*.cs" | sed 's/.*/"&"/';;
    esac
  fi
} > "$RSP"
"$DOTNET" "$CSC" "@$RSP" 2>&1 | sed "s|$PROJ/||g" | sort -u | head -150
rc=${PIPESTATUS[0]}
rm -f "$RSP"
[ $rc -eq 0 ] && echo "check.sh: OK (no errors)"
exit $rc
