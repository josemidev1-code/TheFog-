#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Hilo degradación: comprueba los diálogos y las cartas de este hilo sin Unity.

Diálogos (Assets/Resources/Dialogos): que el JSON se lee, que el grafo no tiene cabos sueltos (como DialogoDatos.Validar),
que a todos los nodos se llega, que las opciones no pasan de ocho palabras, que ningún turno pasa de tres frases, que los
efectos y las condiciones están bien escritos (gramática del contrato, extensiones del motor y la gramática nueva del
guion: pieza:, cuenta:, si(...):, rasgo:, testigo:), que las imágenes son de docs/coordinacion/guion/IMAGENES.md y que
cada diálogo lee al menos dos recuerdos y escribe al menos uno (regla 2 + 1), y que cobra su parada
(cuenta:paradas_hoy+N) dentro del JSON, con el enganche de degradacion.json a 0 para no cobrarla dos veces.
Cartas (Assets/Resources/Cartas/valdara_*.json): lo mismo que pide CatalogoPartida.Validar, más las ocho palabras.
Y que todo lo que lanzan los sitios de degradacion.json existe.
Uso: python3 tools/valdara_degrada/comprobar_textos.py [--todo]   (con --todo falla si falta algo por escribir)
"""
import json, os, re, sys

RAIZ = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
DIALOGOS = ["valdara_vecino", "valdara_dispensario", "valdara_expediente", "valdara_acordonada", "valdara_tienda",
            "salcedo_ventanilla", "valdara_escuela", "matias_surtidor", "casa_abuelo"]
CARTAS = ["valdara_bar", "valdara_bar_viernes", "valdara_iglesia", "valdara_iglesia_esquelas", "valdara_bando", "valdara_perro",
          "valdara_cuerpo", "valdara_trajes", "valdara_casa_puesta", "valdara_sobre"]
DE_OTROS_HILOS = {"fred_julian", "fred_valla", "fred_plan"}
MEDIDAS = ["verdad", "exposicion", "pueblo", "fred", "elena", "lealtad_vertice", "lealtad_gobierno", "lealtad_pueblo", "animo"]
RECURSOS = ["gasolina", "pilas", "lena", "comida", "mantas", "dosis"]
FASES = ["manana", "dia", "tarde", "noche", "madrugada"]
ESTADOS = ["sano", "expuesto", "infectado"]
TIPOS_CARTA = ["puerta", "radio", "camaras", "casa", "exterior", "personaje", "cadena"]
TIPOS_DECISION = ["cotidiana", "recursos", "confianza", "silenciosa", "dilema", "identidad"]
# docs/coordinacion/guion/IMAGENES.md (rama claude/guion): ids base y variantes.
IMAGENES = set("""tienda_remedios tienda_remedios_infectada tienda_remedios_cerrada dispensario_biombo dispensario_biombo_cerca
puerta_maruja puerta_maruja_abierta puerta_maruja_precintada puerta_maruja_entornada cordon_j12 cordon_v13 cordon_s14 corrales
expediente expediente_firma ventanilla_salcedo parada_pilar parada_pilar_escuela parada_pilar_infectada cuadernos
surtidor_matias surtidor_matias_infectado casa_abuelo_puerta casa_abuelo_cocina casa_abuelo_sotano casa_abuelo_carta
trajes cuerpo_portal bar_velas bar_sillas esquelas""".split())
ID = r"[a-z0-9_]+"
OP = r"(>=|<=|==|!=|>|<)"
fallos, avisos = [], []


def condicion_ok(c, dialogo):
    s = c.strip()
    # Alternativas del hilo caminos: «a|b» (basta una) y «a&b» (las dos).
    if "|" in s: return all(condicion_ok(x, dialogo) for x in s.split("|"))
    if "&" in s: return all(condicion_ok(x, dialogo) for x in s.split("&"))
    neg = s.startswith("!")
    if neg: s = s[1:]
    if dialogo and s.startswith("contexto:"):
        return len(s) > 9
    if re.fullmatch(r"(bandera|carta|pieza):" + ID, s): return True
    if re.fullmatch(r"fase:(%s)" % "|".join(FASES), s): return True
    if re.fullmatch(r"vecino:%s:(dentro|ido)" % ID, s): return True
    if re.fullmatch(r"testigo:%s:infectado" % ID, s): return True
    if neg: return False
    if re.fullmatch(r"vecino:%s(==|!=)(%s)" % (ID, "|".join(ESTADOS)), s): return True
    if re.fullmatch(r"medida:(%s)%s-?\d+" % ("|".join(MEDIDAS), OP), s): return True
    if re.fullmatch(r"recurso:(%s)%s\d+" % ("|".join(RECURSOS), OP), s): return True
    if re.fullmatch(r"(dia|niebla|ocupantes|plazas)%s\d+" % OP, s): return True
    if re.fullmatch(r"cuenta:%s%s\d+" % (ID, OP), s): return True
    if re.fullmatch(r"rasgo:%s(==|!=)%s" % (ID, ID), s): return True
    return False


def efecto_ok(e):
    s = e.strip()
    m = re.fullmatch(r"si\((.+)\):(.+)", s)
    if m: return condicion_ok(m.group(1), False) and efecto_ok(m.group(2))
    if re.fullmatch(r"bandera:!?" + ID, s): return True
    if re.fullmatch(r"(diario|pieza|testigo):" + ID, s): return True
    if re.fullmatch(r"medida:(%s)[+\-=]\d+" % "|".join(MEDIDAS), s): return True
    if re.fullmatch(r"recurso:(%s)[+\-=]\d+" % "|".join(RECURSOS), s): return True
    if re.fullmatch(r"niebla[+\-=]\d+", s): return True
    if re.fullmatch(r"cuenta:%s[+\-]\d+" % ID, s): return True
    if re.fullmatch(r"vecino:%s:(entra|sale|ido|cura)" % ID, s): return True
    if re.fullmatch(r"vecino:%s=(%s)" % (ID, "|".join(ESTADOS)), s): return True
    return False


def palabras(texto):
    t = re.sub(r"[\[\]«»\"¿?¡!.,:;…()]", " ", texto)
    return len([p for p in t.split() if p])


def frases(texto):
    t = texto.replace("…", ".").replace("\n", " ")
    t = re.sub(r"[«»\"]", "", t)
    partes = [p for p in re.split(r"(?<=[.!?])\s+", t.strip()) if re.search(r"\w", p)]
    return len(partes)


def banderas_de(conds):
    r = set()
    for c in [x for y in (conds or []) for x in re.split(r"[|&]", y)]:
        s = c.strip().lstrip("!")
        if s.startswith("contexto:"): continue
        m = re.match(r"(bandera|pieza|cuenta|carta|medida|recurso|vecino|rasgo|testigo):(%s)" % ID, s)
        if m and m.group(1) in ("bandera", "pieza", "cuenta", "medida", "vecino", "testigo", "rasgo"): r.add(m.group(1) + ":" + m.group(2))
    return r


def comprobar_dialogo(nombre, falta_es_fallo):
    ruta = os.path.join(RAIZ, "Assets", "Resources", "Dialogos", nombre + ".json")
    if not os.path.exists(ruta):
        (fallos if falta_es_fallo else avisos).append("diálogo %s: todavía no está escrito" % nombre)
        return None
    try:
        d = json.load(open(ruta, encoding="utf-8"))
    except Exception as ex:
        fallos.append("diálogo %s: JSON no válido (%s)" % (nombre, ex)); return None
    p = "diálogo %s: " % nombre
    nodos = d.get("nodos") or []
    por_id = {}
    for n in nodos:
        if not n.get("id"): fallos.append(p + "hay un nodo sin id"); continue
        if n["id"] in por_id: fallos.append(p + "id repetido: " + n["id"])
        por_id[n["id"]] = n
    if d.get("id") != nombre: fallos.append(p + "el id no coincide con el nombre del archivo")
    if d.get("inicio") not in por_id: fallos.append(p + "el nodo de inicio no existe")
    if d.get("imagen") and d["imagen"] not in IMAGENES: fallos.append(p + "imagen desconocida «%s»" % d["imagen"])
    if not d.get("imagen"): fallos.append(p + "falta el campo imagen")
    lee, escribe, finales, lineas, opciones = set(), set(), set(), 0, 0
    for n in nodos:
        q = p + n.get("id", "?") + ": "
        sig = n.get("siguiente")
        if sig and sig not in por_id: fallos.append(q + "siguiente «%s» no existe" % sig)
        for dv in n.get("desvios") or []:
            if dv.get("siguiente") not in por_id: fallos.append(q + "desvío a «%s», que no existe" % dv.get("siguiente"))
            for c in dv.get("condiciones") or []:
                if not condicion_ok(c, True): fallos.append(q + "condición mal escrita «%s»" % c)
            lee |= banderas_de(dv.get("condiciones"))
        ops = n.get("opciones") or []
        libres = 0
        for o in ops:
            opciones += 1
            if not o.get("texto"): fallos.append(q + "opción sin texto")
            elif palabras(o["texto"]) > 8: fallos.append(q + "opción de más de ocho palabras: «%s»" % o["texto"])
            if o.get("siguiente") and o["siguiente"] not in por_id: fallos.append(q + "opción a «%s», que no existe" % o["siguiente"])
            if not o.get("siguiente"): fallos.append(q + "opción «%s» sin siguiente" % o.get("texto"))
            if not o.get("condiciones"): libres += 1
            for c in o.get("condiciones") or []:
                if not condicion_ok(c, True): fallos.append(q + "condición mal escrita «%s»" % c)
            for e in o.get("efectos") or []:
                if not efecto_ok(e): fallos.append(q + "efecto mal escrito «%s»" % e)
                escribe.add(e)
            lee |= banderas_de(o.get("condiciones"))
        if ops and libres == 0 and not sig: fallos.append(q + "todas sus opciones tienen condiciones y no hay siguiente: puede quedarse sin salida")
        if n.get("tiempo", 0) > 0:
            pd = n.get("porDefecto")
            if not pd or pd not in [o.get("id") for o in ops]: fallos.append(q + "tiene tiempo y su opción por defecto no está entre sus opciones")
            elif [o for o in ops if o.get("id") == pd][0].get("condiciones"): fallos.append(q + "la opción por defecto no puede tener condiciones")
        if n.get("condiciones") and not sig and not n.get("final"): fallos.append(q + "tiene condiciones pero no siguiente")
        if not n.get("final") and not sig and not ops: fallos.append(q + "no tiene siguiente, opciones ni final")
        for c in n.get("condiciones") or []:
            if not condicion_ok(c, True): fallos.append(q + "condición mal escrita «%s»" % c)
        lee |= banderas_de(n.get("condiciones"))
        for e in n.get("efectos") or []:
            if not efecto_ok(e): fallos.append(q + "efecto mal escrito «%s»" % e)
            escribe.add(e)
        if n.get("imagen") and n["imagen"] not in IMAGENES: fallos.append(q + "imagen desconocida «%s»" % n["imagen"])
        textos = [n.get("texto")] if n.get("texto") else []
        for v in n.get("variantes") or []:
            if not v.get("texto"): fallos.append(q + "variante sin texto")
            else: textos.append(v["texto"])
            for c in v.get("condiciones") or []:
                if not condicion_ok(c, True): fallos.append(q + "condición mal escrita «%s»" % c)
            lee |= banderas_de(v.get("condiciones"))
            if v.get("imagen") and v["imagen"] not in IMAGENES: fallos.append(q + "imagen desconocida «%s»" % v["imagen"])
        for t in textos:
            lineas += 1
            if frases(t) > 3: fallos.append(q + "más de tres frases en un turno: «%s»" % t)
            if len(t) > 230: avisos.append(q + "línea larga (%d caracteres)" % len(t))
        if n.get("texto") and not n.get("pensamiento") and not n.get("hablante"): fallos.append(q + "línea hablada sin hablante")
        if n.get("final"): finales.add(n["final"])
    # A todos los nodos se llega.
    vistos, cola = set(), [d.get("inicio")]
    while cola:
        i = cola.pop()
        if i in vistos or i not in por_id: continue
        vistos.add(i)
        n = por_id[i]
        cola += [n.get("siguiente")] + [dv.get("siguiente") for dv in n.get("desvios") or []] + [o.get("siguiente") for o in n.get("opciones") or []]
    for i in por_id:
        if i not in vistos: fallos.append(p + "al nodo «%s» no se llega nunca" % i)
    marcas = {e for e in escribe if re.match(r"(bandera|pieza|cuenta|testigo):", e) or e.startswith("si(")}
    if len(lee) < 2: fallos.append(p + "lee menos de dos recuerdos (regla 2 + 1)")
    if len(marcas) < 1: fallos.append(p + "no escribe ningún recuerdo (regla 2 + 1)")
    if not finales: fallos.append(p + "no tiene ningún final")
    # Paradas: cada diálogo de este hilo cobra su parada dentro (cuenta:paradas_hoy+N), y nunca más de dos por visita.
    cobros = [e for e in escribe if re.fullmatch(r"(si\(.+\):)?cuenta:paradas_hoy\+\d+", e)]
    if not cobros: fallos.append(p + "no cobra ninguna parada (cuenta:paradas_hoy+1)")
    for e in cobros:
        if int(e.rsplit("+", 1)[1]) > 2: fallos.append(p + "una parada de más de dos: " + e)
    print("  %-22s %3d nodos · %3d líneas · %2d opciones · %2d finales · lee %2d recuerdos · escribe %2d efectos distintos" % (nombre, len(nodos), lineas, opciones, len(finales), len(lee), len(escribe)))
    return d


def comprobar_carta(nombre, falta_es_fallo, todas):
    ruta = os.path.join(RAIZ, "Assets", "Resources", "Cartas", nombre + ".json")
    if not os.path.exists(ruta):
        (fallos if falta_es_fallo else avisos).append("carta %s: todavía no está escrita" % nombre)
        return
    try:
        c = json.load(open(ruta, encoding="utf-8"))
    except Exception as ex:
        fallos.append("carta %s: JSON no válido (%s)" % (nombre, ex)); return
    p = "carta %s: " % nombre
    if c.get("id") != nombre: fallos.append(p + "el id no coincide con el nombre del archivo")
    if c.get("tipo") not in TIPOS_CARTA: fallos.append(p + "tipo desconocido")
    if c.get("tipoDecision") not in TIPOS_DECISION: fallos.append(p + "tipoDecision desconocido")
    for f in c.get("fases") or []:
        if f not in FASES: fallos.append(p + "fase desconocida " + f)
    for d in c.get("dias") or []:
        if d < 1 or d > 5: fallos.append(p + "día fuera de rango")
    if not c.get("soloEncadenada"): fallos.append(p + "debe ser soloEncadenada: la lanza su sitio de Valdara, no el sorteo del motor")
    if not c.get("texto"): fallos.append(p + "sin texto")
    for campo in ("condiciones",):
        for x in c.get(campo) or []:
            if not condicion_ok(x, False): fallos.append(p + "condición mal escrita «%s»" % x)
    for m in (c.get("matices") or []) + (c.get("modificadores") or []):
        for x in m.get("condiciones") or []:
            if not condicion_ok(x, False): fallos.append(p + "condición mal escrita «%s»" % x)
    ops = c.get("opciones") or []
    if not ops: fallos.append(p + "sin opciones")
    if not any(not o.get("condiciones") for o in ops): fallos.append(p + "ninguna opción sin condiciones")
    for o in ops:
        if not o.get("texto"): fallos.append(p + "opción sin texto")
        elif palabras(o["texto"]) > 8: fallos.append(p + "opción de más de ocho palabras: «%s»" % o["texto"])
        if "resultado" not in o: fallos.append(p + "opción sin resultado")
        for x in o.get("condiciones") or []:
            if not condicion_ok(x, False): fallos.append(p + "condición mal escrita «%s»" % x)
        for e in o.get("efectos") or []:
            if not efecto_ok(e): fallos.append(p + "efecto mal escrito «%s»" % e)
        for v in o.get("variantes") or []:
            for x in v.get("condiciones") or []:
                if not condicion_ok(x, False): fallos.append(p + "variante: condición mal escrita «%s»" % x)
            for e in v.get("efectos") or []:
                if not efecto_ok(e): fallos.append(p + "variante: efecto mal escrito «%s»" % e)
            if not v.get("resultado") and not v.get("texto"): fallos.append(p + "variante de opción sin texto ni resultado")
        if o.get("abre") and o["abre"] not in todas: fallos.append(p + "abre una carta que no existe: " + o["abre"])
    if c.get("presionSegundos", 0) > 0:
        i = c.get("opcionPorDefecto", 0)
        if i < 0 or i >= len(ops) or ops[i].get("condiciones"): fallos.append(p + "opción por defecto fuera de rango o con condiciones")
    if c.get("imagen") and c["imagen"] not in IMAGENES: fallos.append(p + "imagen desconocida «%s»" % c["imagen"])
    print("  %-26s %d opciones · %d matices · %s" % (nombre, len(ops), len(c.get("matices") or []), c.get("tipoDecision")))


def main():
    todo = "--todo" in sys.argv
    print("Diálogos:")
    for n in DIALOGOS: comprobar_dialogo(n, todo)
    print("Cartas:")
    dir_cartas = os.path.join(RAIZ, "Assets", "Resources", "Cartas")
    todas = {f[:-5] for f in os.listdir(dir_cartas) if f.endswith(".json")}
    for n in CARTAS: comprobar_carta(n, todo, todas)
    # Lo que lanzan los sitios existe.
    datos = json.load(open(os.path.join(RAIZ, "Assets", "Resources", "Valdara", "degradacion.json"), encoding="utf-8"))
    for s in datos["sitios"]:
        for v in s["versiones"]:
            for g in v["enganches"]:
                carpeta = "Dialogos" if g["tipo"] == "dialogo" else "Cartas"
                if g["id"] in DE_OTROS_HILOS: continue
                if g.get("paradas", 0) != 0: fallos.append("sitio %s: «%s» cobra la parada en su JSON; el enganche debe ir con paradas 0 (si no, se cobra dos veces)" % (s["id"], g["id"]))
                if g["id"] not in DIALOGOS + CARTAS: fallos.append("sitio %s lanza «%s», que no es de la lista de este hilo" % (s["id"], g["id"]))
                elif not os.path.exists(os.path.join(RAIZ, "Assets", "Resources", carpeta, g["id"] + ".json")):
                    (fallos if todo else avisos).append("sitio %s: falta %s/%s.json" % (s["id"], carpeta, g["id"]))
    for a in sorted(set(avisos)): print("AVISO: " + a)
    for f in fallos: print("FALLO: " + f)
    print("TEXTOS BIEN" if not fallos else "TEXTOS CON FALLOS (%d)" % len(fallos))
    return 1 if fallos else 0


if __name__ == "__main__":
    sys.exit(main())
