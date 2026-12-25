#!/bin/zsh
# ./push.sh "What changed"   save the shipped game to GitHub. This doesn't update anyone's game: that's ship.sh (people who join you) and release.sh (everyone).
# Run it right after ./ship.sh. Needs `gh` logged in to the account that owns the repo.
set -e -o pipefail
cd "${0:A:h}"
stop(){ echo "Not pushed: $1"; exit 1 }
source ./private-check.sh
TMP=$(mktemp -d); trap 'rm -rf "$TMP"' EXIT
[[ "$(git branch --show-current)" == main ]] || stop "this folder isn't on main"

if [[ -n "$(git status --porcelain)" ]]; then
  [[ -n "$1" ]] || stop 'say what changed: ./push.sh "What changed"'
  # Newer than the last shipped update = somebody may be halfway through a change
  LAST=("$HOME/Library/Application Support/Baad/Baad Wars/updates"/*.baad(Nom[1]))
  [[ -n $LAST ]] || stop "nothing has been shipped yet, run ./ship.sh first"
  NEWER=$(git ls-files -mo --exclude-standard Assets/Scripts | while read -r f; do [[ "$f" -nt "$LAST" ]] && echo "$f"; done || true); [[ -z $NEWER ]] || stop "changed since the last ./ship.sh:"$'\n'"$NEWER"
  git add -A
  git checkout-index -a --prefix="$TMP/new/"; private_check "$TMP/new" || { git reset -q; stop "take those details out first"; }
  git commit -q -m "$1" -m "Co-Authored-By: Claude Code <noreply@anthropic.com>"
fi
[[ -z "$(git log --format='%ae%n%ce' | grep -v '@users.noreply.github.com$' | grep -v '^noreply@github.com$' || true)" ]] || stop "a commit uses a real email address"
mkdir "$TMP/head"; git archive HEAD | tar -x -C "$TMP/head"; private_check "$TMP/head" || stop "take those details out, and redo the commits that aren't on GitHub yet"

REPO=$(git remote get-url origin | sed -E 's#.*github\.com[:/]##; s#\.git$##')
export GH_TOKEN=$(gh auth token -u "${REPO%%/*}") # the owner's account, without switching the active one
git -c credential.https://github.com.helper= -c 'credential.https://github.com.helper=!gh auth git-credential' push -q origin HEAD:main || stop "GitHub has changes this folder doesn't. Run: git pull --rebase"
[[ "$(git ls-remote origin refs/heads/main | cut -f1)" == "$(git rev-parse HEAD)" ]] || stop "GitHub doesn't show the new commit"
echo "GitHub is up to date: $(git log -1 --format='%h %s')"
