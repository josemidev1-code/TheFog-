#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Hilo diálogos 2: comprueba los diálogos y las cartas de este hilo sin Unity.

Usa el comprobador del hilo degradación (tools/valdara_degrada/comprobar_textos.py): JSON, grafo sin cabos sueltos, a todos
los nodos se llega, opciones de ocho palabras como mucho, turnos de tres frases como mucho, gramática de efectos y condiciones,
imágenes de IMAGENES.md y regla 2 + 1. Lo único distinto: estos diálogos no cobran parada (ocurren en la cabaña, en la emisora o
en la puerta; fred_valla la cobra su enganche de degradacion.json), así que ese fallo no cuenta aquí.
Además: que las cartas dlg_* apuntan a un diálogo que existe y que las imágenes de los diálogos tienen nombre de sitio
para la tarjeta oscura (Retratos/lugares.json).
Uso: python3 tools/dialogos_2/comprobar_dialogos.py
"""
import json, os, sys
AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(AQUI, "..", "valdara_degrada"))
import comprobar_textos as ct

DIALOGOS = ["fred_julian", "fred_plan", "fred_valla", "salcedo_manana", "mara_llegada",
            "puerta_hablar_remedios", "puerta_hablar_tomas", "puerta_hablar_matias", "puerta_hablar_pilar",
            "puerta_hablar_elena", "puerta_hablar_maruja", "puerta_hablar_fred"]
CARTAS_DLG = ["dlg_fred_julian", "dlg_fred_julian_tarde", "dlg_fred_plan", "dlg_salcedo_manana", "dlg_salcedo_manana_sabado", "dlg_mara_llegada"]
# IMAGENES.md: las de los diálogos de este hilo (más mirilla_fred, que se pide: IMAGENES.md no la tiene).
ct.IMAGENES |= set("""fred_cocina fred_escalon fred_bar fred_valla emisora emisora_canal5 mara_control
mirilla_remedios mirilla_remedios_infectada mirilla_tomas mirilla_tomas_infectado mirilla_matias mirilla_matias_infectado
mirilla_pilar mirilla_pilar_infectada mirilla_elena mirilla_maruja mirilla_ojo
mirilla_fred""".split())


def main():
    print("Diálogos:")
    for n in DIALOGOS:
        antes = len(ct.fallos)
        d = ct.comprobar_dialogo(n, False)
        # Estos diálogos no cobran parada.
        ct.fallos[antes:] = [f for f in ct.fallos[antes:] if "no cobra ninguna parada" not in f]
        if d:
            lug = json.load(open(os.path.join(ct.RAIZ, "Assets", "Resources", "Retratos", "lugares.json"), encoding="utf-8"))
            ids = {l["id"] for l in lug["lugares"]}
            imgs = {d.get("imagen")} | {x.get("imagen") for x in d["nodos"] if x.get("imagen")}
            for i in imgs:
                k = i
                while k and k not in ids and "_" in k: k = k.rsplit("_", 1)[0]
                if k not in ids and not d.get("lugar"): ct.avisos.append("diálogo %s: la imagen %s no tiene sitio en lugares.json" % (n, i))
    print("Cartas que son conversaciones:")
    for c in CARTAS_DLG:
        ruta = os.path.join(ct.RAIZ, "Assets", "Resources", "Cartas", c + ".json")
        if not os.path.exists(ruta): ct.fallos.append("carta %s: no existe" % c); continue
        d = json.load(open(ruta, encoding="utf-8"))
        dl = d.get("dialogo")
        if not dl or not os.path.exists(os.path.join(ct.RAIZ, "Assets", "Resources", "Dialogos", dl + ".json")):
            ct.fallos.append("carta %s: su diálogo «%s» no existe" % (c, dl))
        if "bandera:dlg_" + str(dl) not in (d.get("condiciones") or []):
            ct.fallos.append("carta %s: debe llevar la condición bandera:dlg_%s (solo sale si el diálogo existe)" % (c, dl))
        if not d.get("opciones") or (d["opciones"][0].get("efectos") or []):
            ct.fallos.append("carta %s: su opción 0 no debe tener efectos (los pone el diálogo)" % c)
        print("  %-22s → %s" % (c, dl))
    for a in sorted(set(ct.avisos)): print("AVISO: " + a)
    for f in ct.fallos: print("FALLO: " + f)
    print("DIÁLOGOS BIEN" if not ct.fallos else "DIÁLOGOS CON FALLOS (%d)" % len(ct.fallos))
    return 1 if ct.fallos else 0


if __name__ == "__main__":
    sys.exit(main())
