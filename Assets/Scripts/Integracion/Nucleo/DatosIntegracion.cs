using System;
using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Integracion
{
    // Hilo integración: datos de Resources/Integracion/integracion.json. Núcleo puro (sin UnityEngine): lo compilan Unity y
    // la prueba de tools/integracion. Mismas reglas que los JSON del motor: solo campos públicos, un objeto en la raíz,
    // sin diccionarios ni null, sin comentarios dentro del JSON (JsonUtility no los acepta).

    /// <summary>Qué hace en el motor una rama de una conversación, además de los efectos que la conversación ya aplicó.</summary>
    [Serializable]
    public class RamaPuente
    {
        /// <summary>Id del final de la conversación («abrir», «manta»…) o el de ramaSinConversacion.</summary>
        public string rama;
        /// <summary>Opción de la carta equivalente cuya cadena («abre» y «retraso») se respeta. -1 = ninguna.</summary>
        public int opcionCarta = -1;
        /// <summary>Efectos que faltan para dejar el estado como si se hubiera elegido esa opción de la carta.</summary>
        public List<string> efectos = new List<string>();
    }

    /// <summary>
    /// Puente entre una conversación (Resources/Dialogos) y la carta del motor que cuenta lo mismo. La conversación se juega
    /// en la escena; la carta no debe salir después (se marca como vista) y su cadena sigue igual.
    /// </summary>
    [Serializable]
    public class PuenteDialogo
    {
        public string dialogo;
        /// <summary>Id de la carta que la conversación sustituye. Vacío = ninguna.</summary>
        public string carta;
        /// <summary>Rama que se usa si no hubo conversación (Daniel no fue a la puerta) o se cortó sin final.</summary>
        public string ramaSinConversacion;
        public List<RamaPuente> ramas = new List<RamaPuente>();
    }

    /// <summary>Cómo se ve y se oye el bosque en cada fase del día. Los números multiplican el ambiente de la escena.</summary>
    [Serializable]
    public class FaseAmbiente
    {
        public string fase;
        /// <summary>Hora que marca el reloj al empezar la fase («08:10»).</summary>
        public string hora;
        /// <summary>Multiplica la luz ambiente de la escena.</summary>
        public float luz = 1f;
        /// <summary>Multiplica la densidad de la niebla de la escena (y luego la niebla global de la partida la sube).</summary>
        public float niebla = 1f;
        /// <summary>Color de la niebla en hexadecimal («#7E7F6E»). Vacío = el de la escena, oscurecido por «luz».</summary>
        public string colorNiebla;
        /// <summary>Multiplica la luz direccional («Luna»).</summary>
        public float luna = 1f;
        /// <summary>Lecho de sonido: Silencio, Tarde o Madrugada (BosqueSonido.Momento).</summary>
        public string sonido;
        /// <summary>Música: Ninguna, Calma, Tension o Torre (BosqueSonido.Pista).</summary>
        public string musica;
        public float volumenMusica = 0.2f;
        /// <summary>true = la puerta del cuartel queda cerrada por dentro (de noche nadie sale).</summary>
        public bool puertaCerrada;
    }

    /// <summary>Cómo llama cada vecino: grupos de golpes (Fred: dos, una pausa, otros dos).</summary>
    [Serializable]
    public class GolpesVecino
    {
        public string vecino;
        public int veces = 2;
        public float intervalo = 0.45f;
        public int grupos = 1;
        public float pausaGrupos = 0.9f;
        public float volumen = 1f;
    }

    /// <summary>Línea que se añade a la tarjeta del final de la demo si se cumplen sus condiciones (eco de lo decidido).</summary>
    [Serializable]
    public class MatizFin
    {
        public List<string> condiciones = new List<string>();
        public string texto;
    }

    /// <summary>Raíz de Resources/Integracion/integracion.json.</summary>
    [Serializable]
    public class DatosIntegracion
    {
        public int version = 1;
        /// <summary>Último día que se juega (1 = jueves 12 … 5 = lunes 16). La demo acaba tras la madrugada de ese día.</summary>
        public int diaFinDemo = 3;
        public float pausaInicioFase = 2.5f;
        public float pausaEntrePasos = 1.2f;
        /// <summary>Segundos con el mundo a la vista antes de pasar de fase (para que el bosque se vea entre carta y carta).</summary>
        public float respiroFinFase = 4f;
        /// <summary>Minutos de juego por segundo real dentro de una fase (el reloj de arriba).</summary>
        public float minutosPorSegundo = 0.5f;
        /// <summary>Cada cuánto vuelven a llamar si Daniel no va a la puerta, cuántas veces, y cuándo se dan por no atendidos.</summary>
        public float golpesCada = 22f;
        public int golpesRepeticiones = 3;
        public float puertaSinAtender = 95f;
        /// <summary>Con la pantalla de la puerta abierta, cada cuánto vuelven a llamar (la prisa, sin echar a nadie).</summary>
        public float golpesEnPuertaCada = 14f;
        public int maxMatices = 3;
        public List<PuenteDialogo> puentes = new List<PuenteDialogo>();
        public List<FaseAmbiente> fases = new List<FaseAmbiente>();
        public List<GolpesVecino> golpes = new List<GolpesVecino>();
        public List<TextoClave> textos = new List<TextoClave>();
        public List<MatizFin> finMatices = new List<MatizFin>();

        Dictionary<string, string> indice;

        /// <summary>Texto por clave, con {0}… sustituidos. Si falta, la clave entre corchetes (se ve enseguida en pantalla).</summary>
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

        /// <summary>¿Hay texto para esta clave? (para los opcionales, como el origen de cada tipo de carta).</summary>
        public bool TieneTexto(string clave)
        {
            T("");
            return clave != null && indice.ContainsKey(clave);
        }

        public FaseAmbiente Fase(string fase)
        {
            foreach (var f in Lista.De(fases)) if (f != null && f.fase == fase) return f;
            return null;
        }

        public GolpesVecino Golpes(string vecino)
        {
            GolpesVecino porDefecto = null;
            foreach (var g in Lista.De(golpes))
            {
                if (g == null) continue;
                if (g.vecino == vecino) return g;
                if (Texto.Vacio(g.vecino)) porDefecto = g;
            }
            return porDefecto ?? new GolpesVecino();
        }

        public PuenteDialogo Puente(string dialogo)
        {
            foreach (var p in Lista.De(puentes)) if (p != null && p.dialogo == dialogo) return p;
            return null;
        }

        /// <summary>Las líneas del final de la demo que tocan según el estado (en orden, como mucho maxMatices).</summary>
        public List<string> MaticesFin(EstadoPartida e)
        {
            var l = new List<string>();
            if (e == null) return l;
            foreach (var m in Lista.De(finMatices))
            {
                if (l.Count >= Math.Max(0, maxMatices)) break;
                if (m != null && !Texto.Vacio(m.texto) && e.CumpleTodas(m.condiciones)) l.Add(m.texto);
            }
            return l;
        }

        /// <summary>Errores de datos (para la consola y la prueba fuera de Unity).</summary>
        public List<string> Validar(CatalogoPartida cat)
        {
            var err = new List<string>();
            if (diaFinDemo < 1) err.Add("diaFinDemo debe ser 1 o más");
            foreach (string f in Gramatica.Fases) if (Fase(f) == null) err.Add("falta el ambiente de la fase " + f);
            foreach (var p in Lista.De(puentes))
            {
                if (p == null || Texto.Vacio(p.dialogo)) { err.Add("puente sin diálogo"); continue; }
                CartaDatos c = Texto.Vacio(p.carta) ? null : (cat != null ? cat.Carta(p.carta) : null);
                if (!Texto.Vacio(p.carta) && cat != null && c == null) err.Add("puente " + p.dialogo + ": no existe la carta " + p.carta);
                bool haySin = Texto.Vacio(p.ramaSinConversacion);
                foreach (var r in Lista.De(p.ramas))
                {
                    if (r == null || Texto.Vacio(r.rama)) { err.Add("puente " + p.dialogo + ": rama sin id"); continue; }
                    if (r.rama == p.ramaSinConversacion) haySin = true;
                    if (c != null && r.opcionCarta >= Lista.De(c.opciones).Count) err.Add("puente " + p.dialogo + "/" + r.rama + ": la carta no tiene la opción " + r.opcionCarta);
                    foreach (string ef in Lista.De(r.efectos))
                    {
                        Gramatica.Efecto x; string error;
                        if (!Gramatica.LeerEfecto(ef, out x, out error)) err.Add("puente " + p.dialogo + "/" + r.rama + ": " + error);
                    }
                }
                if (!haySin) err.Add("puente " + p.dialogo + ": no hay rama para «" + p.ramaSinConversacion + "»");
            }
            foreach (var m in Lista.De(finMatices))
                foreach (string co in Lista.De(m != null ? m.condiciones : null))
                {
                    Gramatica.Condicion x; string error;
                    if (!Gramatica.LeerCondicion(co, out x, out error)) err.Add("matiz del final: " + error);
                }
            return err;
        }
    }
}
