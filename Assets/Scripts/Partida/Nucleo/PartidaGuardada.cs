using System;
using System.Collections.Generic;

namespace TheFog.Partida
{
    [Serializable]
    public class ParClaveValor
    {
        public string clave;
        public int valor;
    }

    /// <summary>
    /// Lo que se escribe en el archivo de guardado. Sin diccionarios (JsonUtility no los serializa): listas de pares.
    /// Se guarda la foto del INICIO de la fase en curso: al cargar se vuelve a entrar en esa fase y, como se repiten las
    /// tiradas del azar, salen las mismas cartas y los mismos visitantes.
    /// </summary>
    [Serializable]
    public class PartidaGuardada
    {
        /// <summary>Sube cuando cambia el formato. Cargar un archivo de otra versión se rechaza (o se migra aquí).</summary>
        public const int VersionActual = 1;

        public int version = VersionActual;
        public string guardadoEn;
        public int semilla;
        public int tiradas;
        public int dia;
        public string fase;
        public int niebla;
        public List<ParClaveValor> medidas = new List<ParClaveValor>();
        public List<ParClaveValor> recursos = new List<ParClaveValor>();
        public List<string> banderas = new List<string>();
        public List<string> diario = new List<string>();
        public List<string> cartasVistas = new List<string>();
        public List<CartaPendiente> pendientes = new List<CartaPendiente>();
        public List<VecinoEstado> vecinos = new List<VecinoEstado>();
        /// <summary>Acciones hechas desde el inicio de la fase (k continuar, o:N opción, t tiempo agotado, s:N comprobar,
        /// a abrir, m manta, n no abrir). Al cargar se repiten en orden: así se guarda tras cada decisión sin vuelta atrás.</summary>
        public List<string> acciones = new List<string>();
        // Hilo caminos: contadores («cuenta:<id>») y si los rasgos de semilla ya se repartieron. Se añaden sin subir la
        // versión: un guardado anterior carga con los contadores a cero y reparte sus rasgos al cargar (salen de la semilla).
        // Las piezas, los testigos y los rasgos son banderas: ya iban en «banderas».
        public List<ParClaveValor> contadores = new List<ParClaveValor>();
        public bool rasgosRepartidos;

        public PartidaGuardada Copia()
        {
            var g = (PartidaGuardada)MemberwiseClone();
            g.acciones = new List<string>(Lista.De(acciones));
            return g;
        }

        public static PartidaGuardada Desde(EstadoPartida e)
        {
            var g = new PartidaGuardada();
            g.guardadoEn = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            g.semilla = e.Azar.Semilla;
            g.tiradas = e.Azar.Tiradas;
            g.dia = e.dia;
            g.fase = e.fase;
            g.niebla = e.niebla;
            foreach (string m in Gramatica.Medidas) g.medidas.Add(new ParClaveValor { clave = m, valor = e.Medida(m) });
            foreach (string r in Gramatica.Recursos) g.recursos.Add(new ParClaveValor { clave = r, valor = e.Recurso(r) });
            var banderas = new List<string>(e.banderas);
            banderas.Sort(StringComparer.Ordinal);
            g.banderas = banderas;
            g.diario = new List<string>(e.diario);
            g.cartasVistas = new List<string>(e.cartasVistas);
            foreach (var p in e.pendientes) g.pendientes.Add(new CartaPendiente { id = p.id, desdeDia = p.desdeDia });
            foreach (var v in e.vecinos) g.vecinos.Add(Copia(v));
            // Hilo caminos: contadores (ordenados, para que el archivo salga siempre igual) y rasgos.
            var ids = new List<string>(e.contadores.Keys);
            ids.Sort(StringComparer.Ordinal);
            foreach (string id in ids) g.contadores.Add(new ParClaveValor { clave = id, valor = e.contadores[id] });
            g.rasgosRepartidos = e.rasgosRepartidos;
            return g;
        }

        /// <summary>Reconstruye el estado. null si el formato no es compatible (error explica por qué).</summary>
        public EstadoPartida AEstado(ReglasPartida reglas, out string error)
        {
            error = null;
            if (version != VersionActual)
            {
                error = "versión de guardado " + version + " (se esperaba " + VersionActual + ")";
                return null;
            }
            var e = new EstadoPartida(reglas, new AzarPartida(semilla, tiradas));
            e.dia = dia;
            e.fase = Gramatica.Contiene(Gramatica.Fases, fase) ? fase : "manana";
            e.niebla = EstadoPartida.Limita(niebla, 0, EstadoPartida.NieblaMax);
            e.medidas["animo"] = reglas != null ? reglas.animoInicial : 7;   // guardados anteriores al ánimo
            foreach (var p in Lista.De(medidas)) if (Gramatica.Contiene(Gramatica.Medidas, p.clave)) e.medidas[p.clave] = p.valor;
            foreach (var p in Lista.De(recursos)) if (Gramatica.Contiene(Gramatica.Recursos, p.clave)) e.recursos[p.clave] = p.valor;
            foreach (var b in Lista.De(banderas)) e.banderas.Add(b);
            e.diario.AddRange(Lista.De(diario));
            e.cartasVistas.AddRange(Lista.De(cartasVistas));
            foreach (var p in Lista.De(pendientes)) e.pendientes.Add(new CartaPendiente { id = p.id, desdeDia = p.desdeDia });
            foreach (var v in Lista.De(vecinos)) e.vecinos.Add(Copia(v));
            // Hilo caminos: contadores y rasgos.
            foreach (var p in Lista.De(contadores)) if (p != null && !Texto.Vacio(p.clave)) e.contadores[p.clave] = p.valor;
            e.rasgosRepartidos = rasgosRepartidos;
            return e;
        }

        static VecinoEstado Copia(VecinoEstado v)
        {
            return new VecinoEstado
            {
                id = v.id, estado = v.estado, refugio = v.refugio ?? "", ido = v.ido, gravedad = v.gravedad,
                visitas = v.visitas, ultimaVisita = v.ultimaVisita, rechazadoDia = v.rechazadoDia, mantaDia = v.mantaDia
            };
        }
    }

    /// <summary>Quien lee y escribe JSON: JsonUtility en Unity, System.Text.Json en el simulador.</summary>
    public interface ISerializadorJson
    {
        T Leer<T>(string json) where T : class;
        string Escribir(object datos);
    }
}
