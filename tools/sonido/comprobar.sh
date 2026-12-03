#!/bin/bash
# Hilo sonido y silencio: lo que se puede comprobar sin Unity.
#   SimuladorSilencio: 30 minutos de juego con el director de silencio (Assets/Scripts/Sonido/Silencio) y
#   Assets/Resources/Sonido/silencio.json; imprime la línea de tiempo y comprueba presupuesto, memoria y hueco.
# Uso (desde la raíz del proyecto):  bash tools/sonido/comprobar.sh [semillas]
# Necesita el SDK de .NET 8 (sin paquetes de NuGet). Sale con 0 si todo va bien.
set -u
cd "$(dirname "$0")" || exit 2
dotnet run -c Release --project SimuladorSilencio -- "${1:-300}" || exit 1
echo "TODO BIEN"
