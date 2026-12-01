#!/bin/bash
# Hilo degradación: lo que se puede comprobar sin Unity.
#   1. PruebaPueblos: genera N pueblos (núcleo real + degradacion.json) y vigila canon, repetibilidad y variedad.
#   2. comprobar_textos.py: diálogos y cartas de este hilo contra la gramática, el formato y el guion (si existe).
#   3. ComprobarUnity: compila los scripts de Unity del hilo contra esbozos de UnityEngine (si existe).
# Uso (desde la raíz del proyecto):  bash tools/valdara_degrada/comprobar.sh [pueblos]
# Necesita el SDK de .NET 8 (sin paquetes de NuGet) y Python 3. Sale con 0 si todo va bien.
set -u
cd "$(dirname "$0")" || exit 2
echo "== 1. Pueblos fuera de Unity"
dotnet run -c Release --project PruebaPueblos -- "${1:-500}" || exit 1
if [ -f comprobar_textos.py ]; then
  echo "== 2. Diálogos y cartas"
  python3 comprobar_textos.py || exit 1
fi
if [ -d ComprobarUnity ]; then
  echo "== 3. Tipos contra esbozos de Unity"
  # Las firmas de otros hilos que copia Externos.cs deben seguir tal cual en sus archivos reales.
  while IFS='|' read -r archivo firma; do
    case "$archivo" in \#*|"") continue;; esac
    grep -qF -- "$firma" "../../$archivo" || { echo "FIRMA CAMBIADA en $archivo: $firma"; exit 1; }
  done < ComprobarUnity/firmas_externas.txt
  dotnet build ComprobarUnity -c Release --nologo -v q 2>&1 | grep -E "error CS|Build succeeded|Compilación correcta" | sort -u
  dotnet build ComprobarUnity -c Release --nologo -v q > /dev/null 2>&1 || { echo "NO COMPILA"; exit 1; }
fi
echo "TODO BIEN"
