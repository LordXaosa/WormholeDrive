# Prints the namespace of each game type named, from the decompiled tree.
S=/c/Users/Raven/AppData/Local/Temp/claude/s/743084186760/scratchpad/s
for n in "$@"; do f=$(find $S -name "$n.cs" | head -3 | tr '\n' ' '); for x in $f; do echo "$n -> $(basename $(dirname $x))"; done; [ -z "$f" ] && echo "$n -> ?"; done
