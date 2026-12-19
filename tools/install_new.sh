# Puts the freshly built release/new in place of release/WormholeDrive. Windows refuses to move the folder while a game has
# its DLL loaded, so it is all or nothing: never half an update.
cd "$(dirname "$0")/../release" || exit 1
[ -d new/WormholeDrive ] || { echo "nothing new to put in place"; exit 0; }
rm -rf old
if [ -d WormholeDrive ] && ! mv WormholeDrive old 2>/dev/null; then echo "WAITING: the game is using release/WormholeDrive; close it and run this again"; exit 0; fi
mv new/WormholeDrive WormholeDrive && rm -rf old new && echo "UPDATED release/WormholeDrive"
