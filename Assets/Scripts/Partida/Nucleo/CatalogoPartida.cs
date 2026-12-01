using System;
using System.Collections.Generic;

namespace TheFog.Partida
{
    /// <summary>
    /// Todos los datos cargados: cartas, vecinos, reglas, textos del motor y entradas de diario.
    /// Quien carga (Unity o el simulador) lee los JSON y llama a Agregar*; luego Validar() lista los errores de datos.
    /// </summary>
    public class CatalogoPartida
    {
        public static readonly string[] TiposDecision = { "cotidiana", "recursos", "confianza", "silenciosa", "dilema", "identidad" };
        public static readonly string[] TiposCarta = { "puerta", "radio", "camaras", "casa", "exterior", "personaje", "cadena" };

        public readonly List<CartaDatos> cartas = new List<CartaDatos>();
        public readonly List<VecinoDatos> vecinos = new List<VecinoDatos>();
        public DatosMotor motor = new DatosMotor();
        readonly Dictionary<string, CartaDatos> porId = new Dictionary<string, CartaDatos>();
        readonly Dictionary<string, string> textos = new Dictionary<string, string>();
        readonly Dictionary<string, EntradaDiario> diario = new Dictionary<string, EntradaDiario>();
        public readonly List<string> erroresCarga = new List<string>();

        public ReglasPartida Reglas { get { return motor.reglas ?? (motor.reglas = new ReglasPartida()); } }

        public void PonerMotor(DatosMotor m, string origen)
        {
            if (m == null) { erroresCarga.Add(origen + ": no se pudo leer"); return; }
            motor = m;
            textos.Clear();
            diario.Clear();
            foreach (var t in Lista.De(m.textos)) if (t != null && !Texto.Vacio(t.clave)) textos[t.clave] = Texto.De(t.texto);
            foreach (var d in Lista.De(m.diario)) if (d != null && !Texto.Vacio(d.id)) diario[d.id] = d;
        }

        public void AgregarCarta(CartaDatos c, string origen)
        {
            if (c == null || Texto.Vacio(c.id)) { erroresCarga.Add(origen + ": carta sin id o JSON no válido"); return; }
            if (porId.ContainsKey(c.id)) { erroresCarga.Add(origen + ": id repetido " + c.id); return; }
            porId[c.id] = c;
            cartas.Add(c);
        }

        public void AgregarVecino(VecinoDatos v, string origen)
        {
            if (v == null || Texto.Vacio(v.id)) { erroresCarga.Add(origen + ": vecino sin id o JSON no válido"); return; }
            if (vecinos.Exists(x => x.id == v.id)) { erroresCarga.Add(origen + ": vecino repetido " + v.id); return; }
            vecinos.Add(v);
        }

        /// <summary>Ordena cartas y vecinos por id: el orden de carga (Resources, disco) no debe cambiar el azar.</summary>
        public void Ordenar()
        {
            cartas.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            vecinos.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
        }

        public CartaDatos Carta(string id)
        {
            CartaDatos c;
            return id != null && porId.TryGetValue(id, out c) ? c : null;
        }

        public VecinoDatos Vecino(string id)
        {
            return vecinos.Find(v => v.id == id);
        }

        /// <summary>Texto del motor por clave, con {0}, {1}… sustituidos. Si falta, devuelve la clave entre corchetes.</summary>
        public string T(string clave, params object[] args)
        {
            string t;
            if (!textos.TryGetValue(clave, out t)) return "[" + clave + "]";
            if (args == null || args.Length == 0) return t;
            try { return string.Format(t, args); }
            catch (FormatException) { return t; }
        }

        public EntradaDiario Diario(string id)
        {
            EntradaDiario d;
            return id != null && diario.TryGetValue(id, out d) ? d : null;
        }

        /// <summary>Errores de datos: efectos y condiciones mal escritos, cadenas rotas, tipos y fases desconocidos…</summary>
        public List<string> Validar()
        {
            var errores = new List<string>(erroresCarga);
            foreach (var c in cartas)
            {
                string p = "carta " + c.id + ": ";
                if (Array.IndexOf(TiposCarta, c.tipo) < 0) errores.Add(p + "tipo desconocido «" + c.tipo + "»");
                foreach (string f in Lista.De(c.fases)) if (!Gramatica.Contiene(Gramatica.Fases, f)) errores.Add(p + "fase desconocida «" + f + "»");
                foreach (int d in Lista.De(c.dias)) if (d < 1 || d > Reglas.dias) errores.Add(p + "día fuera de rango " + d);
                ValidaCondiciones(c.condiciones, p, errores);
                foreach (var m in Lista.De(c.modificadores)) ValidaCondiciones(m.condiciones, p + "modificador: ", errores);
                if (Texto.Vacio(c.texto)) errores.Add(p + "sin texto");
                if (Lista.Vacia(c.opciones)) errores.Add(p + "sin opciones");
                bool libre = false;
                foreach (var o in Lista.De(c.opciones))
                {
                    if (Texto.Vacio(o.texto)) errores.Add(p + "opción sin texto");
                    if (Lista.Vacia(o.condiciones)) libre = true;
                    ValidaCondiciones(o.condiciones, p + "opción: ", errores);
                    ValidaEfectos(o.efectos, p + "opción: ", errores);
                    if (!Texto.Vacio(o.abre) && Carta(o.abre) == null) errores.Add(p + "abre una carta que no existe: " + o.abre);
                }
                if (!libre) errores.Add(p + "ninguna opción sin condiciones (podría quedarse sin salida)");
                if (Array.IndexOf(TiposDecision, c.tipoDecision) < 0) errores.Add(p + "tipoDecision desconocido «" + c.tipoDecision + "»");
                foreach (var m in Lista.De(c.matices)) ValidaCondiciones(m.condiciones, p + "matiz: ", errores);
                if (c.presionSegundos > 0f)
                {
                    int d = c.opcionPorDefecto;
                    if (d < 0 || d >= Lista.De(c.opciones).Count) errores.Add(p + "opcionPorDefecto fuera de rango");
                    else if (!Lista.Vacia(c.opciones[d].condiciones)) errores.Add(p + "la opción por defecto no puede tener condiciones");
                }
            }
            foreach (var v in vecinos)
            {
                string p = "vecino " + v.id + ": ";
                if (Lista.Vacia(v.senales)) errores.Add(p + "sin señales");
                foreach (var s in Lista.De(v.senales))
                {
                    foreach (string e in Lista.De(s.mostrarSi)) if (!Gramatica.Contiene(Gramatica.EstadosVecino, e)) errores.Add(p + "estado desconocido «" + e + "»");
                    if (s.comprobar == null) { errores.Add(p + "señal sin comprobación: " + s.senal); continue; }
                    ValidaCondiciones(s.comprobar.condiciones, p + s.senal + ": ", errores);
                    ValidaEfectos(s.comprobar.coste, p + s.senal + ": ", errores);
                    if (Texto.Vacio(s.comprobar.resultadoSano) || Texto.Vacio(s.comprobar.resultadoExpuesto) || Texto.Vacio(s.comprobar.resultadoInfectado))
                        errores.Add(p + s.senal + ": faltan resultados de la comprobación");
                }
                ValidaEfectos(v.efectosAbrir, p, errores);
                ValidaEfectos(v.efectosManta, p, errores);
                ValidaEfectos(v.efectosNoAbrir, p, errores);
            }
            return errores;
        }

        static void ValidaCondiciones(List<string> l, string p, List<string> errores)
        {
            foreach (string s in Lista.De(l))
            {
                Gramatica.Condicion c; string error;
                if (!Gramatica.LeerCondicion(s, out c, out error)) errores.Add(p + error);
            }
        }

        static void ValidaEfectos(List<string> l, string p, List<string> errores)
        {
            foreach (string s in Lista.De(l))
            {
                Gramatica.Efecto e; string error;
                if (!Gramatica.LeerEfecto(s, out e, out error)) errores.Add(p + error);
            }
        }
    }
}
