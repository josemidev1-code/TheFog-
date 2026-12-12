#!/usr/bin/env bash
# Prepara todos los modelos de Tripo del pueblo y los deja en Assets/Models/Retro/Tripo/Valdara/<nombre>/.
# Uso: bash tools/valdara_preparar_tanda.sh <carpeta_con_los_glb> [nombre...]
#   BLENDER="ruta/blender -b --factory-startup -P" para Blender; por defecto, python con bpy de pip.
# Tabla: nombre  archivo_de_Tripo  medida_m  eje(alto|largo)  fondo_min  tris_max  [grande]
set -u
cd "$(dirname "$0")/.."
ORIG="$1"; shift
RUN="${BLENDER:-python3}"
TABLA="
casa_balcon            stone_house_3d_model.glb                    7.2  alto  0.60 20000 grande
casa_anexo             stone_cottage_3d_model__1_.glb              6.6  alto  0.60 20000 grande
casa_porche            rustic_cottage_3d_model.glb                 5.6  alto  0     20000 grande
casa_tejadillos        old_stone_cottage_3d_model__1_.glb          6.4  alto  0.60 20000 grande
casa_dos_plantas       old_stone_cottage_3d_model.glb              7.0  alto  0.60 20000 grande
casa_rejas             old_house_3d_model.glb                      7.0  alto  0.60 20000 grande
casa_alta              old_stone_house_3d_model.glb                8.4  alto  0.60 20000 grande
casa_baja              small_stone_house_3d_model.glb              4.6  alto  0.60 20000 grande
casa_estrecha          stone_cottage_3d_model.glb                  8.2  alto  0.75 20000 grande
casa_piedra_grande     stone_cottage_3d_model__2_.glb              7.0  alto  0.60 24000 grande
pisos_balcones         old_apartment_building_3d_model.glb         13.5 alto  0.55 20000 grande
pisos_portal           old_apartment_building_3d_model__1_.glb     13.5 alto  0.55 20000 grande
coche_berlina          8cde00a3-9bda-4081-98be-56974166bb26.glb    4.4  largo 0     20000
coche_utilitario       vintage_car_3d_model.glb                    3.7  largo 0     20000
coche_compacto         vintage_car_3d_model__1_.glb                4.0  largo 0     20000
todoterreno            vintage_suv_3d_model.glb                    4.0  largo 0     20000
banco                  wooden_park_bench_3d_model.glb              1.8  largo 0     20000
papelera               trash_can_3d_model.glb                      1.05 alto  0     20000
farola_calle           vintage_street_lamp_3d_model.glb            4.2  alto  0     20000 pie
"
only=" $* "
echo "$TABLA" | while read -r nombre glb medida eje fondo tris big; do
  [ -z "$nombre" ] && continue
  [ $# -gt 0 ] && [[ "$only" != *" $nombre "* ]] && continue
  dest="Assets/Models/Retro/Tripo/Valdara/$nombre"
  rm -rf "$dest"; mkdir -p "$dest"
  $RUN tools/valdara_preparar.py -- "$ORIG/$glb" "$dest" "$nombre" "$medida" "$eje" "$fondo" "$tris" $big 2>&1 | grep -E "VALDARA_PREPARAR|Error" || echo "$nombre: FALLO"
  python3 tools/valdara_texturas.py "$dest"
done
