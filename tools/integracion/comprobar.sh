#!/bin/bash
# Hilo integración: las dos comprobaciones que se pueden hacer sin Unity.
#   1. ComprobarUnity: compila Partida, Dialogo, Entorno, Integracion y la prueba del bosque contra esbozos de Unity (C# 9).
#   2. PruebaFlujo: juega N partidas del bucle de días (núcleo real del motor + integración) por cada rama de Fred.
# Uso (desde la raíz del proyecto):  bash tools/integracion/comprobar.sh [partidas]
# Necesita el SDK de .NET 8 (sin paquetes de NuGet). Sale con 0 si todo va bien.
set -u
cd "$(dirname "$0")" || exit 2
echo "== 1. Tipos contra esbozos de Unity"
dotnet build ComprobarUnity -c Release --nologo -v q 2>&1 | grep -E "error CS|Build succeeded|Compilación correcta" | sort -u
dotnet build ComprobarUnity -c Release --nologo -v q > /dev/null 2>&1 || { echo "NO COMPILA"; exit 1; }
echo "== 2. Bucle de días fuera de Unity"
dotnet run -c Release --project PruebaFlujo -- "${1:-200}" || exit 1
echo "TODO BIEN"
