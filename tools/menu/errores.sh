#!/bin/bash
# Lista corta de errores de ComprobarUnity (archivo(línea): mensaje).
cd "$(dirname "$0")"
R="$(cd ../.. && pwd)/"
dotnet build ComprobarUnity -c Release --nologo -v q 2>&1 | grep -E "error CS" | sed -e "s#^$R##" -e 's# \[/.*##' | sort -u
