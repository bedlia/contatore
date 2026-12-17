#!/usr/bin/env bash
# Build da Linux: Mono (riferimenti .NET Framework 4.8) + NSIS
# Su Windows in alternativa: dotnet build -c Release (usa Contatore.csproj)
set -euo pipefail
cd "$(dirname "$0")"
API=/usr/lib/mono/4.8-api
mkdir -p out
mcs -target:winexe -optimize+ -nostdlib -noconfig \
  -r:$API/mscorlib.dll -r:$API/System.dll -r:$API/System.Core.dll -r:$API/System.Drawing.dll -r:$API/System.Windows.Forms.dll \
  -win32icon:app.ico -out:out/Contatore.exe *.cs
makensis -V2 installer.nsi
