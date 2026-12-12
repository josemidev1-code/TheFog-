#!/bin/bash
# Hilo fauna: lo que se puede comprobar sin Unity.
#   1. PruebaFauna: la lógica de la vida del lugar (Assets/Scripts/Fauna/Nucleo) con Assets/Resources/Fauna/fauna.json:
#      qué suena en cada lugar y hora, que calla en el hueco, con niebla 3+ y con un cazador cerca, la frecuencia de las
#      sombras, que nunca se acercan ni se ven a menos de 25 m, la ambigua, la ventana; y dibuja las siluetas en
#      tools/fauna/siluetas.png.
#   2. ComprobarUnity: compila los componentes de Unity de Fauna (y todo lo que tocan) contra los esbozos de UnityEngine.
# Uso (desde la raíz del proyecto):  bash tools/fauna/comprobar.sh [semillas]
# Necesita el SDK de .NET 8 (sin paquetes de NuGet). Sale con 0 si todo va bien.
set -u
cd "$(dirname "$0")" || exit 2
echo "== A. Lógica y datos"
dotnet run -c Release --project PruebaFauna -- "${1:-200}" || exit 1
if [ -d ComprobarUnity ]; then
  echo "== B. Componentes de Unity contra esbozos"
  dotnet build ComprobarUnity -c Release --nologo -v q 2>&1 | grep -E "error CS" | sed -e "s#^$(cd ../.. && pwd)/##" -e 's# \[/.*##' | sort -u
  dotnet build ComprobarUnity -c Release --nologo -v q > /dev/null 2>&1 || { echo "NO COMPILA"; exit 1; }
  echo "COMPILA (contra esbozos; no es el compilador de Unity)"
fi
echo "TODO BIEN"
