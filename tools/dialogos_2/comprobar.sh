#!/bin/bash
# Hilo diálogos 2: lo que se puede comprobar sin Unity.
#   1. ComprobarUnity: compila Partida, Dialogo, Entorno, Integracion, Sonido, Valdara y Cabana contra esbozos de Unity.
#   2. comprobar_dialogos.py (si existe): los diálogos de este hilo contra el formato y la gramática.
# Uso (desde la raíz del proyecto):  bash tools/dialogos_2/comprobar.sh
# Necesita el SDK de .NET 8 (sin paquetes de NuGet) y Python 3. Sale con 0 si todo va bien.
set -u
cd "$(dirname "$0")" || exit 2
echo "== 1. Tipos contra esbozos de Unity"
dotnet build ComprobarUnity -c Release --nologo -v q 2>&1 | grep -E "error CS" | sort -u
dotnet build ComprobarUnity -c Release --nologo -v q > /dev/null 2>&1 || { echo "NO COMPILA"; exit 1; }
echo "COMPILA (contra esbozos; no es el compilador de Unity)"
if [ -f comprobar_dialogos.py ]; then
  echo "== 2. Diálogos"
  python3 comprobar_dialogos.py || exit 1
fi
echo "TODO BIEN"
