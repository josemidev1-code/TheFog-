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

        // Hilo caminos: el libro de memoria en datos (Cartas/_memoria.json): rasgos de semilla, piezas, hechos con
        // testigo y banderas derivadas. Si el archivo falta, queda vacío y el motor funciona como antes.
        public DatosMemoria memoria = new DatosMemoria();

        public void PonerMemoria(DatosMemoria m, string origen)
        {
            if (m == null) { erroresCarga.Add(origen + ": no se pudo leer"); return; }
            memoria = m;
        }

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
                ValidaOpciones(c, c.opciones, c.opcionPorDefecto, p, errores);
                if (Array.IndexOf(TiposDecision, c.tipoDecision) < 0) errores.Add(p + "tipoDecision desconocido «" + c.tipoDecision + "»");
                foreach (var m in Lista.De(c.matices)) ValidaCondiciones(m.condiciones, p + "matiz: ", errores);
                // Hilo caminos: variantes de la carta. Cada una que traiga opciones se valida como una carta entera.
                int n = 0;
                foreach (var v in Lista.De(c.variantes))
                {
                    n++;
                    string pv = p + "variante " + n + ": ";
                    if (v == null) { errores.Add(pv + "vacía"); continue; }
                    if (Lista.Vacia(v.condiciones)) errores.Add(pv + "sin condiciones (taparía a las que van detrás y a la carta base)");
                    ValidaCondiciones(v.condiciones, pv, errores);
                    if (Texto.Vacio(v.texto) && Texto.Vacio(v.titulo) && Lista.Vacia(v.opciones)) errores.Add(pv + "no cambia nada (ni título, ni texto, ni opciones)");
                    if (!Lista.Vacia(v.opciones)) ValidaOpciones(c, v.opciones, v.opcionPorDefecto, pv, errores);
                    foreach (var m in Lista.De(v.matices)) ValidaCondiciones(m.condiciones, pv + "matiz: ", errores);
                    if (Texto.Vacio(v.texto) && !Lista.Vacia(v.matices)) errores.Add(pv + "trae matices pero no texto (no se usarían)");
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
            ValidaMemoria(errores);   // Hilo caminos
            return errores;
        }

        // Hilo caminos: las opciones de una carta (o de una de sus variantes): textos, condiciones, visibleSi, variantes,
        // la carta que abren, que quede siempre una salida y que la opción por defecto se pueda elegir.
        void ValidaOpciones(CartaDatos c, List<OpcionCarta> opciones, int porDefecto, string p, List<string> errores)
        {
            if (Lista.Vacia(opciones)) { errores.Add(p + "sin opciones"); return; }
            bool libre = false;
            foreach (var o in opciones)
            {
                if (o == null) { errores.Add(p + "opción vacía"); continue; }
                if (Texto.Vacio(o.texto)) errores.Add(p + "opción sin texto");
                if (Lista.Vacia(o.condiciones) && Lista.Vacia(o.visibleSi)) libre = true;
                ValidaCondiciones(o.condiciones, p + "opción: ", errores);
                ValidaCondiciones(o.visibleSi, p + "opción (visibleSi): ", errores);
                ValidaEfectos(o.efectos, p + "opción: ", errores);
                if (!Texto.Vacio(o.abre) && Carta(o.abre) == null) errores.Add(p + "abre una carta que no existe: " + o.abre);
                foreach (var v in Lista.De(o.variantes))
                {
                    if (v == null) { errores.Add(p + "opción: variante vacía"); continue; }
                    if (Lista.Vacia(v.condiciones)) errores.Add(p + "opción «" + o.texto + "»: variante sin condiciones (sustituiría siempre a la opción)");
                    ValidaCondiciones(v.condiciones, p + "opción (variante): ", errores);
                    ValidaEfectos(v.efectos, p + "opción (variante): ", errores);
                    if (!Texto.Vacio(v.abre) && Carta(v.abre) == null) errores.Add(p + "una variante abre una carta que no existe: " + v.abre);
                }
            }
            if (!libre) errores.Add(p + "ninguna opción sin condiciones ni visibleSi (podría quedarse sin salida)");
            if (c.presionSegundos > 0f)
            {
                if (porDefecto < 0 || porDefecto >= opciones.Count) errores.Add(p + "opcionPorDefecto fuera de rango");
                else if (opciones[porDefecto] != null && (!Lista.Vacia(opciones[porDefecto].condiciones) || !Lista.Vacia(opciones[porDefecto].visibleSi)))
                    errores.Add(p + "la opción por defecto no puede tener condiciones ni visibleSi");
            }
        }

        // Hilo caminos: el libro de memoria (rasgos, piezas, hechos y banderas derivadas).
        void ValidaMemoria(List<string> errores)
        {
            var vistos = new HashSet<string>();
            foreach (var r in Lista.De(memoria.rasgos))
            {
                if (r == null || !Gramatica.EsId(r.id)) { errores.Add("memoria: rasgo sin id válido"); continue; }
                string p = "memoria: rasgo " + r.id + ": ";
                if (!vistos.Add(r.id)) errores.Add(p + "repetido");
                if (Lista.Vacia(r.valores)) errores.Add(p + "sin valores");
                bool libre = false;
                var valores = new HashSet<string>();
                foreach (var v in Lista.De(r.valores))
                {
                    if (v == null || !Gramatica.EsId(v.valor)) { errores.Add(p + "valor sin nombre válido"); continue; }
                    if (!valores.Add(v.valor)) errores.Add(p + "valor repetido «" + v.valor + "»");
                    if (v.peso > 0f && Lista.Vacia(v.condiciones)) libre = true;
                    ValidaCondiciones(v.condiciones, p + v.valor + ": ", errores);
                    ValidaEfectos(v.efectos, p + v.valor + ": ", errores);
                }
                if (!libre && !Lista.Vacia(r.valores)) errores.Add(p + "ningún valor con peso y sin condiciones (podría quedarse sin valor)");
            }
            foreach (var x in Lista.De(memoria.piezas)) if (x == null || !Gramatica.EsId(x.id)) errores.Add("memoria: pieza sin id válido");
            foreach (var x in Lista.De(memoria.hechos)) if (x == null || !Gramatica.EsId(x.id)) errores.Add("memoria: hecho sin id válido");
            foreach (var d in Lista.De(memoria.derivadas))
            {
                if (d == null || !Gramatica.EsId(d.bandera)) { errores.Add("memoria: bandera derivada sin nombre válido"); continue; }
                if (Lista.Vacia(d.condiciones)) errores.Add("memoria: bandera derivada " + d.bandera + ": sin condiciones");
                ValidaCondiciones(d.condiciones, "memoria: bandera derivada " + d.bandera + ": ", errores);
            }
        }

        // Hilo caminos: además de la gramática, se comprueba lo que se puede saber con los datos: que el vecino exista,
        // que la pieza y el hecho estén en el libro de memoria y que el rasgo y su valor estén definidos.
        void ValidaCondiciones(List<string> l, string p, List<string> errores)
        {
            foreach (string s in Lista.De(l)) ValidaCondicion(s, p, errores);
        }

        void ValidaCondicion(string s, string p, List<string> errores)
        {
            List<Gramatica.Condicion[]> alternativas; string error;
            if (!Gramatica.LeerExpresion(s, out alternativas, out error)) { errores.Add(p + error); return; }
            foreach (var juntas in alternativas)
                foreach (var c in juntas)
                    switch (c.tipo)
                    {
                        case Gramatica.TipoCondicion.VecinoEstado:
                        case Gramatica.TipoCondicion.VecinoDentro:
                        case Gramatica.TipoCondicion.VecinoIdo:
                        case Gramatica.TipoCondicion.VecinoEtapa:
                        case Gramatica.TipoCondicion.VecinoTorre:
                            if (vecinos.Count > 0 && Vecino(c.nombre) == null) errores.Add(p + "vecino desconocido en «" + s + "»");
                            break;
                        case Gramatica.TipoCondicion.Carta:
                            if (Carta(c.nombre) == null) errores.Add(p + "carta desconocida en «" + s + "»");
                            break;
                        case Gramatica.TipoCondicion.Pieza:
                            if (!Conocido(memoria.piezas, c.nombre)) errores.Add(p + "pieza que no está en el libro de memoria: «" + s + "»");
                            break;
                        case Gramatica.TipoCondicion.Testigo:
                            if (!Conocido(memoria.hechos, c.nombre)) errores.Add(p + "hecho con testigo que no está en el libro de memoria: «" + s + "»");
                            break;
                        case Gramatica.TipoCondicion.Rasgo:
                        {
                            var r = Lista.De(memoria.rasgos).Find(x => x != null && x.id == c.nombre);
                            if (r == null) errores.Add(p + "rasgo de semilla sin definir: «" + s + "»");
                            else if (!Lista.De(r.valores).Exists(v => v != null && v.valor == c.valor)) errores.Add(p + "el rasgo " + c.nombre + " no tiene el valor «" + c.valor + "»");
                            break;
                        }
                    }
        }

        void ValidaEfectos(List<string> l, string p, List<string> errores)
        {
            foreach (string s in Lista.De(l)) ValidaEfecto(s, p, errores);
        }

        void ValidaEfecto(string s, string p, List<string> errores)
        {
            Gramatica.Efecto e; string error;
            if (!Gramatica.LeerEfecto(s, out e, out error)) { errores.Add(p + error); return; }
            switch (e.tipo)
            {
                case Gramatica.TipoEfecto.Si:
                    ValidaCondicion(e.nombre, p, errores);
                    ValidaEfecto(e.valor, p, errores);
                    break;
                case Gramatica.TipoEfecto.Pieza:
                    if (!Conocido(memoria.piezas, e.nombre)) errores.Add(p + "pieza que no está en el libro de memoria: «" + s + "»");
                    break;
                case Gramatica.TipoEfecto.Testigo:
                    if (!Conocido(memoria.hechos, e.nombre)) errores.Add(p + "hecho con testigo que no está en el libro de memoria: «" + s + "»");
                    break;
                case Gramatica.TipoEfecto.VecinoEstado:
                case Gramatica.TipoEfecto.VecinoEntra:
                case Gramatica.TipoEfecto.VecinoSale:
                case Gramatica.TipoEfecto.VecinoIdo:
                case Gramatica.TipoEfecto.VecinoCura:
                case Gramatica.TipoEfecto.VecinoTorre:
                    if (vecinos.Count > 0 && Vecino(e.nombre) == null) errores.Add(p + "vecino desconocido en «" + s + "»");
                    break;
                case Gramatica.TipoEfecto.Diario:
                    break;
            }
        }

        /// <summary>Lista vacía = vale cualquier id (no se ha escrito el libro de memoria).</summary>
        static bool Conocido(List<IdConNota> lista, string id)
        {
            return Lista.Vacia(lista) || lista.Exists(x => x != null && x.id == id);
        }

        /// <summary>Hilo caminos: valida una condición o un efecto de fuera de las cartas (diálogos, integración…) con las
        /// mismas reglas. Devuelve null si está bien, o el error.</summary>
        public string ErrorDeCondicion(string s)
        {
            var l = new List<string>();
            ValidaCondicion(s, "", l);
            return l.Count > 0 ? l[0] : null;
        }

        public string ErrorDeEfecto(string s)
        {
            var l = new List<string>();
            ValidaEfecto(s, "", l);
            return l.Count > 0 ? l[0] : null;
        }
    }
}
