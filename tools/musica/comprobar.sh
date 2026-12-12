#!/bin/bash
# Hilo música: lo que se puede comprobar sin Unity.
#   SimuladorMusica: 30 minutos de juego con el director de música (Assets/Scripts/Sonido/Musica/NucleoMusica.cs) y
#   Assets/Resources/Sonido/musica.json; imprime la línea de tiempo de qué suena y comprueba las reglas.
# Uso (desde la raíz del proyecto):  bash tools/musica/comprobar.sh [semillas]
# Necesita el SDK de .NET 8 (sin paquetes de NuGet). Sale con 0 si todo va bien.
set -u
cd "$(dirname "$0")" || exit 2
dotnet run -c Release --project SimuladorMusica -- "${1:-200}" || exit 1
echo "TODO BIEN"
