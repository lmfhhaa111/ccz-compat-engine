#!/usr/bin/env bash
set -euo pipefail

root_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
dotnet="$root_dir/.tools/dotnet/dotnet.exe"
if [[ ! -x "$dotnet" ]]; then
  dotnet="dotnet"
fi

"$dotnet" run \
  --project "$root_dir/tools/功能缺口审计器/功能缺口审计器.csproj" \
  -c Release \
  --no-build \
  -- \
  --项目根目录 "$root_dir" \
  --清单 "$root_dir/功能清单/新金庸功能总清单.json" \
  --输出 "$root_dir/运行报告/功能缺口审计"
