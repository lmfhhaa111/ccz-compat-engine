#!/usr/bin/env bash
set -euo pipefail

root_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
local_sdk="$root_dir/.tools/dotnet/dotnet.exe"
if [[ -x "$local_sdk" ]]; then
  dotnet="$local_sdk"
else
  dotnet="dotnet"
fi

local_source_file="$root_dir/.local/原始模组目录.txt"
if [[ -n "${1:-}" ]]; then
  source_dir="$1"
elif [[ -n "${CCZ_MOD_SOURCE_DIR:-}" ]]; then
  source_dir="$CCZ_MOD_SOURCE_DIR"
elif [[ -f "$local_source_file" ]]; then
  IFS= read -r source_dir < "$local_source_file"
  source_dir="${source_dir%$'\r'}"
else
  source_dir=""
fi
output_dir="${2:-$root_dir/已转换模组/新金庸群侠传2}"

if [[ -z "$source_dir" ]]; then
  echo "用法：bash ./导入当前模组.sh <原始MOD目录> [输出目录]" >&2
  echo "也可以设置CCZ_MOD_SOURCE_DIR，或写入.local/原始模组目录.txt。" >&2
  exit 2
fi

"$dotnet" run \
  --project "$root_dir/tools/模组导入器/模组导入器.csproj" \
  -c Release \
  --no-build \
  -- \
  "$source_dir" \
  "$output_dir"
