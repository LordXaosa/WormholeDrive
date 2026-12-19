# Builds and lists each compile error once, with paths shortened.
cd "$(dirname "$0")/.." && dotnet build -c Release --nologo -v q 2>&1 | grep -E "error" | grep -oE "(Game|Rules|SE2Core|obj)[^(]*\([0-9,]+\): error [A-Z0-9]+: [^[]*" | sort -u | head -${1:-40}
