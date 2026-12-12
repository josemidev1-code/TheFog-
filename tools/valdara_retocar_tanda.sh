#!/usr/bin/env bash
# Retoca las casas y los pisos de Tripo del pueblo (ya preparados con valdara_preparar_tanda.sh) para la imagen del juego.
# Uso: bash tools/valdara_retocar_tanda.sh [nombre...]     (se pasa una sola vez: parte de las texturas de la preparación)
#   BLENDER="ruta/blender" si no está en el PATH.
# Tabla: nombre  corte_trasera_m (0 = no se toca: ya tiene ventanas, o la copia salía mal)  tamaño_px  saturación
set -u
cd "$(dirname "$0")/.."
BL="${BLENDER:-blender}"
TABLA="
casa_estrecha       4.3  512  1.3
casa_alta           0    512  1.3
casa_balcon         3.7  512  1.3
casa_rejas          0    512  1.3
casa_porche         0    512  1.3
casa_dos_plantas    3.3  512  1.3
casa_baja           0    512  1.3
casa_piedra_grande  0    512  1.3
casa_anexo          3.3  512  1.3
casa_tejadillos     0    512  1.3
pisos_balcones      0    1024 0.85
pisos_portal        3.9  1024 0.85
"
only=" $* "
echo "$TABLA" | while read -r nombre corte tam sat; do
  [ -z "$nombre" ] && continue
  [ $# -gt 0 ] && [[ "$only" != *" $nombre "* ]] && continue
  dest="Assets/Models/Retro/Tripo/Valdara/$nombre"
  [ -f "$dest/${nombre}_Grande_Color.jpg" ] || { echo "$nombre: ya retocada (no hay .jpg de la preparación)"; continue; }
  if [ "$corte" != "0" ]; then
    "$BL" -b --factory-startup -P tools/valdara_retocar.py -- "$dest" "$nombre" "$corte" 2>&1 | grep -E "VALDARA_RETOCAR|Error" || echo "$nombre: FALLO en la trasera"
  fi
  python tools/valdara_retocar_textura.py "$dest" "$nombre" "$tam" "$sat"
done
