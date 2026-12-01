#!/bin/bash
# Hilo vistas: lo que se puede comprobar sin Unity.
#   1. ComprobarUnity: compila Partida, Dialogo, Entorno, Integracion, Sonido, Valdara, Cabana y Vistas contra esbozos de Unity.
#   2. PruebaVistas (si existe): valida los JSON de Resources/Vistas y compone transiciones y vistas de muchas partidas.
# Uso (desde la raíz del proyecto):  bash tools/vistas/comprobar.sh [partidas]
# Necesita el SDK de .NET 8 (sin paquetes de NuGet). Sale con 0 si todo va bien.
set -u
cd "$(dirname "$0")" || exit 2
echo "== 1. Tipos contra esbozos de Unity"
dotnet build ComprobarUnity -c Release --nologo -v q 2>&1 | grep -E "error CS" | sort -u
dotnet build ComprobarUnity -c Release --nologo -v q > /dev/null 2>&1 || { echo "NO COMPILA"; exit 1; }
echo "COMPILA (contra esbozos; no es el compilador de Unity)"
if [ -d PruebaVistas ]; then
  echo "== 2. Datos y composición"
  dotnet run -c Release --project PruebaVistas -- "${1:-500}" || exit 1
fi
echo "TODO BIEN"
