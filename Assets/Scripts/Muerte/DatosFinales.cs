using System;
using System.Collections.Generic;

namespace TheFog.Muerte
{
    // Datos de los finales (Resources/Finales/finales.json) y la elección del final. Sin UnityEngine: se compila y se
    // prueba fuera de Unity. La carga está en CargaDatos.cs. Los nombres de los campos son los del JSON (JsonUtility).
    //
    // Condiciones: la gramática de TheFog.Partida.IEstadoPartida, más dos pseudocondiciones que resuelve este archivo
    // (no el motor): "desenlace:<A..E|P>" y "final:<id>" (y sus negaciones con «!» delante).
    // Una lista de condiciones vacía o null se cumple siempre.

    [Serializable] public class Condiciones { public string[] todas; }
    [Serializable] public class Plano { public string ve; public string oye; }
    [Serializable] public class Frase { public string quien; public string texto; public string[] condiciones; }
    /// <summary>Texto que depende del estado (tarjeta de epílogo, causa, quién encuentra a Daniel…). Gana la primera que cumple.</summary>
    [Serializable] public class Variante { public string[] condiciones; public string texto; }

    [Serializable]
    public class Final
    {
        public string id, nombre, variante, logline, sombra, resquicio;
        public string[] condiciones;
        public Plano[] planos;
        public Frase ultimaFrase;
        /// <summary>Opcional: sustituyen a ultimaFrase si cumplen (p. ej. si quien la dice ha muerto).</summary>
        public Frase[] ultimaFraseVariantes;
        public string diarioId, diarioFecha, diario;
        public string[] ecos;
        /// <summary>Texto que cambia según el estado, dentro de la escena (p. ej. quién encuentra a Daniel). Opcional.</summary>
        public Variante[] variantes;
        /// <summary>Notas para el equipo (no se ven en el juego).</summary>
        public string notas;
        /// <summary>Hilo música: pista de este final si no es la de su desenlace (vacío = la del desenlace).</summary>
        public string musica;
    }

    [Serializable]
    public class Desenlace
    {
        public string id, nombre, tema, pregunta, resumen;
        /// <summary>Hilo música: la pista del desenlace (final_bueno o final_malo, en Resources/Audio/Musica/). Vacío = sin música.</summary>
        public string musica;
        /// <summary>Orden de evaluación: menor primero.</summary>
        public int prioridad;
        /// <summary>Basta con que se cumpla una.</summary>
        public Condiciones[] alternativas;
        /// <summary>Por qué ha salido así (lo piensa Daniel en el primer plano). Opcional; gana la primera que cumple.</summary>
        public Variante[] causas;
        public Final[] finales;
    }

    [Serializable] public class Personaje { public string id, nombre; public Variante[] tarjetas; }

    [Serializable]
    public class Cinta
    {
        public string id, titulo;
        public string[] condiciones;
        public string[] lineas;
    }

    /// <summary>Finales de perdición de Daniel: la partida acaba para siempre. No pasan por la pantalla de muerte.</summary>
    [Serializable]
    public class Perdicion
    {
        public string id, nombre, tema, disparo;
        /// <summary>Basta con que se cumpla una. El motor las comprueba cuando ocurre el suceso que describe «disparo».</summary>
        public Condiciones[] alternativas;
        public bool requiereAprobacion;
        public Final escena;
        /// <summary>Ids de otros finales con los que enlaza (no se duplican).</summary>
        public string[] enlaces;
        /// <summary>Id del aviso que se muestra después del final (p. ej. la tarjeta de ayuda), o vacío.</summary>
        public string avisoDespues;
        /// <summary>Si es true, después de este final no suena la cinta del abuelo (P4: no debe sonar como una explicación).</summary>
        public bool sinCinta;
    }

    [Serializable] public class LineaDialogo { public string hablante; public string texto; }

    [Serializable]
    public class Opcion
    {
        public string id, texto;
        public string[] efectos;
        /// <summary>Lo que pasa después: «conversacion», «final:P4», «sigue».</summary>
        public string siguiente;
    }

    [Serializable]
    public class Conversacion
    {
        public string id, quien;
        public string[] condiciones;
        public LineaDialogo[] lineas;
        public string[] efectos;
        public string diarioId, diarioFecha, diario;
    }

    [Serializable] public class Momento { public string id, cuando; public string[] condiciones; }

    /// <summary>
    /// La escena de la decisión del final P4. Solo de noche, a solas, con el ánimo de Daniel muy bajo y en uno de los
    /// momentos concretos. Siempre ofrece hablar por radio primero. Antes del final hay una última llamada entrante.
    /// </summary>
    [Serializable]
    public class EscenaUmbral
    {
        public string id, notas;
        public string[] condicionesComunes;
        public Momento[] momentos;
        public Plano[] planos;
        public string[] pensamientos;
        public Opcion[] opciones;
        /// <summary>Quién contesta si habla: gana la primera que cumple (la última no tiene condiciones).</summary>
        public Conversacion[] conversaciones;
        /// <summary>Si elige el final: la emisora suena una vez más antes de nada. Gana la primera que cumple.</summary>
        public Conversacion[] ultimaLlamada;
        public Opcion[] opcionesUltimaLlamada;
    }

    [Serializable] public class Aviso { public string id, titulo, texto, pie; public float segundosMinimos; }

    [Serializable]
    public class CatalogoFinales
    {
        public string version;
        /// <summary>Nombre del vecino de la puerta si el motor no da otro (sustituye a {vecino}).</summary>
        public string vecinoPorDefecto;
        public Desenlace[] desenlaces;
        public Perdicion[] perdiciones;
        public EscenaUmbral umbral;
        public Personaje[] epilogo;
        public Cinta[] cintas;
        public Aviso[] avisos;

        public Aviso BuscarAviso(string id)
        {
            if (avisos == null) return null;
            foreach (var a in avisos) if (a != null && a.id == id) return a;
            return null;
        }

        /// <summary>
        /// Hilo música: la pista de un final ya elegido (final_bueno o final_malo), para DirectorMusica.PedirFinal. La perdición
        /// no lleva música (null). La del final manda sobre la de su desenlace.
        /// </summary>
        public string MusicaDe(ResultadoFinal r)
        {
            if (r == null || r.desenlace == "P" || desenlaces == null) return null;
            if (r.final != null && !string.IsNullOrEmpty(r.final.musica)) return r.final.musica;
            foreach (var d in desenlaces) if (d != null && d.id == r.desenlace) return string.IsNullOrEmpty(d.musica) ? null : d.musica;
            return null;
        }

        public Perdicion BuscarPerdicion(string id)
        {
            if (perdiciones == null) return null;
            foreach (var p in perdiciones) if (p != null && p.id == id) return p;
            return null;
        }
    }

    /// <summary>Lo que hay que enseñar al acabar la partida.</summary>
    public sealed class ResultadoFinal
    {
        public string desenlace;     // "A".."E", o "P" para la perdición
        public Final final;
        public string causa;         // por qué salió así (solo si el desenlace la tiene)
        public Frase ultimaFrase;
        public string variante;      // texto de la escena que depende del estado (quién encuentra a Daniel…)
        public Cinta cinta;
        public readonly List<KeyValuePair<string, string>> tarjetas = new List<KeyValuePair<string, string>>(); // (personaje, texto)
        public string avisoDespues;
    }

    public static class SelectorFinal
    {
        /// <summary>
        /// Elige el final de la partida. Desenlaces por prioridad (A, E, B, C, D): gana el primero con una alternativa
        /// cumplida; dentro, la primera variante que cumple (la última no tiene condiciones). cumple = ServicioPartida.Cumple.
        /// </summary>
        public static ResultadoFinal Elegir(CatalogoFinales c, Func<string, bool> cumple, string vecino = null)
        {
            if (c == null || c.desenlaces == null || cumple == null) return null;
            var orden = new List<Desenlace>(c.desenlaces);
            orden.RemoveAll(d => d == null);
            orden.Sort((a, b) => a.prioridad.CompareTo(b.prioridad));
            foreach (var d in orden)
            {
                if (!AlgunaAlternativa(d.alternativas, cumple, d.id, null)) continue;
                if (d.finales == null) continue;
                foreach (var f in d.finales)
                {
                    if (f == null || !Todas(f.condiciones, cumple, d.id, f.id)) continue;
                    var r = Componer(c, d.id, f, cumple, vecino);
                    r.causa = Primera(d.causas, cumple, d.id, f.id);
                    return r;
                }
            }
            return null;
        }

        /// <summary>
        /// Final de perdición con ese id, si sus condiciones se cumplen (si no, null: el motor no debe forzarlo).
        /// </summary>
        public static ResultadoFinal Perdicion(CatalogoFinales c, string id, Func<string, bool> cumple, string vecino = null)
        {
            if (c == null || cumple == null) return null;
            var p = c.BuscarPerdicion(id);
            if (p == null || p.escena == null) return null;
            if (!AlgunaAlternativa(p.alternativas, cumple, "P", p.id)) return null;
            var r = Componer(c, "P", p.escena, cumple, vecino);
            r.avisoDespues = p.avisoDespues;
            if (p.sinCinta) r.cinta = null;
            return r;
        }

        /// <summary>Si la escena del umbral (P4) puede aparecer ahora en ese momento. Nunca fuera de los momentos listados.</summary>
        public static bool UmbralDisponible(CatalogoFinales c, string momento, Func<string, bool> cumple)
        {
            if (c == null || c.umbral == null || c.umbral.momentos == null || cumple == null) return false;
            if (!Todas(c.umbral.condicionesComunes, cumple, "P", "P4")) return false;
            foreach (var m in c.umbral.momentos)
                if (m != null && m.id == momento) return Todas(m.condiciones, cumple, "P", "P4");
            return false;
        }

        /// <summary>Quién contesta por la radio en la escena del umbral (la primera conversación que cumple).</summary>
        public static Conversacion Interlocutor(Conversacion[] lista, Func<string, bool> cumple)
        {
            if (lista == null || cumple == null) return null;
            foreach (var cv in lista) if (cv != null && Todas(cv.condiciones, cumple, "P", "P4")) return cv;
            return null;
        }

        static ResultadoFinal Componer(CatalogoFinales c, string desenlace, Final f, Func<string, bool> cumple, string vecino)
        {
            string nombreVecino = string.IsNullOrEmpty(vecino) ? c.vecinoPorDefecto : vecino;
            var r = new ResultadoFinal { desenlace = desenlace, final = f };
            Frase frase = f.ultimaFrase;
            if (f.ultimaFraseVariantes != null)
                foreach (var v in f.ultimaFraseVariantes)
                    if (v != null && Todas(v.condiciones, cumple, desenlace, f.id)) { frase = v; break; }
            if (frase != null)
                r.ultimaFrase = new Frase { quien = Sustituir(frase.quien, nombreVecino), texto = Sustituir(frase.texto, nombreVecino), condiciones = frase.condiciones };
            r.variante = Sustituir(Primera(f.variantes, cumple, desenlace, f.id), nombreVecino);
            if (c.cintas != null)
                foreach (var ci in c.cintas)
                    if (ci != null && Todas(ci.condiciones, cumple, desenlace, f.id)) { r.cinta = ci; break; }
            if (c.epilogo != null)
                foreach (var p in c.epilogo)
                {
                    if (p == null) continue;
                    string t = Primera(p.tarjetas, cumple, desenlace, f.id);
                    if (string.IsNullOrEmpty(t)) continue;
                    r.tarjetas.Add(new KeyValuePair<string, string>(Sustituir(p.nombre, nombreVecino), Sustituir(t, nombreVecino)));
                }
            return r;
        }

        /// <summary>Cambia {vecino} por su nombre y, si el texto empieza por él, pone la primera letra en mayúscula.</summary>
        public static string Sustituir(string texto, string vecino)
        {
            if (string.IsNullOrEmpty(texto) || vecino == null || texto.IndexOf("{vecino}", StringComparison.Ordinal) < 0) return texto;
            string t = texto.Replace("{vecino}", vecino);
            if (t.Length > 0 && char.IsLower(t[0])) t = char.ToUpperInvariant(t[0]) + t.Substring(1);
            return t;
        }

        static string Primera(Variante[] lista, Func<string, bool> cumple, string desenlace, string final)
        {
            if (lista == null) return null;
            foreach (var v in lista) if (v != null && Todas(v.condiciones, cumple, desenlace, final)) return v.texto;
            return null;
        }

        static bool AlgunaAlternativa(Condiciones[] alternativas, Func<string, bool> cumple, string desenlace, string final)
        {
            if (alternativas == null || alternativas.Length == 0) return true;
            foreach (var a in alternativas) if (a != null && Todas(a.todas, cumple, desenlace, final)) return true;
            return false;
        }

        /// <summary>Todas las condiciones de la lista; resuelve aquí "desenlace:" y "final:" y pasa el resto al motor.</summary>
        public static bool Todas(string[] condiciones, Func<string, bool> cumple, string desenlace, string final)
        {
            if (condiciones == null) return true;
            foreach (var raw in condiciones)
            {
                if (string.IsNullOrEmpty(raw)) continue;
                string s = raw.Trim();
                bool no = s.StartsWith("!");
                string cuerpo = no ? s.Substring(1) : s;
                bool ok;
                if (cuerpo.StartsWith("desenlace:")) ok = cuerpo.Substring(10) == desenlace;
                else if (cuerpo.StartsWith("final:")) ok = cuerpo.Substring(6) == final;
                else { if (!cumple(s)) return false; continue; }   // el motor entiende ya el «!» de las banderas
                if (no) ok = !ok;
                if (!ok) return false;
            }
            return true;
        }
    }
}
