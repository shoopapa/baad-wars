#!/bin/zsh
# ./ship.sh        send a code update: your game picks it up at the menu, friends get it when they join you
# ./ship.sh full   rebuild the full Mac + Windows apps (first install, or changes outside Assets/Scripts)
set -e
cd "${0:A:h}"
UNITY=/Applications/Unity/Hub/Editor/6000.6.5f1/Unity.app/Contents/MacOS/Unity
M=Ship; [[ "$1" == full ]] && M=BuildAll
if ! nice -n 10 $UNITY -batchmode -nographics -projectPath "$PWD" -executeMethod Builder.$M -logFile "$PWD/ship.log"; then
  echo "Didn't ship:"; grep -E "error CS|SHIP FAILED|another Unity instance" ship.log | sort -u | head -20
  echo "(Project open in Unity? Use the menu Baad Wars > Ship update instead. Full log: ship.log)"; exit 1
fi
grep "^SHIPPED" ship.log
if [[ $M == BuildAll ]]; then
  O="${BAAD_OUT:-Ship}"
  ditto -c -k --norsrc --keepParent "$O/BaadWars-Windows" "$O/BaadWars-Windows.zip"
  ditto -c -k --keepParent "$O/BaadWars-Mac/BaadWars.app" "$O/BaadWars-Mac.zip"
  ls -lh "$O"/*.zip
fi
