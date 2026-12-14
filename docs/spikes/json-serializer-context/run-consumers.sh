#!/usr/bin/env bash
# Packs the three packages from the current checkout into a throwaway local feed, then builds and runs every consumer
# project in ./consumers against those packages (no project references). Nothing is pushed or published.
# Usage: run-consumers.sh [--aot]    (--aot also runs a NativeAOT publish and executes the native binary; macOS arm64 shown)
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO="$(cd "$HERE/../../.." && pwd)"
WORK="$(mktemp -d)"
FEED="$WORK/feed"; export NUGET_PACKAGES="$WORK/pkgcache"
VERSION="1.5.0-spike.local"
RID="${RID:-osx-arm64}"
mkdir -p "$FEED"

for p in Generator SystemTextJson.Package EFCore; do
  dotnet pack "$REPO/src/LayeredCraft.OptimizedEnums.$p" -c Release -p:Version=$VERSION -o "$FEED" >/dev/null
done

cp -R "$HERE/consumers" "$WORK/consumers"
cat > "$WORK/consumers/nuget.config" <<X
<configuration>
  <packageSources>
    <clear />
    <add key="spike" value="$FEED" />
    <add key="nuget" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="spike"><package pattern="LayeredCraft.OptimizedEnums*" /></packageSource>
    <packageSource key="nuget"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
X
find "$WORK/consumers" -name '*.csproj' -exec sed -i.bak "s/@VERSION@/$VERSION/g" {} \; -exec rm {}.bak \;

for c in app app11 legacy-net8 legacy-net9; do
  echo "== $c"; (cd "$WORK/consumers/$c" && dotnet build -warnaserror 2>&1 | tail -3 && dotnet run --no-build | tail -3)
done
echo "== legacy-ns2 (netstandard2.0 library)"; (cd "$WORK/consumers/legacy-ns2" && dotnet build 2>&1 | tail -3)
if [[ "${1:-}" == "--aot" ]]; then
  echo "== aot"; (cd "$WORK/consumers/aot" && dotnet publish -c Release -r "$RID" -o "$WORK/aot-out" 2>&1 | tail -3 && "$WORK/aot-out/app" | tail -3)
fi
echo "work dir: $WORK"
