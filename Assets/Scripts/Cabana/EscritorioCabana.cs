using System.Collections;
using System.Collections.Generic;
using TheFog.Cabana;
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Hilo cabaña: un punto de la cabaña que se puede mirar (el escritorio de Sofía y las cosas de Daniel). No tiene malla:
    /// es una caja de colisión invisible sobre un mueble que ya existe, hasta que lleguen los modelos pedidos (lista en
    /// docs/hilos/cabana-furgoneta.md). Lo pone EscritorioCabana.
    /// </summary>
    public class CosaCabana : Interactuable
    {
        public string clave;

        public override void Usar(BosqueJuego j) { if (j != null) j.UsarCosaCabana(this); }
    }

    /// <summary>
    /// Hilo cabaña: el escritorio de la cabaña y las cosas de Daniel (rama claude/guion: CARTAS_SOFIA.md y PASADO_DANIEL.md).
    /// Parte de BosqueJuego, como EngancheCabana.cs. Datos en Resources/Cabana/escritorio.json.
    ///
    /// · Cartas de Sofía: la lata (cartas 1, 3 y 4, y la foto de la feria), la libreta (el borrador, carta 2), el sobre
    ///   cerrado sin echar (carta 5: abrirlo, dejarlo o echarlo a la estufa) y la casete (con corriente). Cada carta se lee
    ///   sobre su imagen 2D con la transcripción al lado (HojaCabana); sin imagen, sobre papel. Opciones y efectos, los del
    ///   apartado 4. La posdata (apartado 5) es de los hilos animo y guardado-menu: aquí solo quedan las banderas.
    /// · Pasado de Daniel: diez objetos con su frase y su bandera d_&lt;hecho&gt; (apartado 3), y la hoja «Cosas que no cuento»
    ///   al final del diario, con diez renglones en blanco que se rellenan con una frase cuando se sabe cada hecho.
    ///   El juego nunca explica: enseña la pieza y ya.
    /// Solo durante los días (después del prólogo). Se lee en cualquier mañana o noche.
    /// </summary>
    public partial class BosqueJuego
    {
        public const string RecursoEscritorio = "Cabana/escritorio";

        DatosEscritorio esc;
        HojaCabana hoja;
        readonly List<CosaCabana> cosasCabana = new List<CosaCabana>();
        Coroutine vigiaEscritorio;
        Vector3 posCasete;

        partial void PrepararEscritorio()
        {
            if (esc != null) return;
            var ta = Resources.Load<TextAsset>(RecursoEscritorio);
            if (ta == null) { Debug.LogWarning("[Cabaña] Falta Resources/" + RecursoEscritorio + ".json: sin escritorio ni cosas de Daniel."); return; }
            try { esc = JsonUtility.FromJson<DatosEscritorio>(ta.text); }
            catch (System.Exception ex) { Debug.LogWarning("[Cabaña] escritorio.json no es válido: " + ex.Message); esc = null; }
            if (esc == null) return;
            foreach (string e in esc.Validar(c => PuenteGramatica.MotorEntiendeCondicion(c) || PuenteGramatica.PuenteEntiendeCondicion(c),
                                             e => PuenteGramatica.MotorEntiendeEfecto(e) || PuenteGramatica.PuenteEntiendeEfecto(e)))
                Debug.LogWarning("[Cabaña] Escritorio: " + e);
            hoja = GetComponent<HojaCabana>();
            if (hoja == null) hoja = gameObject.AddComponent<HojaCabana>();
            hoja.enPausa = () => EnPausa;
            if (casa == null) { Debug.LogWarning("[Cabaña] Sin cabaña en la escena: no se ponen las cosas del escritorio."); return; }
            foreach (var cosa in esc.cosas)
                if (cosa != null && !cosa.sinPunto) PonerCosa(cosa);
            if (vigiaEscritorio == null) vigiaEscritorio = StartCoroutine(VigiaEscritorio());
        }

        void PonerCosa(CosaEscritorio cosa)
        {
            if (cosa.local == null || cosa.local.Count != 3 || cosa.caja == null || cosa.caja.Count != 3) return;
            if (!string.IsNullOrEmpty(cosa.requiere) && GameObject.Find(cosa.requiere) == null)
            {
                Debug.LogWarning("[Cabaña] No está «" + cosa.requiere + "» en la escena: «" + cosa.clave + "» no tiene dónde ir.");
                return;
            }
            Vector3 local = new Vector3(cosa.local[0] - (cosa.fondo ? MundoBosque.Fondo : 0f), cosa.local[1], cosa.local[2]);
            Vector3 caja = new Vector3(cosa.caja[0], cosa.caja[1], cosa.caja[2]);
            Vector3 p = casa.TransformPoint(local);
            if (cosa.apoyar)
            {
                // Se deja caer hasta la primera superficie (el tablero, el suelo, la tapa de la mochila).
                RaycastHit hit;
                if (Physics.Raycast(p, Vector3.down, out hit, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    p = hit.point + Vector3.up * (caja.y * 0.5f + 0.005f);
            }
            var go = new GameObject("Cabaña · " + cosa.clave);
            go.transform.SetParent(casa, true);
            go.transform.SetPositionAndRotation(p, casa.rotation);
            var bc = go.AddComponent<BoxCollider>();      // sin malla: el modelo que falta está en la lista del informe
            bc.size = caja;
            var c = go.AddComponent<CosaCabana>();
            c.clave = cosa.clave;
            c.rotulo = esc.T(cosa.rotulo);
            go.SetActive(false);                            // solo durante los días
            cosasCabana.Add(c);
            if (cosa.clave == "casete") posCasete = p;
        }

        bool CumpleEscritorio(string condicion)
        {
            if (string.IsNullOrEmpty(condicion)) return true;
            if (condicion == DatosEscritorio.CondCorriente) return hayCorriente;
            return cabCartas != null && cabCartas.Cumple(condicion);
        }

        bool BanderaEscritorio(string b) { return cabCartas != null && !string.IsNullOrEmpty(b) && cabCartas.Estado.Bandera(b); }

        void AplicarEscritorio(IList<string> efectos)
        {
            if (cabCartas == null || efectos == null) return;
            foreach (string e in efectos) cabCartas.Aplicar(e);
        }

        /// <summary>Qué objeto hay ahora en ese punto (la tapa del despertador, una vez mirado el despertador).</summary>
        CosaEscritorio CosaEnPunto(string clave)
        {
            var cosa = esc != null ? esc.Cosa(clave) : null;
            for (int i = 0; cosa != null && i < 4 && !string.IsNullOrEmpty(cosa.siguiente) && CumpleEscritorio(cosa.siguienteSi); i++)
                cosa = esc.Cosa(cosa.siguiente) ?? cosa;
            return cosa;
        }

        // ------------------------------------------------------------ Lo que se vigila

        IEnumerator VigiaEscritorio()
        {
            var espera = new WaitForSeconds(0.5f);
            while (true)
            {
                yield return espera;
                bool dias = fase == Fase.Dias && CabanaLista();
                foreach (var c in cosasCabana)
                {
                    if (c == null) continue;
                    var cosa = esc.Cosa(c.clave);
                    bool ver = dias && cosa != null && !(string.IsNullOrEmpty(cosa.ocultoSi) ? false : CumpleEscritorio(cosa.ocultoSi));
                    if (c.gameObject.activeSelf != ver) c.gameObject.SetActive(ver);
                    if (ver) { var ahora = CosaEnPunto(c.clave); c.rotulo = esc.T(ahora.rotulo); }
                }
                if (dias) Seguro(HojaDeCosas);
            }
        }

        /// <summary>
        /// La hoja «Cosas que no cuento», siempre la última del diario. Sale con los diez renglones en blanco al empezar los
        /// días; cuando se sabe un hecho, su renglón se rellena y la hoja queda como no leída.
        /// </summary>
        void HojaDeCosas()
        {
            if (esc == null || string.IsNullOrEmpty(esc.cosasTitulo)) return;
            string texto = esc.HojaCosas(BanderaEscritorio);
            int i = diario.FindIndex(d => d.fecha == esc.cosasTitulo);
            if (i < 0)
            {
                diario.Add(new EntradaDiario(esc.cosasTitulo, texto));
                vista.Add(true);
                return;
            }
            bool cambia = diario[i].texto != texto;
            bool vistaAntes = i < vista.Count ? vista[i] : true;
            if (i == diario.Count - 1 && !cambia) return;
            diario.RemoveAt(i);
            if (i < vista.Count) vista.RemoveAt(i);
            diario.Add(new EntradaDiario(esc.cosasTitulo, texto));
            vista.Add(cambia ? false : vistaAntes);
        }

        void LineasDelDiario()
        {
            if (esc == null || cabCartas == null) return;
            foreach (var l in esc.diario)
            {
                if (l == null || BanderaEscritorio(l.bandera) || !cabCartas.CumpleTodas(l.condiciones)) continue;
                cabCartas.Aplicar("bandera:" + l.bandera);
                string fecha = flujo != null ? flujo.TituloDia(flujo.Estado.dia) : "";
                diario.Add(new EntradaDiario(fecha, l.texto));
                vista.Add(false);
                ui.Pista(BosqueGuion.DiarioNueva, 6f);
            }
            HojaDeCosas();
        }

        // ------------------------------------------------------------ Usar

        /// <summary>E sobre una cosa de la cabaña (lo llama CosaCabana).</summary>
        public void UsarCosaCabana(CosaCabana c)
        {
            if (c == null || esc == null || hoja == null || cabOcupada || bloqueado || fase != Fase.Dias || !CabanaLista()) return;
            var cosa = CosaEnPunto(c.clave);
            if (cosa != null) StartCoroutine(UsarCosa(cosa));
        }

        IEnumerator UsarCosa(CosaEscritorio cosa)
        {
            cabOcupada = true;
            bloqueado = true;
            sonido.Sonar(BosqueSonido.Efecto.Papel, 0.4f);
            string pensar = null;
            for (int vueltas = 0; cosa != null && vueltas < 4; vueltas++)
            {
                CosaEscritorio otra = null;
                if (!string.IsNullOrEmpty(cosa.lee) && CumpleEscritorio(cosa.leeSi))
                {
                    yield return LeerCarta(cosa.lee);
                }
                else if (cosa.opciones != null && cosa.opciones.Count > 0)
                {
                    var textos = new List<string>();
                    var libres = new List<bool>();
                    foreach (var o in cosa.opciones)
                    {
                        textos.Add(esc.T(o.texto));
                        bool libre = true;
                        foreach (string cond in o.condiciones) if (!CumpleEscritorio(cond)) { libre = false; break; }
                        libres.Add(libre);
                    }
                    hoja.Mostrar(cosa.imagen, esc.T(cosa.titulo), null, cosa.cuerpo, textos, libres, esc.T("pie_opciones"));
                    int elegido = -1;
                    while (elegido < 0 && hoja.Abierta) { elegido = hoja.TomarEleccion(); if (elegido < 0) yield return null; }
                    hoja.Cerrar();
                    if (elegido >= 0 && elegido < cosa.opciones.Count)
                    {
                        var o = cosa.opciones[elegido];
                        AplicarEscritorio(o.efectos);
                        string a = o.accion ?? "";
                        if (a.StartsWith("leer:")) yield return LeerCarta(a.Substring(5));
                        else if (a.StartsWith("cosa:")) otra = esc.Cosa(a.Substring(5));
                        else if (a == "cinta") yield return PonerCinta();
                    }
                }
                else
                {
                    // Una cosa de Daniel: la hoja, si la hay, y luego lo que dice él.
                    if (!string.IsNullOrEmpty(cosa.hojaTexto))
                    {
                        hoja.Mostrar(cosa.imagen, esc.T(cosa.hojaTitulo), null, cosa.hojaTexto, null, null, esc.T("pie_seguir"));
                        while (hoja.Abierta && !hoja.TomarSeguir()) yield return null;
                        hoja.Cerrar();
                    }
                    AplicarEscritorio(cosa.efectos);
                    pensar = cosa.pensamiento;
                }
                cosa = otra;
            }
            Seguro(LineasDelDiario);
            Seguro(() => arranque.GuardarPartida());
            yield return null;                               // que la E que cierra la hoja no use lo que hay delante
            cabOcupada = false;
            bloqueado = false;
            if (!string.IsNullOrEmpty(pensar)) Decir(pensar, Mathf.Clamp(3f + pensar.Length * 0.05f, 3.5f, 7f));
        }

        IEnumerator LeerCarta(string id)
        {
            var carta = esc.Carta(id);
            if (carta == null) yield break;
            sonido.Sonar(BosqueSonido.Efecto.Papel, 0.5f);
            hoja.Mostrar(carta.imagen, null, carta.fecha, carta.texto, null, null, esc.T("pie_dejar"));
            while (hoja.Abierta && !hoja.TomarSeguir()) yield return null;
            hoja.Cerrar();
            sonido.Sonar(BosqueSonido.Efecto.Papel, 0.3f);
            AplicarEscritorio(carta.efectos);
            yield return null;
        }

        /// <summary>La casete: clic, y la voz de Sofía si existe la grabación; si no, su frase escrita.</summary>
        IEnumerator PonerCinta()
        {
            sonido.SonarEn(BosqueSonido.Efecto.Clic, posCasete, 0.6f, 6f);
            yield return Espera(0.4f);
            AudioClip voz = null;
            try { voz = string.IsNullOrEmpty(esc.cintaClip) ? null : Resources.Load<AudioClip>(esc.cintaClip); }
            catch (System.Exception) { voz = null; }
            if (voz != null) AudioSource.PlayClipAtPoint(voz, posCasete, 0.8f);
            float dura = esc.cintaSegundos > 0f ? esc.cintaSegundos : 6f;
            Decir(esc.cintaTexto, dura);
            yield return Espera(dura);
            sonido.SonarEn(BosqueSonido.Efecto.Clic, posCasete, 0.5f, 6f);
        }
    }
}
