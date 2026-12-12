#!/usr/bin/env bash
# THE FOG · Monta el vídeo del informativo del prólogo (Assets/StreamingAssets/Video/noticia_valdara.mp4)
# a partir de las tomas de Higgsfield y las frases del locutor hechas con ElevenLabs.
#
# Uso:   bash tools/medios/montar_informativo.sh <carpeta_de_entrada> [salida.mp4]
#
# En <carpeta_de_entrada> tiene que haber (nombres exactos, ver docs/medios/VIDEO_TELE_HIGGSFIELD.md):
#   T01.mp4 … T11.mp4    las once tomas de vídeo, en orden (da igual su tamaño, duración y si traen sonido)
#   L01.mp3 … L10.mp3    las diez frases del locutor (también valen .wav)
#   sintonia.mp3         opcional: la sintonía de la cabecera (Suno), unos 3,5 s
#
# Qué hace: corta cada toma a la duración exacta de su tramo, la pasa a 4:3 y 320 × 240, le pone aspecto de
# VHS grabado de la tele (color lavado, ruido, sangrado de color, algo de desenfoque), coloca cada frase al
# principio de su tramo y lo junta todo en un MP4 (H.264 + AAC) de 65,1 s.
# Necesita ffmpeg y ffprobe. Avisa si una frase dura más que su tramo (habría que regenerarla más rápida).
set -euo pipefail

ENT="${1:?Falta la carpeta de entrada}"
SAL="${2:-noticia_valdara.mp4}"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

# Tramos que espera el juego (BosqueJuegoFases.cs: 3,6 s de cabecera y luego, por frase, segundos + 0,35).
# Toma:      T01   T02   T03   T04   T05   T06   T07   T08   T09   T10   T11
DUR=(        3.60  5.35  6.85  6.35  6.85  6.85  6.35  6.85  5.85  5.85  4.35 )
# Frase:     L01 va en T02, L02 en T03… L10 en T11. Lo que puede durar como mucho cada frase:
MAXL=(       5.00  6.50  6.00  6.50  6.50  6.00  6.50  5.50  5.50  4.00 )

buscar() { for e in mp3 wav m4a; do [ -f "$ENT/$1.$e" ] && { echo "$ENT/$1.$e"; return; }; done; echo ""; }

# 1. Tomas de vídeo
LISTA="$TMP/lista.txt"; : > "$LISTA"
for i in $(seq 1 11); do
  n=$(printf "T%02d" "$i"); f="$ENT/$n.mp4"
  [ -f "$f" ] || { echo "Falta $f"; exit 1; }
  d=${DUR[$((i-1))]}
  real=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$f")
  if awk "BEGIN{exit !($real < $d)}"; then
    echo "Aviso: $n dura $real s y su tramo pide $d s: se congela el último fotograma para rellenar."
  fi
  ffmpeg -v error -y -i "$f" -an -filter_complex "\
[0:v]fps=25,scale=-2:480,crop=min(iw\,ih*4/3):ih,scale=320:240:flags=area,setsar=1,\
tpad=stop_mode=clone:stop_duration=$d,trim=duration=$d,setpts=PTS-STARTPTS,\
eq=saturation=0.62:contrast=1.08:brightness=-0.02:gamma=0.95,\
chromashift=cbh=2:crh=-2,gblur=sigma=0.6,noise=alls=10:allf=t,format=yuv420p[v]" \
    -map "[v]" -c:v libx264 -preset medium -crf 18 "$TMP/$n.mp4"
  echo "file '$TMP/$n.mp4'" >> "$LISTA"
done
ffmpeg -v error -y -f concat -safe 0 -i "$LISTA" -c copy "$TMP/video.mp4"

# 2. Sonido: sintonía en 0 y cada frase al principio de su tramo
ENTRADAS=(); FILTRO=""; k=0; inicio=0
SINT=$(buscar sintonia)
if [ -n "$SINT" ]; then ENTRADAS+=(-i "$SINT"); FILTRO+="[$k:a]atrim=0:3.6,afade=t=out:st=3.1:d=0.5,aresample=48000[a$k];"; k=$((k+1)); fi
inicio=3.60
for i in $(seq 1 10); do
  n=$(printf "L%02d" "$i"); f=$(buscar "$n")
  [ -n "$f" ] || { echo "Falta $ENT/$n.mp3"; exit 1; }
  dl=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$f")
  max=${MAXL[$((i-1))]}
  if awk "BEGIN{exit !($dl > $max)}"; then
    echo "Aviso: $n dura $dl s y el subtítulo del juego solo dura $max s. Regenerala más rápida o recórtale silencios."
  fi
  ms=$(awk "BEGIN{printf \"%d\", $inicio*1000}")
  ENTRADAS+=(-i "$f")
  FILTRO+="[$k:a]aresample=48000,highpass=f=180,lowpass=f=6500,acompressor=threshold=-18dB:ratio=3,adelay=${ms}|${ms}[a$k];"
  k=$((k+1))
  inicio=$(awk "BEGIN{print $inicio + ${DUR[$i]}}")
done
MEZCLA=""; for j in $(seq 0 $((k-1))); do MEZCLA+="[a$j]"; done
FILTRO+="${MEZCLA}amix=inputs=$k:normalize=0,apad=whole_dur=65.1,atrim=0:65.1[a]"
ffmpeg -v error -y "${ENTRADAS[@]}" -filter_complex "$FILTRO" -map "[a]" -ac 2 -c:a pcm_s16le "$TMP/audio.wav"

# 3. Juntar
ffmpeg -v error -y -i "$TMP/video.mp4" -i "$TMP/audio.wav" -map 0:v -map 1:a -c:v copy -c:a aac -b:a 128k \
  -t 65.1 -movflags +faststart "$SAL"
echo "Hecho: $SAL ($(ffprobe -v error -show_entries format=duration -of csv=p=0 "$SAL") s)."
echo "Cópialo a Assets/StreamingAssets/Video/noticia_valdara.mp4"
