#!/bin/zsh
# ./release.sh                       build the Mac, Windows and browser games and put them on GitHub as the next beta
# ./release.sh "Faster sheep"        the same, with a line about what's new
# ./release.sh --dry-run             build and check everything, but publish nothing
# Needs: Unity (see ship.sh), the signing key, and `gh` logged in to the account that owns the repo.
set -e -o pipefail
cd "${0:A:h}"
DRY=; YES=; NEWS=
for a in "$@"; do case "$a" in --dry-run) DRY=1;; --yes) YES=1;; -*) echo "Unknown option $a"; exit 1;; *) NEWS="$a";; esac; done
stop(){ echo "Stopped: $1"; exit 1 }

source ./private-check.sh # private_check <folder>: fails if a file holds a private detail

# ---- what goes in: exactly what is committed, so a half-finished edit can't slip into a release
if [[ -n "$(git status --porcelain)" ]]; then
  echo "Changed since the last commit:"; git status --short
  [[ -n $DRY ]] && stop "commit these first"
  if [[ -z $YES ]]; then read -q "?Put these changes in the release (and on public GitHub)? [y/n] " || { echo; stop "nothing was changed"; }; echo; fi
  git add -A; git commit -q -m "${NEWS:-Update the game}"
fi
[[ -z "$(git log --format='%ae%n%ce' | grep -v '@users.noreply.github.com$' | grep -v '^noreply@github.com$' || true)" ]] || stop "a commit uses a real email address. Set this repo's user.email to the GitHub noreply address and redo that commit"

# The folder name ends up inside the built game, so build in a temporary folder that says nothing about you.
WORK=$(mktemp -d); [[ -n $WORK && -d $WORK && "${WORK:A}" != "$PWD" ]] || stop "couldn't make a temporary folder"
WORK="${WORK:A}"; OUT="$WORK/release"; mkdir -p "$WORK/src" "$WORK/build" "$WORK/updates" "$OUT" "$WORK/check"
[[ -n $DRY ]] || trap 'rm -rf "$WORK"' EXIT
git archive HEAD | tar -x -C "$WORK/src"
private_check "$WORK/src" || stop "take those details out first"

echo "Building Mac and Windows. This takes a few minutes..."
BAAD_OUT="$WORK/build" BAAD_UPDATES="$WORK/updates" "$WORK/src/ship.sh" full > "$WORK/build.txt" || { cat "$WORK/build.txt"; exit 1 }
VERSION=$(sed -n 's/^SHIPPED full apps //p' "$WORK/build.txt"); [[ -n $VERSION ]] || stop "the build has no version"

echo "Building the browser version..."
BAAD_WEB_SRC="$WORK/websrc" "$WORK/src/web.sh" "$VERSION" "$WORK/web" || stop "no browser version"

ditto -c -k --norsrc --noextattr --noqtn --keepParent "$WORK/build/BaadWars-Mac/BaadWars.app" "$OUT/BaadWars-Mac.zip"
ditto -c -k --norsrc --noextattr --noqtn --keepParent "$WORK/build/BaadWars-Windows" "$OUT/BaadWars-Windows.zip"

# ---- check what friends will really get: the zips, unpacked
ditto -x -k "$OUT/BaadWars-Mac.zip" "$WORK/check"; ditto -x -k "$OUT/BaadWars-Windows.zip" "$WORK/check"
APP="$WORK/check/BaadWars.app"; WIN="$WORK/check/BaadWars-Windows"
codesign --verify --deep --strict "$APP" || stop "the Mac app's seal is broken, macOS would call it damaged"
lipo "$APP/Contents/MacOS/"* -verify_arch x86_64 arm64 || stop "the Mac app doesn't cover both Intel and Apple chips"
for f in BaadWars.exe UnityPlayer.dll MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll BaadWars_Data/globalgamemanagers BaadWars_Data/Managed/BaadBoot.dll BaadWars_Data/StreamingAssets/game.baad; do [[ -s "$WIN/$f" ]] || stop "the Windows game is missing $f"; done
cmp -s "$WIN/BaadWars_Data/StreamingAssets/game.baad" "$APP/Contents/Resources/Data/StreamingAssets/game.baad" || stop "Mac and Windows have different game versions"
private_check "$WORK/check" || stop "the built game contains private details"
mkdir "$WORK/webcheck"; cp "$WORK/web/$VERSION"/* "$WORK/webcheck/"; gunzip "$WORK/webcheck"/*.gz; private_check "$WORK/webcheck" || stop "the browser version contains private details"
# ---- the small update: games that are already out there fetch this by themselves when they open (Assets/Scripts/Updates.cs)
REPO=$(git remote get-url origin | sed -E 's#.*github\.com[:/]##; s#\.git$##'); LIVE="https://github.com/$REPO/releases/latest/download/version.txt"
cp "$APP/Contents/Resources/Data/StreamingAssets/game.baad" "$OUT/game.baad"
[[ "$(perl -e 'open F, "<:raw", $ARGV[0]; read F, $b, 16; print unpack "q<", substr($b, 8)' "$OUT/game.baad")" == "$VERSION" ]] || stop "the update package has the wrong version number"
# Only Assets/Scripts travels in an update. If anything else in the game changed since the last release, older downloads can't use it and are told to download again.
LAST=$(git ls-remote --tags origin 'beta-*' | sed 's#.*refs/tags/##' | sort -t- -k2 -n | tail -1)
OLDEST=$(curl -sfL "$LIVE" | sed -n 2p) || [[ -z $LAST || $LAST == beta-1 ]] || stop "can't read $LIVE" # beta-1 had no such file
if [[ -n $LAST ]]; then git fetch -q --no-tags origin "refs/tags/$LAST" || stop "can't reach GitHub"
  if ! git diff --quiet FETCH_HEAD HEAD -- Assets/Boot Assets/Resources Assets/Main.unity ProjectSettings Packages; then OLDEST=$VERSION; echo "Note: more than scripts changed since $LAST, so everyone needs to download this one again."; fi
fi
printf '%s\n%s\n' "$VERSION" "${OLDEST:-0}" > "$OUT/version.txt"
(cd "$OUT" && shasum -a 256 *.zip game.baad version.txt > SHA256SUMS.txt && cat SHA256SUMS.txt)
if [[ -n $DRY ]]; then echo "Dry run: version $VERSION is ready in $OUT, nothing was published."; exit 0; fi

# ---- publish, as the account that owns the repo, without switching the active one
export GH_TOKEN=$(gh auth token -u "${REPO%%/*}")
git -c credential.https://github.com.helper= -c 'credential.https://github.com.helper=!gh auth git-credential' push -q origin HEAD:main || stop "GitHub has changes this folder doesn't. Run: git pull --rebase"
# The browser version goes first: a game that updates looks for it as soon as somebody hosts. The gh-pages branch is only ever this one commit, or it would grow by 9 MB a release.
PAGES="$WORK/pages"; SITE="https://${REPO%%/*}.github.io/${REPO##*/}"; WHO=$(git log -1 --format=%ae); git clone -q --depth 1 -b gh-pages "https://github.com/$REPO.git" "$PAGES" || stop "can't read the gh-pages branch"
WAS=$(git -C "$PAGES" rev-parse HEAD); mkdir "$WORK/site"; mkdir "$WORK/site/v"; touch "$WORK/site/.nojekyll"
for old in "$PAGES"/v/*(N/On[1,2]); do cp -R "$old" "$WORK/site/v/"; done # the two before, for hosts who haven't updated yet
cp -R "$WORK/web/$VERSION" "$WORK/site/v/"; cp "$WORK/web/$VERSION/page.html" "$WORK/site/index.html"
export GIT_WORK_TREE="$WORK/site" GIT_DIR="$PAGES/.git"; git checkout -q --orphan site; git add -A; git -c user.name="${REPO%%/*}" -c user.email="$WHO" commit -q -m "Browser version $VERSION"
git -c credential.https://github.com.helper= -c 'credential.https://github.com.helper=!gh auth git-credential' push -q --force-with-lease=gh-pages:$WAS origin site:gh-pages || stop "couldn't publish the browser version"
unset GIT_WORK_TREE GIT_DIR; echo "Waiting for the browser version to be online..."
for i in {1..60}; do curl -sfo /dev/null "$SITE/v/$VERSION/page.html" && break; sleep 10; done; curl -sfo /dev/null "$SITE/v/$VERSION/page.html" || stop "$SITE doesn't show the new version"

N=$(gh release list -R "$REPO" -L 200 --json tagName --jq '[.[].tagName | select(test("^beta-[0-9]+$")) | ltrimstr("beta-") | tonumber] | (max // 0) + 1')
{ [[ -n $NEWS ]] && echo "**New in this one:** $NEWS\n"; cat RELEASE_NOTES.md; echo "\nGame version $VERSION" } > "$WORK/notes.md"
gh release create "beta-$N" -R "$REPO" --target "$(git rev-parse HEAD)" --title "BAAD WARS Beta $N" --notes-file "$WORK/notes.md" --latest \
  "$OUT/BaadWars-Windows.zip#Windows (BaadWars-Windows.zip)" "$OUT/BaadWars-Mac.zip#Mac, Intel and Apple chips (BaadWars-Mac.zip)" \
  "$OUT/game.baad#For the game's own updates, no need to download (game.baad)" "$OUT/version.txt#For the game's own updates, no need to download (version.txt)" "$OUT/SHA256SUMS.txt#Checksums (SHA256SUMS.txt)"

mkdir "$WORK/download"; gh release download "beta-$N" -R "$REPO" -D "$WORK/download"
(cd "$WORK/download" && shasum -a 256 -c SHA256SUMS.txt) || stop "the uploaded files don't match, delete release beta-$N and try again"
echo "Waiting for the update link to show it (GitHub can take a few minutes)..."
for i in {1..40}; do SEEN=$(curl -sfL "$LIVE" | head -1 || true); [[ $SEEN == "$VERSION" ]] && break; sleep 10; done
[[ $SEEN == "$VERSION" ]] || stop "beta-$N is out, but the update link still doesn't show it. Check $LIVE"
echo "Done. Send friends: https://github.com/$REPO/releases/latest"
