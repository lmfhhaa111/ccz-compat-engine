#!/usr/bin/env bash
set -euo pipefail

root_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
local_sdk="$root_dir/.tools/dotnet/dotnet.exe"
if [[ -x "$local_sdk" ]]; then
  dotnet="$local_sdk"
else
  dotnet="dotnet"
fi

mod_dir="${1:-<原始MOD目录>}"
if [[ ! -f "$mod_dir/DATA.E5" || ! -f "$mod_dir/ITEM.E5" ]]; then
  echo "当前模组目录缺少DATA.E5或ITEM.E5：$mod_dir" >&2
  exit 1
fi

E5_TEST_MOD_DIR="$mod_dir" \
  "$dotnet" test "$root_dir/tests/引擎.导入测试/引擎.导入测试.csproj" \
  -c Release \
  --no-build \
  --filter "类别=真实模组"
