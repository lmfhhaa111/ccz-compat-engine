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

"$dotnet" publish "$root_dir/src/引擎.游戏/引擎.游戏.csproj" \
  -c Release \
  -r win-x64 \
  --self-contained true \
  -o "$publish_dir"
