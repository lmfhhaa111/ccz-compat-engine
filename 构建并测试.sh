#!/usr/bin/env bash
set -euo pipefail

root_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
local_sdk="$root_dir/.tools/dotnet/dotnet.exe"
if [[ -x "$local_sdk" ]]; then
  dotnet="$local_sdk"
else
  dotnet="dotnet"
fi

"$dotnet" restore "$root_dir/曹操传兼容引擎.slnx" --locked-mode
"$dotnet" build "$root_dir/曹操传兼容引擎.slnx" -c Release --no-restore
"$dotnet" test "$root_dir/曹操传兼容引擎.slnx" \
  -c Release \
  --no-build \
  --filter "类别!=真实模组"
"$root_dir/验证当前模组.sh"
"$root_dir/审计功能缺口.sh"
