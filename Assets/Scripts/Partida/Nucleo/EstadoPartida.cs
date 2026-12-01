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

        // Hilo caminos: contadores («cuenta:<id>»), el libro de memoria en datos (rasgos y banderas derivadas) y si
        // esta partida ya tiene repartidos sus rasgos de semilla.
        public readonly Dictionary<string, int> contadores = new Dictionary<string, int>();
        public DatosMemoria Memoria { get; private set; }
        public bool rasgosRepartidos;
        public const string ContadorParadas = "paradas_hoy";
        public const string BanderaNocheFuera = "noche_fuera";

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

        // Hilo caminos: valor de un contador (0 si nunca se tocó).
        public int Cuenta(string id) { int v; return contadores.TryGetValue(id, out v) ? v : 0; }

        /// <summary>Hilo caminos: cuántos vecinos hay en ese refugio ("dentro" = cuartel y torre) que sean «quién»
        /// (alguien, sano, expuesto, infectado, etapa2 = infectados de etapa 2 o más, etapa3).</summary>
        public int CuentaDentro(string refugio, string quien)
        {
            int n = 0;
            foreach (var v in vecinos)
            {
                if (!v.Dentro || (refugio != "dentro" && v.refugio != refugio)) continue;
                bool vale;
                switch (quien)
                {
                    case "alguien": vale = true; break;
                    case "etapa2": vale = v.Etapa >= 2; break;
                    case "etapa3": vale = v.Etapa >= 3; break;
                    default: vale = v.estado == quien; break;
                }
                if (vale) n++;
            }
            return n;
        }

        /// <summary>Hilo caminos: valor que tomó un rasgo de semilla en esta partida ("" si no tiene).</summary>
        public string Rasgo(string id)
        {
            string prefijo = "rasgo_" + id + "_";
            foreach (string b in banderas) if (b.StartsWith(prefijo, StringComparison.Ordinal)) return b.Substring(prefijo.Length);
            return "";
        }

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
            // Hilo caminos: "a|b" (basta una) y "a&b" (las dos).
            if (Gramatica.EsCompuesta(condicion))
            {
                List<Gramatica.Condicion[]> alternativas;
                if (!Gramatica.LeerExpresion(condicion, out alternativas, out error))
                {
                    Avisa(error);
                    return false;
                }
                return Evalua(alternativas);
            }
            if (!Gramatica.LeerCondicion(condicion, out c, out error))
            {
                Avisa(error);
                return false;
            }
            return Evalua(c);
        }

        // Hilo caminos: basta con que se cumpla entera una de las alternativas.
        bool Evalua(List<Gramatica.Condicion[]> alternativas)
        {
            for (int a = 0; a < alternativas.Count; a++)
            {
                bool todas = true;
                var juntas = alternativas[a];
                for (int i = 0; i < juntas.Length && todas; i++) todas = Evalua(juntas[i]);
                if (todas) return true;
            }
            return false;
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
                // Hilo caminos: condiciones del guion maestro (apartado 10).
                case Gramatica.TipoCondicion.Pieza: r = Bandera("sabe_" + c.nombre); break;
                case Gramatica.TipoCondicion.Cuenta: return Gramatica.Compara(Cuenta(c.nombre), c.op, c.numero);
                case Gramatica.TipoCondicion.Testigo:
                    r = Bandera("testigo_" + c.nombre + (Texto.Vacio(c.valor) ? "" : "_" + c.valor)); break;
                case Gramatica.TipoCondicion.Rasgo:
                {
                    bool igual = Bandera("rasgo_" + c.nombre + "_" + c.valor);
                    return c.op == "==" ? igual : !igual;
                }
                case Gramatica.TipoCondicion.Refugio: return Gramatica.Compara(CuentaDentro(c.nombre, c.valor), c.op, c.numero);
                case Gramatica.TipoCondicion.VecinoEtapa:
                {
                    var v = Vecino(c.nombre);
                    if (v == null) { Avisa("vecino desconocido: " + c.nombre); return false; }
                    return Gramatica.Compara(v.Etapa, c.op, c.numero);
                }
                case Gramatica.TipoCondicion.VecinoTorre:
                {
                    var v = Vecino(c.nombre);
                    if (v == null) { Avisa("vecino desconocido: " + c.nombre); return false; }
                    r = v.refugio == "torre"; break;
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
                // Hilo caminos: efectos del guion maestro (apartado 10).
                case Gramatica.TipoEfecto.Si:
                    // Efecto condicional: el de dentro se aplica (y se avisa) solo si la condición se cumple ahora.
                    if (Cumple(e.nombre)) Aplicar(e.valor);
                    return;
                case Gramatica.TipoEfecto.Pieza:
                    // Una pieza de la verdad se cobra una sola vez: la segunda vez no suma.
                    if (banderas.Add("sabe_" + e.nombre)) medidas["verdad"] = LimitaMedida("verdad", Medida("verdad") + 1);
                    break;
                case Gramatica.TipoEfecto.Cuenta:
                {
                    int v = Math.Max(0, Opera(Cuenta(e.nombre), e.signo, e.numero));
                    contadores[e.nombre] = v;
                    // Paradas de Valdara: la cuarta ya es de noche (guion maestro, apartado 1).
                    if (e.nombre == ContadorParadas && v > reglas.paradasConLuz) banderas.Add(BanderaNocheFuera);
                    break;
                }
                case Gramatica.TipoEfecto.Testigo:
                    // «Lo que supo Manuel, lo sabe la niebla»: se apunta el hecho y quién había en la cabaña al ocurrir.
                    // Si lo vio un infectado una vez, queda visto aunque el hecho se repita luego a solas.
                    banderas.Add("testigo_" + e.nombre);
                    if (CuentaDentro("cuartel", "alguien") > 0) banderas.Add("testigo_" + e.nombre + "_alguien");
                    if (CuentaDentro("cuartel", "infectado") > 0) banderas.Add("testigo_" + e.nombre + "_infectado");
                    break;
                case Gramatica.TipoEfecto.VecinoTorre:
                {
                    var v = Vecino(e.nombre);
                    if (v == null) { Avisa("vecino desconocido: " + e.nombre); return; }
                    if (!v.ido && v.refugio != "torre" && PlazasLibres("torre") > 0) v.refugio = "torre";
                    break;
                }
            }
            ActualizarDerivadas();   // Hilo caminos
            if (EfectoAplicado != null) EfectoAplicado(efecto);
        }

        // ------------------------------------------------------------ Hilo caminos: memoria (rasgos y banderas derivadas)

        /// <summary>Pone el libro de memoria en datos (Cartas/_memoria.json). Lo hace el motor al recibir el estado.</summary>
        public void PonerMemoria(DatosMemoria m)
        {
            Memoria = m;
            derivadas = null;
            ActualizarDerivadas();
        }

        class Derivada
        {
            public string bandera;
            public bool fija;
            public List<Gramatica.Condicion[]>[] condiciones;   // todas deben cumplirse; cada una, con sus alternativas
        }

        List<Derivada> derivadas;

        void PrepararDerivadas()
        {
            derivadas = new List<Derivada>();
            if (Memoria == null) return;
            foreach (var d in Lista.De(Memoria.derivadas))
            {
                if (d == null || Texto.Vacio(d.bandera)) continue;
                var l = Lista.De(d.condiciones);
                var x = new Derivada { bandera = d.bandera, fija = d.fija, condiciones = new List<Gramatica.Condicion[]>[l.Count] };
                bool bien = true;
                for (int i = 0; i < l.Count && bien; i++)
                {
                    string error;
                    bien = Gramatica.LeerExpresion(l[i], out x.condiciones[i], out error);
                    if (!bien) Avisa("bandera derivada " + d.bandera + ": " + error);
                }
                if (bien) derivadas.Add(x);
            }
        }

        /// <summary>
        /// Pone (y, si no son fijas, quita) las banderas derivadas según el estado de ahora. Se llama tras cada efecto y
        /// cuando el motor cambia a los vecinos por su cuenta (puerta, madrugada). Varias pasadas, por si unas dependen de otras.
        /// </summary>
        public void ActualizarDerivadas()
        {
            if (Memoria == null) return;
            if (derivadas == null) PrepararDerivadas();
            if (derivadas.Count == 0) return;
            for (int pasada = 0; pasada < 4; pasada++)
            {
                bool cambio = false;
                for (int k = 0; k < derivadas.Count; k++)
                {
                    var d = derivadas[k];
                    bool tiene = banderas.Contains(d.bandera);
                    if (tiene && d.fija) continue;
                    bool cumple = true;
                    for (int i = 0; i < d.condiciones.Length && cumple; i++) cumple = Evalua(d.condiciones[i]);
                    if (cumple && !tiene) { banderas.Add(d.bandera); cambio = true; }
                    else if (!cumple && tiene) { banderas.Remove(d.bandera); cambio = true; }
                }
                if (!cambio) break;
            }
        }

        /// <summary>
        /// Rasgos de semilla: un valor por rasgo, sorteado por peso con un azar propio que sale de la semilla (así no se
        /// mueve ni una tirada del azar de la partida). Deja la bandera «rasgo_&lt;id&gt;_&lt;valor&gt;» y aplica los efectos del valor.
        /// Solo una vez por partida (rasgosRepartidos se guarda).
        /// </summary>
        public void RepartirRasgos()
        {
            if (rasgosRepartidos) return;
            rasgosRepartidos = true;
            if (Memoria == null || Azar == null) return;
            var azar = new AzarPartida(unchecked(Azar.Semilla * 486187739 + 1987));
            var pesos = new List<float>();
            var posibles = new List<ValorRasgo>();
            foreach (var r in Lista.De(Memoria.rasgos))
            {
                pesos.Clear();
                posibles.Clear();
                if (r != null && r.activo && !Texto.Vacio(r.id))
                    foreach (var v in Lista.De(r.valores))
                        if (v != null && !Texto.Vacio(v.valor) && v.peso > 0f && CumpleTodas(v.condiciones)) { posibles.Add(v); pesos.Add(v.peso); }
                int i = azar.PorPeso(pesos);   // se tira siempre: que un rasgo esté o no activo no cambia los siguientes
                if (i < 0) continue;
                Aplicar("bandera:rasgo_" + r.id + "_" + posibles[i].valor);
                AplicarTodos(posibles[i].efectos);
            }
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
