#!/bin/bash
# Hilo cabaña: las dos comprobaciones que se pueden hacer sin Unity.
#   1. ComprobarUnity: compila Partida, Dialogo, Entorno, Integracion, Sonido, Valdara y Cabana contra esbozos de Unity (C# 9).
#   2. PruebaCabana: valida cabana.json y viaje.json, compone miles de viajes y juega N partidas de tres días
#      (mañana, furgoneta, paradas, campana, vuelta, tarde y noche) con el motor real.
# Uso (desde la raíz del proyecto):  bash tools/cabana/comprobar.sh [partidas]
# Necesita el SDK de .NET 8 (sin paquetes de NuGet). Sale con 0 si todo va bien.
set -u
cd "$(dirname "$0")" || exit 2
echo "== 0. Tipos contra esbozos de Unity"
dotnet build ComprobarUnity -c Release --nologo -v q 2>&1 | grep -E "error CS" | sort -u
dotnet build ComprobarUnity -c Release --nologo -v q > /dev/null 2>&1 || { echo "NO COMPILA"; exit 1; }
echo "COMPILA (contra esbozos; no es el compilador de Unity)"
dotnet run -c Release --project PruebaCabana -- "${1:-300}" || exit 1
echo "TODO BIEN"
