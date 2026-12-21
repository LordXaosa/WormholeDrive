# Builds everything and lays out the release: release/WormholeDrive/ (what players and servers install) and a zip of it.
#   bash tools/package.sh            (add --content to rebuild the block with Keen's builder first)
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; cd "$ROOT"
GAME="C:/Program Files (x86)/Steam/steamapps/common/SpaceEngineers2/Game2"
# The self-contained shader is kept in the repo (the catalog builds from source without node): made fresh here.
node tools/inline_shader.js Shaders/Wormhole/WormholePixel.hlsl WormholeContent/Shaders/Wormhole/WormholePixel.hlsl
# The site's wiki says what this version's settings and prices are.
dotnet run -c Release --project tools/wiki -- . | tail -1
dotnet build -c Release --nologo -v q
# The tests take seconds; the test runner itself now and then loses its test host or hangs. Each try gets three minutes, and a
# stuck one is stopped (only the test hosts it started) and tried again, up to three times. A test that fails stops the release.
for try in 1 2 3; do
  began=$(date +%s)
  if VSTEST_CONNECTION_TIMEOUT=200 timeout 180 dotnet test tests/RulesTests -c Release --nologo -v q > obj/tests.txt 2>&1; then
    grep -E "Passed!|Failed!" obj/tests.txt; break
  fi
  if grep -qE "Failed!|\[FAIL\]|error CS" obj/tests.txt && ! grep -q "Test Run Aborted" obj/tests.txt; then cat obj/tests.txt; echo "NOT RELEASED: a test failed"; exit 1; fi
  echo "TEST RUNNER STUCK OR DROPPED (try $try of 3): stopped and started again"
  powershell -NoProfile -Command "Get-Process testhost -ErrorAction SilentlyContinue | Where-Object { \$_.StartTime -ge [DateTimeOffset]::FromUnixTimeSeconds($began).LocalDateTime } | Stop-Process -Force" || true
  [ "$try" = 3 ] && { tail -5 obj/tests.txt; echo "NOT RELEASED: the test runner hung three times"; exit 1; }
done
[ "$1" = "--content" ] || [ ! -f WormholeContent/Content/definitionsets.vrb ] && bash tools/content/build_content.sh
# Built next to the installed copy: a running game may be using release/WormholeDrive.
STAGE="$ROOT/release/new"; OUT="$STAGE/WormholeDrive"; rm -rf "$STAGE"; mkdir -p "$OUT/WormholeContent/Shaders/Wormhole" "$OUT/Sounds"
cp bin/Release/WormholeDrive.dll bin/Release/0Harmony.dll "$OUT/"
cp Sounds/*.ogg "$OUT/Sounds/"
cp WormholeContent/WormholeDrive.vrgproj "$OUT/WormholeContent/"; cp -r WormholeContent/Content "$OUT/WormholeContent/"
# One self-contained shader file: the game compiles it on first use and needs nothing else of ours.
node tools/inline_shader.js Shaders/Wormhole/WormholePixel.hlsl "$OUT/WormholeContent/Shaders/Wormhole/WormholePixel.hlsl"
cp docs/README.md docs/FIRST-TEST.md docs/INSTALL.txt "$OUT/"; cp docs/0Harmony-LICENSE.txt "$OUT/" 2>/dev/null || true
dotnet run -c Release --project tools/shadercheck -- "$(cygpath -w "$OUT/WormholeContent")" | tail -1
# Nothing is released with a hook that doesn't fit the game.
dotnet run -c Release --project tools/patchcheck -- "$GAME" "$(cygpath -w "$OUT/WormholeDrive.dll")" > obj/patchcheck.txt || true
tail -1 obj/patchcheck.txt; grep -q "ALL CHECKS PASSED" obj/patchcheck.txt || { grep -E "OFF|FAIL|on=False" obj/patchcheck.txt | head; echo "NOT RELEASED"; exit 1; }
bash tools/contentcheck/run.sh | grep -E "G MENU|BLASTS|DRIVE OK|ESCORT OK 3664853177|FAIL|drive component present|unlocked at start"
# The server's start command: the game's own plugin loader must find us through it.
dotnet build tools/startcheck -c Release --nologo -v q >/dev/null
DOTNET_STARTUP_HOOKS="$(cygpath -w "$OUT/WormholeDrive.dll")" tools/startcheck/bin/Release/net10.0-windows/startcheck.exe "$GAME" "$(cygpath -w "${TMPDIR:-/tmp}/wormhole-startcheck")" </dev/null | tail -1
VERSION=$(grep -oE "<Version>[^<]+" WormholeDrive.csproj | cut -c10-)
# Not PowerShell's Compress-Archive: it writes backslashes, which a Linux server unpacks into wrongly named files.
(cd release && rm -f WormholeDrive-*.zip && python -c "import shutil; shutil.make_archive('WormholeDrive-$VERSION', 'zip', 'new', 'WormholeDrive')")
[ -n "$HOLD" ] && echo "HELD: checked, not installed" || bash tools/install_new.sh   # HOLD=1: only to see whether it would pass
ls -la release
