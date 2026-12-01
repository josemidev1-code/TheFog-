#!/bin/bash
# Hilo infectados: las comprobaciones que se pueden hacer sin Unity.
#   1. PruebaInfectados: lógica pura (etapas, bombilla, máquina del cazador, cruces) con el motor de este repositorio.
#   2. PruebaCartas: las cartas noche_* con el enganche conectado. Usan la gramática del hilo caminos, así que el motor
#      se saca de la rama indicada (por defecto origin/claude/caminos) con git archive a una carpeta temporal.
#      Si la rama ya está fusionada en este repositorio, pasar «.» como rama.
#   3. ComprobarUnity: compila los componentes de Unity (Assets/Scripts/Infectados) contra los esbozos de UnityEngine.
# Uso (desde la raíz del proyecto):  bash tools/infectados/comprobar.sh [rama del motor] [partidas]
# Necesita el SDK de .NET 8 (sin paquetes de NuGet). Sale con 0 si todo va bien.
set -u
cd "$(dirname "$0")" || exit 2
RAMA="${1:-origin/claude/caminos}"
N="${2:-400}"
FALLO=0

echo "== 1. Lógica pura"
dotnet run -c Release --project PruebaInfectados -- "$N" || FALLO=1

echo "== 2. Cartas de la noche con el motor de $RAMA"
if [ "$RAMA" = "." ]; then
  MOTOR="$(cd ../.. && pwd)"
else
  MOTOR="$(mktemp -d)"
  git -C ../.. archive "$RAMA" Assets/Scripts/Partida Assets/Resources/Cartas Assets/Resources/Vecinos | tar -x -C "$MOTOR" || { echo "No puedo sacar $RAMA (¿git fetch origin claude/caminos?)"; exit 2; }
fi
dotnet run -c Release --project PruebaCartas -p:RaizMotor="$MOTOR" -- "$MOTOR" "$(cd ../.. && pwd)" "$N" || FALLO=1

if [ -d ComprobarUnity ]; then
  echo "== 3. Componentes de Unity contra esbozos"
  dotnet build ComprobarUnity -c Release --nologo -v q 2>&1 | grep -E "error CS|Build succeeded|Compilación correcta" | sort -u
  dotnet build ComprobarUnity -c Release --nologo -v q > /dev/null 2>&1 || { echo "NO COMPILA"; FALLO=1; }
fi

[ "$FALLO" = "0" ] && echo "TODO BIEN" && exit 0
exit 1
