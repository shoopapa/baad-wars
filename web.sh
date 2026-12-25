#!/bin/zsh
# ./web.sh                    make the browser version of what ./ship.sh sent last, so friends can join your game from a browser too
# ./web.sh <version> <folder> make it for that game version, in <folder>/<version> (release.sh does this)
# The browser version has to match the host's exactly, so don't change scripts between ./ship.sh and this.
set -e -o pipefail
cd "${0:A:h}"
UNITY=/Applications/Unity/Hub/Editor/6000.6.5f1/Unity.app/Contents/MacOS/Unity
DATA="$HOME/Library/Application Support/Baad/Baad Wars"
VERSION="$1"; OUT="${2:-$DATA/web}"
if [[ -z $VERSION ]]; then LAST=("$DATA/updates"/*.baad(Nn[-1])); VERSION="${LAST:t:r}"; fi
[[ $VERSION == <-> ]] || { echo "No version: run ./ship.sh first"; exit 1 }

# A copy, because a browser build needs another Loader, and the shaders in Resources. The copy keeps its Library, so the next time is quicker.
SRC="${BAAD_WEB_SRC:-$PWD/Build/web}"; mkdir -p "$SRC"
rsync -a --delete --exclude /Assets/StreamingAssets --exclude /Assets/StreamingAssets.meta Assets Packages ProjectSettings "$SRC/"
cp web/Loader.cs "$SRC/Assets/Boot/Loader.cs"; mv "$SRC"/Assets/Shaders/* "$SRC/Assets/Resources/"; rmdir "$SRC/Assets/Shaders"; rm -f "${SRC:?}/Assets/Shaders.meta"
nice -n 10 $UNITY -batchmode -quit -nographics -projectPath "$SRC" -buildTarget WebGL -executeMethod WebBuild.Build -logFile "$SRC/web.log" || { echo "No browser version:"; grep -E "error CS|WEB FAILED|error:|another Unity instance" "$SRC/web.log" | sort -u | head -20; echo "(Full log: $SRC/web.log)"; exit 1 }

NEW="$OUT/$VERSION"; mkdir -p "$NEW"
for f in data framework.js loader.js wasm; do gzip -9 -n -c "$SRC/Out/Web/Build/Web.$f" > "$NEW/$f.gz"; done
sed "s/VERSION/$VERSION/" web/page.html > "$NEW/page.html"
echo "WEB $VERSION ($(du -sh "$NEW" | cut -f1 | tr -d ' ')) -> $NEW"
