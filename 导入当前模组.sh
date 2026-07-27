#!/usr/bin/env bash
set -euo pipefail

root_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
local_sdk="$root_dir/.tools/dotnet/dotnet.exe"
if [[ -x "$local_sdk" ]]; then
  dotnet="$local_sdk"
else
  dotnet="dotnet"
fi

source_dir="${1:-<原始MOD目录>}"
output_dir="${2:-$root_dir/已转换模组/新金庸群侠传2}"

"$dotnet" run \
  --project "$root_dir/tools/模组导入器/模组导入器.csproj" \
  -c Release \
  --no-build \
  -- \
  "$source_dir" \
  "$output_dir"
