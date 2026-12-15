#!/usr/bin/env bash
# Repeatable package-consumer check (CI: .github/workflows/package-consumers.yaml). Packs the three packages from the current checkout into a throwaway local feed, then builds and runs every consumer
# project in ./consumers against those packages (no project references). Nothing is pushed or published.
# Usage: run-consumers.sh [--aot]    (--aot also runs a NativeAOT publish and executes the native binary; macOS arm64 shown)
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO="$(cd "$HERE/../.." && pwd)"
# Physical path: on macOS mktemp returns /var/..., which MSBuild resolves to /private/var/...; NuGet then treats a ProjectReference as a different project and drops it.
WORK="$(cd "$(mktemp -d)" && pwd -P)"
FEED="$WORK/feed"; export NUGET_PACKAGES="$WORK/pkgcache"
VERSION="2.0.0-local"
mkdir -p "$FEED"

for p in Generator SystemTextJson.Package EFCore; do
  dotnet pack "$REPO/src/LayeredCraft.OptimizedEnums.$p" -c Release -p:Version=$VERSION -o "$FEED" -nologo -v minimal
done

mkdir -p "$WORK/consumers"; cp -R "$HERE"/. "$WORK/consumers/"; rm -f "$WORK/consumers/run-consumers.sh"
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

for c in app app11 efcore efcore11 efcore-layered; do
  echo "== $c"; (cd "$WORK/consumers/$c" && dotnet build -warnaserror 2>&1 | grep -E " error |Error\(s\)|Warning\(s\)" | sort -u | tail -6 && ! dotnet build -warnaserror --no-incremental 2>&1 | grep -E "CS0436|SYSLIB1220" && dotnet run --no-build | tail -3)
done
echo "== unsupported-net9 (2.0 supports net10.0+; restore must fail clearly)"
(cd "$WORK/consumers/unsupported-net9" && out="$(dotnet restore 2>&1 || true)" && grep -q "NU1202" <<<"$out" && echo "NU1202 reported: net9.0 is unsupported")
echo "== same-assembly-explicit (explicit [JsonConverter]: no OE2005, works)"
(cd "$WORK/consumers/same-assembly-explicit" && dotnet build -warnaserror 2>&1 | tail -3 && dotnet run --no-build | tail -3)
echo "== gate-same-assembly-stamp (stamped only: OE2005 must warn, runtime must fail)"
(cd "$WORK/consumers/gate-same-assembly-stamp" \
  && build_out="$(dotnet build -p:TreatWarningsAsErrors=false 2>&1)" && grep -q "warning OE2005" <<<"$build_out" && echo "OE2005 reported" \
  && { run_out="$(dotnet run --no-build 2>&1)" && { echo "expected the stamped-only context to fail at runtime"; exit 1; } || true; } \
  && grep -q "JsonException" <<<"$run_out" && echo "runtime fails as documented (JsonException)")
if [[ "${1:-}" == "--aot" ]]; then
  echo "== aot"; (cd "$WORK/consumers/aot" && dotnet publish -c Release --use-current-runtime -o "$WORK/aot-out" 2>&1 | tail -3 && "$WORK/aot-out/app" | tail -3)
fi
echo "work dir: $WORK"
