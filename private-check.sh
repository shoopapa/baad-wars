# Used by push.sh and release.sh, not run by itself.
# ---- private details must never leave this Mac. The words are looked up here, so they aren't written in this file.
WORDS=("$HOME" "$(id -F)" "$(git config --global user.email || true)" "$(scutil --get LocalHostName 2>/dev/null || true)")
for i in en0 en1; do WORDS+=("$(ipconfig getifaddr $i 2>/dev/null || true)"); done
(( ${#$(id -un)} >= 5 )) && WORDS+=("$(id -un)")
private_check(){ # folder: looks inside every file, also for text stored two bytes per letter
  (cd "$1" && find . -type f -not -path '*/.git/*' -print0 | perl -0ne 'BEGIN { @w = grep { length > 4 } @ARGV; @ARGV = (); $r = join "|", map { join "\\0?", map { quotemeta } split // } @w; }
    chomp; open F, "<:raw", $_ or die "cannot read $_"; { local $/; $d = <F>; } close F;
    if ($d =~ /$r/i || $d =~ /-----BEGIN [A-Z ]*PRIVATE KEY/ || $_ =~ /$r/i) { print "  private detail in $_\n"; $bad = 1 } END { exit($bad ? 1 : 0) }' -- "${WORDS[@]}")
}
