#!/bin/bash
# Hilo menú: lo que se puede comprobar sin Unity.
#   1. ComprobarUnity: compila los scripts del juego (Partida, Dialogo, Entorno, Integracion, Sonido, Valdara, Cabana,
#      Infectados, Muerte, Pixel, Menu y Assets/Editor/Build) contra esbozos de UnityEngine/UnityEditor (C# 9).
#   2. PruebaGuardado: lógica pura del guardado completo (guardar, cargar, versión distinta, archivo corrupto, muerte y
#      vuelta, semilla) y N partidas reales guardadas y cargadas a mitad; y el cierre de la demo.
#   3. Simulador del motor (tools/simulador_partida): 0 avisos de datos y guardar/cargar idéntico.
# Uso (desde la raíz del proyecto):  bash tools/menu/comprobar.sh [partidas]
# Necesita el SDK de .NET 8 (sin paquetes de NuGet). Sale con 0 si todo va bien.
set -u
cd "$(dirname "$0")" || exit 2
echo "== 1. Tipos contra esbozos de Unity"
E=$(./errores.sh)
if [ -n "$E" ]; then echo "$E"; echo "NO COMPILA"; exit 1; fi
echo "0 errores"
echo "== 2. Guardado y cierre de la demo fuera de Unity"
dotnet run -c Release --project PruebaGuardado -- "${1:-300}" || exit 1
echo "== 3. Simulador del motor"
(cd ../simulador_partida && dotnet run --project Simulador -c Release -- "${1:-300}" | grep -E "^== (Guardar|Avisos)") || exit 1
echo "TODO BIEN"
