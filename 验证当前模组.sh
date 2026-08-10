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
  mod_dir="$1"
elif [[ -n "${CCZ_MOD_SOURCE_DIR:-}" ]]; then
  mod_dir="$CCZ_MOD_SOURCE_DIR"
elif [[ -f "$local_source_file" ]]; then
  IFS= read -r mod_dir < "$local_source_file"
  mod_dir="${mod_dir%$'\r'}"
else
  mod_dir=""
fi

if [[ -z "$mod_dir" ]]; then
  echo "用法：bash ./验证当前模组.sh <原始MOD目录>" >&2
  echo "也可以设置CCZ_MOD_SOURCE_DIR，或写入.local/原始模组目录.txt。" >&2
  exit 2
fi

if [[ ! -f "$mod_dir/DATA.E5" || ! -f "$mod_dir/ITEM.E5" ]]; then
  echo "当前模组目录缺少DATA.E5或ITEM.E5：$mod_dir" >&2
  exit 1
fi

stamp="$(date -u +%Y%m%dT%H%M%SZ)_$$"
package_dir="$root_dir/运行报告/正式模组回归/验证包_$stamp"

E5_TEST_MOD_DIR="$mod_dir" \
  "$dotnet" test "$root_dir/tests/引擎.导入测试/引擎.导入测试.csproj" \
  -c Release \
  --no-build \
  --filter "类别=真实模组"

"$root_dir/导入当前模组.sh" "$mod_dir" "$package_dir"

E5_TEST_PACKAGE_DIR="$package_dir" \
  "$dotnet" test "$root_dir/tests/引擎.基础测试/引擎.基础测试.csproj" \
  -c Release \
  --no-build \
  --filter "类别=真实模组"

echo "真实模组验证完成，使用的全新转换包：$package_dir"
