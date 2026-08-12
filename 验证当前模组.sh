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

local_eex54_source_file="$root_dir/.local/EEX54隔离包目录.txt"
if [[ -n "${2:-}" ]]; then
  eex54_package_dir="$2"
elif [[ -n "${CCZ_EEX54_PACKAGE_DIR:-}" ]]; then
  eex54_package_dir="$CCZ_EEX54_PACKAGE_DIR"
elif [[ -f "$local_eex54_source_file" ]]; then
  IFS= read -r eex54_package_dir < "$local_eex54_source_file"
  eex54_package_dir="${eex54_package_dir%$'\r'}"
else
  eex54_package_dir=""
fi

if [[ -z "$mod_dir" ]]; then
  echo "用法：bash ./验证当前模组.sh <原始MOD目录> <EEX54隔离包目录>" >&2
  echo "也可以设置CCZ_MOD_SOURCE_DIR，或写入.local/原始模组目录.txt。" >&2
  exit 2
fi

if [[ -z "$eex54_package_dir" ]]; then
  echo "缺少EEX54独立隔离包目录：请提供第二位置参数、设置CCZ_EEX54_PACKAGE_DIR，或写入.local/EEX54隔离包目录.txt。" >&2
  exit 2
fi

if [[ ! -f "$mod_dir/DATA.E5" || ! -f "$mod_dir/ITEM.E5" ]]; then
  echo "当前模组目录缺少DATA.E5或ITEM.E5：$mod_dir" >&2
  exit 1
fi

if [[ ! -d "$eex54_package_dir" || ! -f "$eex54_package_dir/模组清单.json" ]]; then
  echo "EEX54隔离包目录缺少模组清单.json：$eex54_package_dir" >&2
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
E5_TEST_EEX54_PACKAGE_DIR="$eex54_package_dir" \
  "$dotnet" test "$root_dir/tests/引擎.基础测试/引擎.基础测试.csproj" \
  -c Release \
  --no-build \
  --filter "类别=真实模组"

echo "真实模组验证完成，使用的全新转换包：$package_dir"
echo "EEX54验证完成，使用的独立完整格式2隔离包：$eex54_package_dir"
