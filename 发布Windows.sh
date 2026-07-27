#!/usr/bin/env bash
set -euo pipefail

root_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
local_sdk="$root_dir/.tools/dotnet/dotnet.exe"
if [[ -x "$local_sdk" ]]; then
  dotnet="$local_sdk"
else
  dotnet="dotnet"
fi

publish_dir="$root_dir/发布/win-x64"
case "$publish_dir" in
  "$root_dir"/发布/*) rm -rf -- "$publish_dir" ;;
  *) echo "拒绝清理意外发布路径：$publish_dir" >&2; exit 1 ;;
esac

"$dotnet" restore "$root_dir/曹操传兼容引擎.slnx" --locked-mode
"$dotnet" publish "$root_dir/src/引擎.游戏/引擎.游戏.csproj" \
  -c Release \
  -r win-x64 \
  --self-contained true \
  -p:DebugSymbols=false \
  -p:DebugType=None \
  --no-restore \
  -o "$publish_dir"

source_mod="${1:-$root_dir/已转换模组/新金庸群侠传2}"
if [[ ! -d "$source_mod" ]]; then
  echo "缺少已经核对的转换MOD包目录：$source_mod" >&2
  exit 1
fi
source_mod="$(cd "$source_mod" && pwd)"
target_mod="$publish_dir/模组/新金庸群侠传2"
if [[ ! -f "$source_mod/模组清单.json" ]]; then
  echo "缺少已经核对的转换MOD包：$source_mod" >&2
  exit 1
fi

mkdir -p "$target_mod"
cp -R "$source_mod"/. "$target_mod"/
cp "$root_dir/docs/第一版试玩说明.md" "$publish_dir/试玩说明.md"
