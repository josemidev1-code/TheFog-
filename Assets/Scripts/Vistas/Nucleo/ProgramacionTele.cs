using System;
using System.Collections.Generic;

namespace TheFog.Vistas
{
    // Hilo vistas: la tele del cuartel (VISTAS_E_INTERFAZ.md, apartado 2.3). Televisor de tubo, dos canales (la Primera y la
    // Segunda) y la antena que va mal. La ruleta pasa por la nieve entre uno y otro. Cada canal tiene su programación por
    // hora (las fases del motor) y lo elige este núcleo con Resources/Vistas/tele.json. Núcleo puro, sin UnityEngine.
    //
    // · Programas: lista ordenada; para el canal sintonizado vale el primero que cumpla sus condiciones («canal» = «*» vale
    //   para todos). Así lo excepcional va antes: sin corriente, la tele apagada; con niebla 3 o más, nieve (y en la Segunda,
    //   una vez por partida, la voz del canal 5); el sábado a deshora, la carta de ajuste.
    // · El texto de la noticia (tele_dia) no se pinta en la imagen: va encima como rótulo. Sale de las cartas del motor
    //   (las comillas «…» del matiz que toque hoy), por orden de «rotulos». Nombres de programas inventados; nada real.

    [Serializable]
    public class ProgramaTele
    {
        public string id;
        /// <summary>primera, segunda, entre (la nieve entre dos canales) o * (cualquiera).</summary>
        public string canal = "*";
        /// <summary>Imagen (con «{dia}» si cambia cada día) y la que se usa si esa falta.</summary>
        public string imagen, respaldo;
        public List<string> condiciones = new List<string>();
        /// <summary>Rótulo fijo («Lesson twelve») o, con rotuloDeCartas, la noticia del día.</summary>
        public string rotulo;
        public bool rotuloDeCartas;
        /// <summary>La niebla se come la imagen: una capa de nieve encima, más fuerte con cada punto de niebla.</summary>
        public bool nieveConNiebla;
        public string bucle;
        public float volumen = 0.35f;
        /// <summary>Se aplican al verlo (la voz del canal 5: una vez por partida).</summary>
        public List<string> efectos = new List<string>();
        /// <summary>Lo que piensa Daniel, si dice algo.</summary>
        public string linea;
        /// <summary>true = tele apagada: sin canal en la esquina ni rayas de tubo.</summary>
        public bool apagada;
    }

    [Serializable]
    public class RotuloTele
    {
        public string carta;
        public List<string> condiciones = new List<string>();
        /// <summary>Solo los matices que llevan esta condición (el eco de pilar_salio, no el caso del día).</summary>
        public string conMatiz;
    }

    [Serializable]
    public class DatosTele
    {
        public int version = 1;
        public string nota;
        public string titulo = "LA TELE";
        public string rotulo = "encender la tele";
        public string pie, pieApagada;
        /// <summary>Lo que va pasando al girar la ruleta, en orden (primera, entre, segunda, entre).</summary>
        public List<string> ruleta = new List<string>();
        /// <summary>Lo que se ve en la esquina en cada canal («1», «2»).</summary>
        public List<string> nombres = new List<string>();
        public string nieve = "tele_nieve";
        public float nievePorNiebla = 0.18f;
        public string golpeRuleta;
        public List<ProgramaTele> programas = new List<ProgramaTele>();
        public List<RotuloTele> rotulos = new List<RotuloTele>();
        public List<string> faltan = new List<string>();

        public string Nombre(string canal)
        {
            int i = ListaVista.De(ruleta).IndexOf(canal);
            return i >= 0 && i < ListaVista.De(nombres).Count ? nombres[i] : null;
        }

        public List<string> Validar()
        {
            var e = new List<string>();
            if (ListaVista.De(ruleta).Count < 2) e.Add("tele: la ruleta necesita al menos dos posiciones");
            var canales = new HashSet<string>(ListaVista.De(ruleta)) { "*" };
            foreach (var p in ListaVista.De(programas))
            {
                if (p == null || string.IsNullOrEmpty(p.imagen)) { e.Add("tele: programa sin imagen"); continue; }
                if (!canales.Contains(p.canal)) e.Add("tele: canal desconocido «" + p.canal + "» en " + p.id);
            }
            // Cada posición de la ruleta tiene que tener algo a cualquier hora.
            foreach (string c in canales)
            {
                if (c == "*") continue;
                bool siempre = false;
                foreach (var p in ListaVista.De(programas))
                    if (p != null && (p.canal == c || p.canal == "*") && ListaVista.Vacia(p.condiciones)) siempre = true;
                if (!siempre) e.Add("tele: el canal «" + c + "» no tiene un programa sin condiciones (de respaldo)");
            }
            return e;
        }
    }

    public static class ProgramacionTele
    {
        /// <summary>El programa de ese canal ahora (null si no hay ninguno).</summary>
        public static ProgramaTele Elegir(DatosTele d, string canal, ContextoVista ctx)
        {
            if (d == null || ctx == null) return null;
            foreach (var p in ListaVista.De(d.programas))
            {
                if (p == null || (p.canal != "*" && p.canal != canal)) continue;
                if (ctx.CumpleTodas(p.condiciones)) return p;
            }
            return null;
        }

        /// <summary>Transparencia de la nieve encima de un programa que la niebla se come (0 si no la lleva).</summary>
        public static float Nieve(DatosTele d, ProgramaTele p, ContextoVista ctx)
        {
            if (d == null || p == null || !p.nieveConNiebla) return 0f;
            return Math.Max(0f, Math.Min(0.85f, ctx.niebla * d.nievePorNiebla));
        }

        /// <summary>
        /// La noticia de hoy. matices(carta) = los matices de la carta (condiciones y texto). Se miran los rótulos en orden;
        /// del primer matiz que valga y tenga comillas «…» se saca lo de dentro.
        /// </summary>
        public static string Rotulo(DatosTele d, ContextoVista ctx, Func<string, IList<KeyValuePair<IList<string>, string>>> matices)
        {
            if (d == null || ctx == null || matices == null) return null;
            foreach (var r in ListaVista.De(d.rotulos))
            {
                if (r == null || string.IsNullOrEmpty(r.carta) || !ctx.CumpleTodas(r.condiciones)) continue;
                var lista = matices(r.carta);
                if (lista == null) continue;
                foreach (var m in lista)
                {
                    if (!ctx.CumpleTodas(m.Key)) continue;
                    if (!string.IsNullOrEmpty(r.conMatiz) && (m.Key == null || !m.Key.Contains(r.conMatiz))) continue;
                    string q = Comillas(m.Value);
                    if (!string.IsNullOrEmpty(q)) return q;
                }
            }
            return null;
        }

        /// <summary>Lo que hay entre las primeras comillas «…» (sin ellas), o null.</summary>
        public static string Comillas(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return null;
            int a = texto.IndexOf('«');
            if (a < 0) return null;
            int b = texto.IndexOf('»', a + 1);
            if (b <= a + 1) return null;
            return texto.Substring(a + 1, b - a - 1).Trim();
        }
    }
}
