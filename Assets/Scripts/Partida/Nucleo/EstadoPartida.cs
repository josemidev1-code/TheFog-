using System;
using System.Collections.Generic;

namespace TheFog.Partida
{
    /// <summary>Estado de un vecino durante la partida.</summary>
    [Serializable]
    public class VecinoEstado
    {
        public string id;
        /// <summary>sano, expuesto o infectado. El jugador nunca lo ve directamente.</summary>
        public string estado = "sano";
        /// <summary>"" (fuera, en su casa), "cuartel" o "torre".</summary>
        public string refugio = "";
        /// <summary>Se fue al monte o desapareció: ya no vuelve a la puerta.</summary>
        public bool ido;
        /// <summary>Solo infectados: avance de la infección (0…). Etapa = gravedad + 1; al llegar al umbral se va al monte.</summary>
        public int gravedad;
        public int visitas;
        /// <summary>Último día en que llamó a la puerta (0 = nunca).</summary>
        public int ultimaVisita;
        /// <summary>Día en que se le dejó fuera / se le dio una manta (para la madrugada de ese día).</summary>
        public int rechazadoDia, mantaDia;

        public bool Dentro { get { return !string.IsNullOrEmpty(refugio); } }
        /// <summary>0 si no está infectado; 1–3 mientras sigue aquí; 4 = se fue al monte.</summary>
        public int Etapa { get { return estado != "infectado" ? 0 : (ido ? 4 : Math.Min(3, gravedad + 1)); } }
    }

    /// <summary>
    /// El estado de la partida y la implementación real de IEstadoPartida (Contrato). Núcleo puro, sin UnityEngine.
    /// Medidas ocultas, recursos, banderas, niebla 0–5, día 1–5, fase, vecinos, cartas ya vistas y cartas pendientes.
    /// Lo que no entiende lo avisa por Aviso (en Unity va a Debug.LogWarning) y no hace nada: nunca lanza excepciones.
    /// </summary>
    public class EstadoPartida : IEstadoPartida
    {
        /// <summary>Avisos de datos mal escritos. ArranquePartida lo conecta con Debug.LogWarning.</summary>
        public static Action<string> Aviso;

        public const int NieblaMax = 5;

        public readonly ReglasPartida reglas;
        public AzarPartida Azar { get; private set; }

        public int dia = 1;
        public string fase = "manana";
        public int niebla;

        public readonly Dictionary<string, int> medidas = new Dictionary<string, int>();
        public readonly Dictionary<string, int> recursos = new Dictionary<string, int>();
        public readonly HashSet<string> banderas = new HashSet<string>();
        /// <summary>Ids de entradas de diario en el orden en que se ganaron.</summary>
        public readonly List<string> diario = new List<string>();
        /// <summary>Cartas que ya salieron (en orden). Repetibles: aparecen una vez por salida.</summary>
        public readonly List<string> cartasVistas = new List<string>();
        public readonly List<CartaPendiente> pendientes = new List<CartaPendiente>();
        public readonly List<VecinoEstado> vecinos = new List<VecinoEstado>();

        /// <summary>Se llama tras aplicar cada efecto (para la depuración y el diario de la partida).</summary>
        public event Action<string> EfectoAplicado;

        public EstadoPartida(ReglasPartida reglas, AzarPartida azar)
        {
            this.reglas = reglas ?? new ReglasPartida();
            Azar = azar;
            foreach (string m in Gramatica.Medidas) medidas[m] = 0;
            foreach (string r in Gramatica.Recursos) recursos[r] = 0;
        }

        /// <summary>Partida nueva: recursos iniciales y reparto de vecinos con la semilla.</summary>
        public static EstadoPartida Nueva(ReglasPartida reglas, IList<VecinoDatos> datosVecinos, int semilla)
        {
            var e = new EstadoPartida(reglas, new AzarPartida(semilla));
            var r = e.reglas;
            e.dia = 1;
            e.fase = "manana";
            e.niebla = Limita(r.nieblaInicial, 0, NieblaMax);
            e.recursos["gasolina"] = r.gasolina;
            e.recursos["pilas"] = r.pilas;
            e.recursos["lena"] = r.lena;
            e.recursos["comida"] = r.comida;
            e.recursos["mantas"] = r.mantas;
            e.recursos["dosis"] = r.dosis;
            e.medidas["animo"] = Limita(r.animoInicial, 0, 10);
            e.RepartirVecinos(datosVecinos);
            return e;
        }

        /// <summary>La semilla decide quién está sano, expuesto o infectado. Fred y Elena (siempreSano) empiezan sanos.</summary>
        void RepartirVecinos(IList<VecinoDatos> datos)
        {
            vecinos.Clear();
            if (datos == null) return;
            var libres = new List<VecinoEstado>();
            foreach (var d in datos)
            {
                var v = new VecinoEstado { id = d.id };
                double t = Azar.Decimal01();   // se tira siempre, aunque sea siempreSano, para que el reparto no dependa del orden de los datos
                if (!d.siempreSano)
                {
                    v.estado = t < reglas.probSano ? "sano" : (t < reglas.probSano + reglas.probExpuesto ? "expuesto" : "infectado");
                    libres.Add(v);
                }
                vecinos.Add(v);
            }
            if (reglas.alMenosUnInfectado && libres.Count > 0 && !libres.Exists(v => v.estado == "infectado"))
                libres[Azar.Entero(0, libres.Count)].estado = "infectado";
        }

        // ------------------------------------------------------------ Consultas

        public int Medida(string n) { int v; return medidas.TryGetValue(n, out v) ? v : 0; }
        public int Recurso(string n) { int v; return recursos.TryGetValue(n, out v) ? v : 0; }
        public bool Bandera(string id) { return banderas.Contains(id); }
        public bool CartaVista(string id) { return cartasVistas.Contains(id); }

        public VecinoEstado Vecino(string id)
        {
            for (int i = 0; i < vecinos.Count; i++) if (vecinos[i].id == id) return vecinos[i];
            return null;
        }

        public int Ocupantes(string refugio = null)
        {
            int n = 0;
            foreach (var v in vecinos)
                if (v.Dentro && (refugio == null || v.refugio == refugio)) n++;
            return n;
        }

        public int PlazasLibres(string refugio = null)
        {
            int cuartel = reglas.capacidadCuartel - Ocupantes("cuartel");
            int torre = reglas.capacidadTorre - Ocupantes("torre");
            if (refugio == "cuartel") return Math.Max(0, cuartel);
            if (refugio == "torre") return Math.Max(0, torre);
            return Math.Max(0, cuartel) + Math.Max(0, torre);
        }

        // ------------------------------------------------------------ IEstadoPartida

        public bool Cumple(string condicion)
        {
            Gramatica.Condicion c;
            string error;
            if (!Gramatica.LeerCondicion(condicion, out c, out error))
            {
                Avisa(error);
                return false;
            }
            return Evalua(c);
        }

        public bool CumpleTodas(List<string> condiciones)
        {
            if (condiciones == null) return true;
            for (int i = 0; i < condiciones.Count; i++) if (!Cumple(condiciones[i])) return false;
            return true;
        }

        bool Evalua(Gramatica.Condicion c)
        {
            bool r;
            switch (c.tipo)
            {
                case Gramatica.TipoCondicion.Siempre: return true;
                case Gramatica.TipoCondicion.Bandera: r = Bandera(c.nombre); break;
                case Gramatica.TipoCondicion.Carta: r = CartaVista(c.nombre); break;
                case Gramatica.TipoCondicion.Fase: r = fase == c.nombre; break;
                case Gramatica.TipoCondicion.Medida: return Gramatica.Compara(Medida(c.nombre), c.op, c.numero);
                case Gramatica.TipoCondicion.Recurso: return Gramatica.Compara(Recurso(c.nombre), c.op, c.numero);
                case Gramatica.TipoCondicion.Dia: return Gramatica.Compara(dia, c.op, c.numero);
                case Gramatica.TipoCondicion.Niebla: return Gramatica.Compara(niebla, c.op, c.numero);
                case Gramatica.TipoCondicion.Ocupantes: return Gramatica.Compara(Ocupantes(), c.op, c.numero);
                case Gramatica.TipoCondicion.Plazas: return Gramatica.Compara(PlazasLibres(), c.op, c.numero);
                case Gramatica.TipoCondicion.VecinoEstado:
                {
                    var v = Vecino(c.nombre);
                    if (v == null) { Avisa("vecino desconocido: " + c.nombre); return false; }
                    return c.op == "==" ? v.estado == c.valor : v.estado != c.valor;
                }
                case Gramatica.TipoCondicion.VecinoDentro:
                {
                    var v = Vecino(c.nombre);
                    if (v == null) { Avisa("vecino desconocido: " + c.nombre); return false; }
                    r = v.Dentro; break;
                }
                case Gramatica.TipoCondicion.VecinoIdo:
                {
                    var v = Vecino(c.nombre);
                    if (v == null) { Avisa("vecino desconocido: " + c.nombre); return false; }
                    r = v.ido; break;
                }
                default: return false;
            }
            return c.negada ? !r : r;
        }

        public void Aplicar(string efecto)
        {
            Gramatica.Efecto e;
            string error;
            if (!Gramatica.LeerEfecto(efecto, out e, out error))
            {
                Avisa(error);
                return;
            }
            switch (e.tipo)
            {
                case Gramatica.TipoEfecto.Medida:
                    medidas[e.nombre] = LimitaMedida(e.nombre, Opera(Medida(e.nombre), e.signo, e.numero));
                    break;
                case Gramatica.TipoEfecto.Recurso:
                {
                    int v = Math.Max(0, Opera(Recurso(e.nombre), e.signo, e.numero));
                    if (e.nombre == "dosis") v = Math.Min(v, reglas.dosisMaximas);
                    recursos[e.nombre] = v;
                    break;
                }
                case Gramatica.TipoEfecto.Niebla:
                    niebla = Limita(Opera(niebla, e.signo, e.numero), 0, NieblaMax);
                    break;
                case Gramatica.TipoEfecto.Bandera:
                    if (e.quitar) banderas.Remove(e.nombre); else banderas.Add(e.nombre);
                    break;
                case Gramatica.TipoEfecto.Diario:
                    if (!diario.Contains(e.nombre)) diario.Add(e.nombre);
                    break;
                case Gramatica.TipoEfecto.VecinoEstado:
                {
                    var v = Vecino(e.nombre);
                    if (v == null) { Avisa("vecino desconocido: " + e.nombre); return; }
                    if (v.estado != "infectado" && e.valor == "infectado") v.gravedad = 0;
                    v.estado = e.valor;
                    break;
                }
                case Gramatica.TipoEfecto.VecinoEntra:
                {
                    var v = Vecino(e.nombre);
                    if (v == null) { Avisa("vecino desconocido: " + e.nombre); return; }
                    if (!v.Dentro && !v.ido) Meter(v);
                    break;
                }
                case Gramatica.TipoEfecto.VecinoSale:
                {
                    var v = Vecino(e.nombre);
                    if (v == null) { Avisa("vecino desconocido: " + e.nombre); return; }
                    v.refugio = "";
                    break;
                }
                case Gramatica.TipoEfecto.VecinoIdo:
                {
                    var v = Vecino(e.nombre);
                    if (v == null) { Avisa("vecino desconocido: " + e.nombre); return; }
                    v.refugio = "";
                    v.ido = true;
                    break;
                }
                case Gramatica.TipoEfecto.VecinoCura:
                {
                    var v = Vecino(e.nombre);
                    if (v == null) { Avisa("vecino desconocido: " + e.nombre); return; }
                    // La dosis del abuelo gana tiempo, no cura (propuesta de la biblia, regla 8).
                    v.gravedad = Math.Max(0, v.gravedad - 2);
                    break;
                }
            }
            if (EfectoAplicado != null) EfectoAplicado(efecto);
        }

        public void AplicarTodos(List<string> efectos)
        {
            if (efectos == null) return;
            for (int i = 0; i < efectos.Count; i++) Aplicar(efectos[i]);
        }

        /// <summary>Mete al vecino en el cuartel o, si está lleno, en la torre. false si no cabe.</summary>
        public bool Meter(VecinoEstado v)
        {
            if (PlazasLibres("cuartel") > 0) v.refugio = "cuartel";
            else if (PlazasLibres("torre") > 0) v.refugio = "torre";
            else return false;
            return true;
        }

        // ------------------------------------------------------------ Utilidades

        static int Opera(int actual, char signo, int n)
        {
            if (signo == '+') return actual + n;
            if (signo == '-') return actual - n;
            return n;
        }

        public static int Limita(int v, int min, int max) { return v < min ? min : (v > max ? max : v); }

        static int LimitaMedida(string nombre, int v)
        {
            switch (nombre)
            {
                case "verdad": return Limita(v, 0, 8);
                case "animo": return Limita(v, 0, 10);
                case "exposicion": return Limita(v, 0, 10);
                case "lealtad_vertice":
                case "lealtad_gobierno":
                case "lealtad_pueblo": return Limita(v, 0, 10);
                default: return Limita(v, -10, 10);   // pueblo, fred, elena: confianza
            }
        }

        public static void Avisa(string texto)
        {
            if (Aviso != null) Aviso("[Partida] " + texto);
        }

        /// <summary>Cambia el azar (al cargar una partida guardada).</summary>
        public void PonerAzar(AzarPartida azar) { Azar = azar; }
    }

    /// <summary>Carta abierta por otra (cadena) que espera su momento.</summary>
    [Serializable]
    public class CartaPendiente
    {
        public string id;
        /// <summary>Primer día en que puede salir.</summary>
        public int desdeDia;
    }
}
