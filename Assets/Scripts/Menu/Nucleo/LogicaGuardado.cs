using System;
using System.Collections.Generic;
using TheFog.Partida;

namespace TheFog.Menu
{
    public enum EstadoArchivo { NoHay, Valido, Corrupto, OtraVersion }

    /// <summary>Lo que se sabe de la ranura al leerla.</summary>
    public class LecturaGuardado
    {
        public EstadoArchivo estado;
        public ArchivoGuardado archivo;
        public string error = "";
        public GuardadoCompleto Actual { get { return archivo != null ? archivo.actual : null; } }
        public bool HayPartida { get { return estado == EstadoArchivo.Valido && Actual != null; } }
    }

    /// <summary>Dónde se leen y escriben los archivos (en Unity, persistentDataPath; en las pruebas, memoria).</summary>
    public interface IAlmacenGuardado
    {
        bool Existe(string ruta);
        string Leer(string ruta);
        /// <summary>Escritura segura: primero un temporal y luego se sustituye (un corte no deja el archivo a medias).</summary>
        void Escribir(string ruta, string texto);
        void Borrar(string ruta);
        void Mover(string desde, string hasta);
    }

    /// <summary>
    /// Hilo menú: la lógica del guardado completo, sin UnityEngine (la prueban las pruebas de tools/menu con .NET).
    ///   · Interpretar: archivo válido, corrupto o de otra versión (nunca lanza).
    ///   · Registrar: cada guardado nuevo pasa a «actual»; si cambió algo de la partida, el que había pasa a «anterior»
    ///     (la copia de antes de la última decisión). Si solo cambió el sitio de Daniel, «anterior» se queda.
    ///   · AplicarMuerte: decide a qué punto se vuelve tras morir y lo deja como «actual» en el archivo, para que también
    ///     «Continuar» desde el menú (si el jugador cierra el juego en la pantalla de muerte) vuelva ahí.
    ///   · CargarEnMotor: motor.Cargar (foto + acciones) y después la foto completa del momento de guardar.
    /// </summary>
    public static class LogicaGuardado
    {
        /// <summary>Lee el texto de la ranura. Nunca devuelve null ni lanza.</summary>
        public static LecturaGuardado Interpretar(string texto, ISerializadorJson json)
        {
            var r = new LecturaGuardado();
            if (texto == null) { r.estado = EstadoArchivo.NoHay; return r; }
            ArchivoGuardado a = null;
            try { a = string.IsNullOrWhiteSpace(texto) ? null : json.Leer<ArchivoGuardado>(texto); }
            catch (Exception ex) { r.error = ex.Message; }
            if (a == null) { r.estado = EstadoArchivo.Corrupto; if (r.error.Length == 0) r.error = "el archivo no se puede leer"; return r; }
            if (a.juego != GuardadoCompleto.Juego) { r.estado = EstadoArchivo.Corrupto; r.error = "no es una partida de THE FOG"; return r; }
            if (a.version != GuardadoCompleto.VersionActual)
            {
                r.estado = EstadoArchivo.OtraVersion;
                r.error = "partida de otra versión del juego (" + a.version + "; esta lee la " + GuardadoCompleto.VersionActual + ")";
                return r;
            }
            string e;
            if (!Valido(a.actual, out e))
            {
                // Un motor de otra versión dentro de un archivo de esta: también es otra versión.
                r.estado = e.StartsWith("versión", StringComparison.Ordinal) ? EstadoArchivo.OtraVersion : EstadoArchivo.Corrupto;
                r.error = e;
                return r;
            }
            if (a.hayAnterior && !Valido(a.anterior, out e)) a.hayAnterior = false;     // la copia de respaldo no vale: se ignora
            r.archivo = a;
            r.estado = EstadoArchivo.Valido;
            return r;
        }

        /// <summary>¿Se puede cargar este guardado? error dice por qué no.</summary>
        public static bool Valido(GuardadoCompleto g, out string error)
        {
            error = "";
            if (g == null) { error = "guardado vacío"; return false; }
            if (g.version != GuardadoCompleto.VersionActual) { error = "versión de guardado " + g.version; return false; }
            if (g.motor == null || Texto.Vacio(g.motor.fase)) { error = "falta la partida del motor"; return false; }
            if (g.motor.version != PartidaGuardada.VersionActual) { error = "versión del motor " + g.motor.version + " (se esperaba " + PartidaGuardada.VersionActual + ")"; return false; }
            if (!Gramatica.Contiene(Gramatica.Fases, g.motor.fase)) { error = "fase desconocida: " + g.motor.fase; return false; }
            if (g.motor.dia < 1 || g.motor.dia > 9) { error = "día imposible: " + g.motor.dia; return false; }
            if (g.hayAhora && (g.ahora == null || g.ahora.version != PartidaGuardada.VersionActual || !Gramatica.Contiene(Gramatica.Fases, g.ahora.fase)))
            { error = "la foto del estado está dañada"; return false; }
            if (Texto.Vacio(g.escena)) { error = "falta la escena"; return false; }
            return true;
        }

        /// <summary>
        /// Mete un guardado nuevo en el archivo (que puede ser null: no había nada o estaba corrupto). Si la partida cambió
        /// respecto al actual, el actual pasa a ser el anterior. Devuelve el archivo a escribir.
        /// </summary>
        public static ArchivoGuardado Registrar(ArchivoGuardado archivo, GuardadoCompleto nuevo, ISerializadorJson json)
        {
            var a = archivo ?? new ArchivoGuardado();
            string e;
            bool habia = archivo != null && Valido(archivo.actual, out e);
            if (habia && !MismaPartida(archivo.actual, nuevo, json))
            {
                a.anterior = archivo.actual;
                a.hayAnterior = true;
            }
            if (!habia) { a.hayAnterior = false; a.anterior = new GuardadoCompleto(); }
            a.actual = nuevo;
            a.version = GuardadoCompleto.VersionActual;
            a.juego = GuardadoCompleto.Juego;
            a.trasMuerte = false;
            return a;
        }

        /// <summary>Misma partida = mismo estado del motor y misma foto (el sitio de Daniel o la hora no cuentan).</summary>
        public static bool MismaPartida(GuardadoCompleto a, GuardadoCompleto b, ISerializadorJson json)
        {
            if (a == null || b == null) return false;
            return Firma(a.motor, json) == Firma(b.motor, json) && a.hayAhora == b.hayAhora
                   && (!a.hayAhora || Firma(a.ahora, json) == Firma(b.ahora, json))
                   && a.escena == b.escena && a.momentoCabana == b.momentoCabana && a.esperaFurgoneta == b.esperaFurgoneta;
        }

        static string Firma(PartidaGuardada g, ISerializadorJson json)
        {
            if (g == null) return "";
            var c = g.Copia();
            c.guardadoEn = "";               // la hora de escritura no es parte de la partida
            return json.Escribir(c);
        }

        /// <summary>
        /// A qué punto se vuelve tras morir. ultimaTraeLaDecision = el último guardado se escribió con la decisión que mata
        /// (entonces se vuelve al anterior). Si no, al último. null si no hay ninguno válido.
        /// </summary>
        public static GuardadoCompleto PuntoTrasMuerte(ArchivoGuardado a, bool ultimaTraeLaDecision)
        {
            if (a == null) return null;
            string e;
            if (ultimaTraeLaDecision && a.hayAnterior && Valido(a.anterior, out e)) return a.anterior;
            return Valido(a.actual, out e) ? a.actual : null;
        }

        /// <summary>
        /// Deja el archivo listo para volver tras una muerte: «actual» pasa a ser el punto de vuelta. El anterior se
        /// conserva (si se muere otra vez en el mismo sitio, se vuelve al mismo punto). null si no hay a qué volver.
        /// </summary>
        public static ArchivoGuardado AplicarMuerte(ArchivoGuardado a, bool ultimaTraeLaDecision)
        {
            var p = PuntoTrasMuerte(a, ultimaTraeLaDecision);
            if (p == null) return null;
            if (p != a.actual)
            {
                a.actual = p;
                // El anterior era el punto de vuelta: queda como respaldo de sí mismo.
            }
            a.trasMuerte = true;
            return a;
        }

        /// <summary>
        /// Un guardado del motor sin el archivo completo (de antes de este hilo): se continúa en el bosque, al empezar la
        /// fase guardada y con las acciones repetidas, sin posición.
        /// </summary>
        public static GuardadoCompleto DesdeMotor(PartidaGuardada g, string escena)
        {
            var c = new GuardadoCompleto();
            c.motor = g;
            c.escena = escena;
            c.guardadoEn = g != null ? Texto.De(g.guardadoEn) : "";
            c.hayAhora = false;
            return c;
        }

        /// <summary>
        /// Carga el guardado en el motor: foto del inicio de la fase + acciones repetidas (la misma carta o el mismo
        /// visitante quedan esperando) y, encima, la foto completa del momento de guardar. empezar = Empezar() (si no, la
        /// repetición queda pendiente hasta que alguien llame a Empezar y la foto completa no se aplica).
        /// </summary>
        public static bool CargarEnMotor(MotorPartida motor, GuardadoCompleto g, out string error)
        {
            error = "";
            if (motor == null) { error = "no hay motor"; return false; }
            if (!Valido(g, out error)) return false;
            if (!motor.Cargar(g.motor.Copia(), out error, true)) return false;
            if (g.hayAhora && !motor.CorregirEstado(g.ahora, out error)) return false;
            error = "";
            return true;
        }

        /// <summary>Lo que se enseña en el menú bajo «Continuar».</summary>
        public static string Resumen(CatalogoPartida cat, PartidaGuardada g)
        {
            if (g == null) return "";
            if (cat == null) return "Día " + g.dia + " · " + g.fase;
            string dia = cat.T("dia_" + (g.fase == "madrugada" ? g.dia + 1 : g.dia));
            string fase = cat.T("fase_" + g.fase);
            return dia + " · " + fase;
        }
    }

    /// <summary>
    /// Hilo menú: la ranura en disco. Dos archivos: el del motor (thefog_&lt;ranura&gt;.json, lo escribe ArranquePartida) y
    /// el completo (thefog_&lt;ranura&gt;_completa.json, lo escribe esto).
    /// </summary>
    public class RanuraGuardado
    {
        readonly IAlmacenGuardado almacen;
        readonly ISerializadorJson json;
        public readonly string rutaCompleta, rutaMotor;

        public RanuraGuardado(IAlmacenGuardado almacen, ISerializadorJson json, string rutaCompleta, string rutaMotor)
        {
            this.almacen = almacen;
            this.json = json;
            this.rutaCompleta = rutaCompleta;
            this.rutaMotor = rutaMotor;
        }

        /// <summary>Lee el archivo completo; si no lo hay pero sí el del motor (guardado antiguo), lo envuelve.</summary>
        public LecturaGuardado Leer()
        {
            string texto = null;
            try { if (almacen.Existe(rutaCompleta)) texto = almacen.Leer(rutaCompleta); }
            catch (Exception ex) { return new LecturaGuardado { estado = EstadoArchivo.Corrupto, error = ex.Message }; }
            if (texto != null) return LogicaGuardado.Interpretar(texto, json);
            if (rutaMotor == null || !almacen.Existe(rutaMotor)) return new LecturaGuardado { estado = EstadoArchivo.NoHay };
            // Solo el del motor.
            PartidaGuardada g = null;
            string err = "";
            try { g = json.Leer<PartidaGuardada>(almacen.Leer(rutaMotor)); }
            catch (Exception ex) { err = ex.Message; }
            if (g == null) return new LecturaGuardado { estado = EstadoArchivo.Corrupto, error = err.Length > 0 ? err : "el archivo del motor no se puede leer" };
            var c = LogicaGuardado.DesdeMotor(g, "Bosque");
            string e;
            if (!LogicaGuardado.Valido(c, out e))
                return new LecturaGuardado { estado = e.StartsWith("versión", StringComparison.Ordinal) ? EstadoArchivo.OtraVersion : EstadoArchivo.Corrupto, error = e };
            return new LecturaGuardado { estado = EstadoArchivo.Valido, archivo = new ArchivoGuardado { actual = c } };
        }

        /// <summary>Añade un guardado (rotando el anterior). false si no se pudo escribir.</summary>
        public bool Guardar(GuardadoCompleto g, out string error)
        {
            error = "";
            var l = Leer();
            var a = LogicaGuardado.Registrar(l.estado == EstadoArchivo.Valido ? l.archivo : null, g, json);
            return Escribir(a, out error);
        }

        public bool Escribir(ArchivoGuardado a, out string error)
        {
            error = "";
            try { almacen.Escribir(rutaCompleta, json.Escribir(a)); return true; }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        /// <summary>Daniel muere: el archivo queda apuntando al punto de vuelta. Devuelve ese punto (null = no hay).</summary>
        public GuardadoCompleto Muerte(bool ultimaTraeLaDecision)
        {
            var l = Leer();
            if (l.estado != EstadoArchivo.Valido) return null;
            var a = LogicaGuardado.AplicarMuerte(l.archivo, ultimaTraeLaDecision);
            if (a == null) return null;
            string e;
            Escribir(a, out e);
            return a.actual;
        }

        /// <summary>Partida nueva: borra los dos archivos. Uno corrupto o de otra versión se aparta (…​.apartado) por si acaso.</summary>
        public void Borrar(bool apartarSiNoVale)
        {
            try
            {
                if (apartarSiNoVale && almacen.Existe(rutaCompleta) && Leer().estado != EstadoArchivo.Valido)
                {
                    string destino = rutaCompleta + ".apartado";
                    if (almacen.Existe(destino)) almacen.Borrar(destino);
                    almacen.Mover(rutaCompleta, destino);
                }
                if (almacen.Existe(rutaCompleta)) almacen.Borrar(rutaCompleta);
                if (rutaMotor != null && almacen.Existe(rutaMotor)) almacen.Borrar(rutaMotor);
            }
            catch (Exception) { }
        }
    }

    /// <summary>Hilo menú: la semilla de una partida nueva.</summary>
    public static class SemillaPartida
    {
        /// <summary>Semilla nueva a partir de un reloj (ticks). Nunca 0: 0 significa «sin fijar».</summary>
        public static int Nueva(long ticks)
        {
            unchecked
            {
                ulong x = (ulong)ticks;
                x ^= x >> 33; x *= 0xff51afd7ed558ccdUL; x ^= x >> 33; x *= 0xc4ceb9fe1a85ec53UL; x ^= x >> 33;
                int s = (int)(x & 0x7FFFFFFF);
                return s == 0 ? 1 : s;
            }
        }

        /// <summary>Lee una semilla escrita a mano (números; vacío o 0 = sin fijar).</summary>
        public static bool Leer(string texto, out int semilla)
        {
            semilla = 0;
            if (string.IsNullOrWhiteSpace(texto)) return false;
            long n;
            if (!long.TryParse(texto.Trim(), out n) || n <= 0) return false;
            semilla = (int)(n & 0x7FFFFFFF);
            return semilla != 0;
        }
    }
}
