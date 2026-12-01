using System;
using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Cabana
{
    // Hilo cabaña: datos de Resources/Cabana/cabana.json y Resources/Cabana/viaje.json. Núcleo puro (sin UnityEngine): lo
    // compilan Unity y la prueba de tools/cabana. Mismas reglas que los JSON del motor: solo campos públicos, un objeto en la
    // raíz, sin diccionarios, sin comentarios dentro del JSON. Los campos numéricos que faltan valen 0: por eso «0» significa
    // siempre «el valor por defecto» (se lee con las propiedades, no con el campo).

    /// <summary>Un grupo de condiciones que deben cumplirse todas. Varias listas de estas son un «o».</summary>
    [Serializable]
    public class GrupoCondiciones
    {
        public List<string> condiciones = new List<string>();
    }

    /// <summary>Tras elegir esta opción, el evento no se da por hecho hoy: se puede volver a abrir (el bidón, tras bajar a mirar).</summary>
    [Serializable]
    public class OpcionReabre
    {
        public string carta;
        public int opcion;
    }

    /// <summary>Si sale esta variante, detrás va otro evento (Elena: «Para. Para un momento.» → furgo_bulto).</summary>
    [Serializable]
    public class Encadenado
    {
        public string variante;
        public string familia;
    }

    /// <summary>
    /// Un evento del guion (EVENTOS.md) hecho de una o varias cartas de Resources/Cartas: sus variantes. Dice cuándo y dónde
    /// lo enseña el hilo cabaña y cómo se elige la variante.
    /// </summary>
    [Serializable]
    public class FamiliaCabana
    {
        /// <summary>Id del evento en el guion: manana_puerta, tele_dia, furgo_bulto…</summary>
        public string id;
        /// <summary>Rótulo sobre la hoja («LA TELE», «EL PORCHE»). Vacío = el del tipo de la carta.</summary>
        public string origen;
        /// <summary>Cuándo puede salir: manana, tarde (en la cabaña), ida, vuelta (en el negro de la furgoneta), pueblo (Valdara).</summary>
        public List<string> momentos = new List<string>();
        /// <summary>Objeto de la cabaña que lo abre con E: puerta, tele, generador, estufa. Vacío = no tiene.</summary>
        public string ancla;
        /// <summary>Cuándo sale sin que el jugador toque nada: «inicio» (al empezar el momento), «salida» (al ir a subir a la
        /// furgoneta, si aún no se ha visto), «campana» (a la tercera parada), «tras_campana». Vacío = solo por su ancla.</summary>
        public string auto;
        /// <summary>Ids de carta, por orden: gana la primera cuyas condiciones se cumplen (o, con porSemilla, la que diga la semilla).</summary>
        public List<string> variantes = new List<string>();
        public bool porSemilla;
        /// <summary>Cartas a las que solo se llega desde una opción de una variante («abre», sin retraso) y que se enseñan
        /// acto seguido en la misma pantalla (tele_dia → tele_dia_resto).</summary>
        public List<string> continuaciones = new List<string>();
        /// <summary>Cartas del motor que cuentan lo mismo: si hoy ya ha salido alguna, este evento se da por visto (manana_huellas).</summary>
        public List<string> absorbe = new List<string>();
        /// <summary>Días en que puede salir (1 = jueves 12). Vacío = cualquiera.</summary>
        public List<int> dias = new List<int>();
        /// <summary>Todas deben cumplirse (gramática del motor, con la nueva del guion).</summary>
        public List<string> condiciones = new List<string>();
        /// <summary>Si no está vacía, debe cumplirse entero al menos un grupo.</summary>
        public List<GrupoCondiciones> alguna = new List<GrupoCondiciones>();
        /// <summary>Ninguna de estas puede cumplirse.</summary>
        public List<string> ninguna = new List<string>();
        /// <summary>Probabilidad de que ocurra (semilla, día y evento). 0 = siempre. Se le suma porNiebla por punto de niebla y porDia por día pasado.</summary>
        public float probabilidad, porNiebla, porDia;
        /// <summary>Veces por día y momento. 0 = una.</summary>
        public int vecesPorDia;
        /// <summary>true = si toca, sale aunque el negro del viaje vaya lleno (el control del sábado).</summary>
        public bool siempre;
        /// <summary>true = una sola vez en toda la partida (cualquiera de sus variantes).</summary>
        public bool unaVezPartida;
        /// <summary>true = una vez al día aunque valga para varios momentos (la estufa: por la mañana o por la tarde, no las dos).</summary>
        public bool unaVezDia;
        /// <summary>Variantes que no abren pantalla: salen como pensamiento de Daniel y se resuelven solas con su primera opción.</summary>
        public List<string> pensamiento = new List<string>();
        public List<OpcionReabre> reabre = new List<OpcionReabre>();
        public List<Encadenado> sigue = new List<Encadenado>();
        /// <summary>Clave de texto del rótulo «[E] …» de su ancla mientras está pendiente.</summary>
        public string rotulo;
        /// <summary>Lo que se oye al abrirlo: sintonia, papel, campana, silencio… (lo interpreta quien lo enseña).</summary>
        public string sonido;

        public int Veces { get { return vecesPorDia > 0 ? vecesPorDia : 1; } }
        public bool EnMomento(string m) { return Lista.Vacia(momentos) || momentos.Contains(m); }
        public bool EsPensamiento(string carta) { return pensamiento != null && pensamiento.Contains(carta); }

        public bool Reabre(string carta, int opcion)
        {
            foreach (var r in Lista.De(reabre)) if (r != null && r.carta == carta && r.opcion == opcion) return true;
            return false;
        }

        public string Sigue(string variante)
        {
            foreach (var s in Lista.De(sigue)) if (s != null && s.variante == variante) return s.familia;
            return null;
        }
    }

    /// <summary>
    /// Una frase suelta de Daniel dentro de un evento (PASADO_DANIEL.md, apartado 4): sale una sola vez en la partida, como
    /// pensamiento, al elegir esa opción de esa carta. El juego no explica nada: solo enseña la pieza.
    /// </summary>
    [Serializable]
    public class FraseSuelta
    {
        public string id;
        public string carta;
        /// <summary>Índice de la opción; -1 = cualquiera.</summary>
        public int opcion = -1;
        public string texto;
        public List<string> efectos = new List<string>();
    }

    /// <summary>Valores de un rasgo de semilla mientras el motor no los ponga (rasgo:&lt;id&gt;==&lt;valor&gt;).</summary>
    [Serializable]
    public class RasgoRespaldo
    {
        public string id;
        public List<string> valores = new List<string>();
    }

    /// <summary>Objeto de la escena del bosque que hace de ancla: se busca por nombre y, si no es usable, se le pone un Accionable.</summary>
    [Serializable]
    public class AnclaCabana
    {
        public string clave;
        public List<string> nombres = new List<string>();
    }

    /// <summary>Raíz de Resources/Cabana/cabana.json.</summary>
    [Serializable]
    public class DatosCabana
    {
        public int version = 1;
        public string escenaPueblo = "Valdara";
        public string escenaCabana = "Bosque";
        /// <summary>Paradas que caben con luz (GUION_MAESTRO §1). A esa parada suena la campana; la siguiente es de noche.</summary>
        public int paradasConLuz = 3;
        /// <summary>Lo que tarda en hacerse de noche desde la campana («quedan dos minutos de día»).</summary>
        public float segundosTrasCampana = 120f;
        /// <summary>Cuánta luz de día queda tras cada parada (1 = pleno día). El primer valor es al llegar.</summary>
        public List<float> luzPorParada = new List<float>();
        /// <summary>Segundos para pulsar E otra vez y arrancar (la primera vez solo se sube).</summary>
        public float confirmarSegundos = 6f;
        /// <summary>Eventos que caben, como mucho, en el negro de un viaje.</summary>
        public int maxEventosViaje = 2;
        /// <summary>Puente provisional: las cartas de fase «dia» del motor salen en Valdara, cada una como una parada, hasta
        /// que el hilo valdara-degrada ponga las paradas en sus sitios.</summary>
        public bool cartasDelMotorEnPueblo = true;
        public float primeraCartaPueblo = 40f, entreCartasPueblo = 55f;
        /// <summary>Puente provisional (EstanciaValdara): cada puerta distinta a la que Daniel llama en Valdara cuenta como una
        /// parada. Ponerlo a false cuando los diálogos del pueblo apunten sus paradas (cuenta:paradas_hoy+1).</summary>
        public bool paradaAlLlamar = true;
        /// <summary>Objetos de la escena del bosque que hacen de ancla y no son usables de serie (la estufa).</summary>
        public List<AnclaCabana> anclas = new List<AnclaCabana>();
        public List<FamiliaCabana> familias = new List<FamiliaCabana>();
        public List<FraseSuelta> frases = new List<FraseSuelta>();
        public List<RasgoRespaldo> rasgosRespaldo = new List<RasgoRespaldo>();
        public List<TextoClave> textos = new List<TextoClave>();

        Dictionary<string, string> indice;

        public string T(string clave, params object[] args)
        {
            if (indice == null)
            {
                indice = new Dictionary<string, string>();
                foreach (var t in Lista.De(textos)) if (t != null && !Texto.Vacio(t.clave)) indice[t.clave] = Texto.De(t.texto);
            }
            string s;
            if (clave == null || !indice.TryGetValue(clave, out s)) return "[" + clave + "]";
            if (args == null || args.Length == 0) return s;
            try { return string.Format(s, args); }
            catch (FormatException) { return s; }
        }

        public bool TieneTexto(string clave) { T(""); return clave != null && indice.ContainsKey(clave); }

        public FamiliaCabana Familia(string id)
        {
            foreach (var f in Lista.De(familias)) if (f != null && f.id == id) return f;
            return null;
        }

        /// <summary>La familia a la que pertenece una carta (por sus variantes), o null.</summary>
        public FamiliaCabana FamiliaDe(string carta)
        {
            foreach (var f in Lista.De(familias))
                if (f != null && (Lista.De(f.variantes).Contains(carta) || Lista.De(f.continuaciones).Contains(carta))) return f;
            return null;
        }

        public List<string> ValoresRasgo(string id)
        {
            foreach (var r in Lista.De(rasgosRespaldo)) if (r != null && r.id == id) return Lista.De(r.valores);
            return null;
        }

        public float Luz(int paradas)
        {
            var l = Lista.De(luzPorParada);
            if (l.Count == 0) return 1f;
            return l[Math.Max(0, Math.Min(l.Count - 1, paradas))];
        }

        public static readonly string[] Momentos = { "manana", "tarde", "ida", "vuelta", "pueblo" };

        /// <summary>Errores de datos. Las condiciones y efectos que el motor aún no entiende (gramática nueva del guion) no
        /// cuentan como error si el puente del hilo cabaña sabe leerlas: van aparte, en «pendientes».</summary>
        public List<string> Validar(CatalogoPartida cat, List<string> pendientes = null)
        {
            var err = new List<string>();
            var vistos = new HashSet<string>();
            foreach (var f in Lista.De(familias))
            {
                if (f == null || Texto.Vacio(f.id)) { err.Add("familia sin id"); continue; }
                string p = "familia " + f.id + ": ";
                if (!vistos.Add(f.id)) err.Add(p + "repetida");
                if (Lista.Vacia(f.variantes)) err.Add(p + "sin variantes");
                foreach (string m in Lista.De(f.momentos)) if (Array.IndexOf(Momentos, m) < 0) err.Add(p + "momento desconocido «" + m + "»");
                var todas = new List<string>(Lista.De(f.variantes));
                todas.AddRange(Lista.De(f.continuaciones));
                foreach (string v in todas)
                {
                    var c = cat != null ? cat.Carta(v) : null;
                    if (cat != null && c == null) { err.Add(p + "no existe la carta " + v); continue; }
                    if (c != null && !c.soloEncadenada) err.Add(p + "la carta " + v + " no es soloEncadenada: el motor la repartiría por su cuenta");
                    if (c != null) ValidaCarta(c, p, err, pendientes);
                }
                foreach (string v in Lista.De(f.absorbe)) if (cat != null && cat.Carta(v) == null) err.Add(p + "«absorbe» nombra una carta que no existe: " + v);
                foreach (string v in Lista.De(f.pensamiento)) if (!Lista.De(f.variantes).Contains(v)) err.Add(p + "«pensamiento» nombra una carta que no es variante: " + v);
                foreach (var r in Lista.De(f.reabre)) if (r == null || !Lista.De(f.variantes).Contains(r.carta)) err.Add(p + "«reabre» nombra una carta que no es variante");
                foreach (var s in Lista.De(f.sigue))
                    if (s == null || !Lista.De(f.variantes).Contains(s.variante) || Familia(s.familia) == null) err.Add(p + "«sigue» mal escrito");
                ValidaCondiciones(f.condiciones, p, err, pendientes);
                ValidaCondiciones(f.ninguna, p + "ninguna: ", err, pendientes);
                foreach (var g in Lista.De(f.alguna)) ValidaCondiciones(g != null ? g.condiciones : null, p + "alguna: ", err, pendientes);
                if (!Texto.Vacio(f.rotulo) && !TieneTexto(f.rotulo)) err.Add(p + "falta el texto «" + f.rotulo + "»");
            }
            foreach (var fr in Lista.De(frases))
            {
                if (fr == null || Texto.Vacio(fr.id) || Texto.Vacio(fr.texto)) { err.Add("frase suelta sin id o sin texto"); continue; }
                if (cat != null && cat.Carta(fr.carta) == null) err.Add("frase " + fr.id + ": no existe la carta " + fr.carta);
                foreach (string e in Lista.De(fr.efectos))
                    if (!PuenteGramatica.MotorEntiendeEfecto(e) && !PuenteGramatica.PuenteEntiendeEfecto(e)) err.Add("frase " + fr.id + ": efecto que no entiende nadie: " + e);
            }
            if (paradasConLuz < 1) err.Add("paradasConLuz debe ser 1 o más");
            return err;
        }

        void ValidaCarta(CartaDatos c, string p, List<string> err, List<string> pendientes)
        {
            string q = p + "carta " + c.id + ": ";
            ValidaCondiciones(c.condiciones, q, err, pendientes);
            foreach (var m in Lista.De(c.matices)) ValidaCondiciones(m != null ? m.condiciones : null, q + "matiz: ", err, pendientes);
            foreach (var o in Lista.De(c.opciones))
            {
                if (o == null) continue;
                ValidaCondiciones(o.condiciones, q + "opción: ", err, pendientes);
                foreach (string e in Lista.De(o.efectos))
                {
                    if (PuenteGramatica.MotorEntiendeEfecto(e)) continue;
                    if (PuenteGramatica.PuenteEntiendeEfecto(e)) { if (pendientes != null) pendientes.Add(q + e); }
                    else err.Add(q + "efecto que no entiende nadie: " + e);
                }
            }
        }

        static void ValidaCondiciones(List<string> l, string p, List<string> err, List<string> pendientes)
        {
            foreach (string s in Lista.De(l))
            {
                if (PuenteGramatica.MotorEntiendeCondicion(s)) continue;
                if (PuenteGramatica.PuenteEntiendeCondicion(s)) { if (pendientes != null) pendientes.Add(p + s); }
                else err.Add(p + "condición que no entiende nadie: " + s);
            }
        }
    }
}
