using System;
using System.Collections.Generic;

namespace TheFog.Partida
{
    /// <summary>
    /// Elige cartas de evento por peso, de forma reproducible con el azar de la partida, y aplica la opción elegida.
    /// No dibuja nada: otra capa escucha CartaElegida / OpcionAplicada y la enseña (DepuracionPartida, la interfaz del juego…).
    /// Orden de prioridad al pedir una carta para una fase:
    ///   1. Cartas pendientes de una cadena cuyo día ya ha llegado (en el orden en que se abrieron).
    ///   2. Cartas obligatorias disponibles (por id).
    ///   3. Sorteo por peso entre las disponibles (peso base + modificadores).
    /// </summary>
    public class BarajaEventos
    {
        readonly CatalogoPartida catalogo;
        readonly EstadoPartida estado;
        readonly List<float> pesos = new List<float>();
        readonly List<CartaDatos> candidatas = new List<CartaDatos>();

        public event Action<CartaDatos> CartaElegida;
        /// <summary>Carta, opción y texto de resultado.</summary>
        public event Action<CartaDatos, OpcionCarta, string> OpcionAplicada;

        public BarajaEventos(CatalogoPartida catalogo, EstadoPartida estado)
        {
            this.catalogo = catalogo;
            this.estado = estado;
        }

        // ------------------------------------------------------------ Consultas

        static bool EnFase(CartaDatos c, string fase) { return Lista.Vacia(c.fases) || c.fases.Contains(fase); }
        bool EnDia(CartaDatos c) { return Lista.Vacia(c.dias) || c.dias.Contains(estado.dia); }

        /// <summary>¿Puede salir esta carta ahora (sin contar si es encadenada)?</summary>
        public bool Cumple(CartaDatos c, string fase)
        {
            if (c == null) return false;
            if (c.unaVez && estado.CartaVista(c.id)) return false;
            if (!EnFase(c, fase) || !EnDia(c)) return false;
            return estado.CumpleTodas(c.condiciones);
        }

        /// <summary>Peso actual: base + modificadores cuyas condiciones se cumplen. Nunca negativo.</summary>
        public float Peso(CartaDatos c)
        {
            float p = c.peso;
            foreach (var m in Lista.De(c.modificadores))
            {
                if (!estado.CumpleTodas(m.condiciones)) continue;
                p += m.suma;
                if (m.multiplica > 0f) p *= m.multiplica;
            }
            return p < 0f ? 0f : p;
        }

        public bool OpcionDisponible(OpcionCarta o)
        {
            return o != null && estado.CumpleTodas(o.condiciones);
        }

        /// <summary>Las cartas que podrían salir por sorteo ahora mismo, con su peso (para la depuración).</summary>
        public List<KeyValuePair<CartaDatos, float>> Candidatas(string fase)
        {
            var l = new List<KeyValuePair<CartaDatos, float>>();
            foreach (var c in catalogo.cartas)
                if (!c.soloEncadenada && !c.obligatoria && Cumple(c, fase)) l.Add(new KeyValuePair<CartaDatos, float>(c, Peso(c)));
            return l;
        }

        /// <summary>Texto de la carta con los matices que tocan ahora.</summary>
        public string TextoDe(CartaDatos c)
        {
            if (c == null) return "";
            string t = Texto.De(c.texto);
            foreach (var m in Lista.De(c.matices))
                if (m != null && !Texto.Vacio(m.texto) && estado.CumpleTodas(m.condiciones)) t += "\n\n" + m.texto;
            return t;
        }

        // ------------------------------------------------------------ Hilo caminos: variantes

        /// <summary>
        /// La carta tal como hay que enseñarla AHORA: con la primera variante que cumple (título, texto con sus matices
        /// y, si las trae, opciones), sin las opciones cuyo «visibleSi» no se cumple y con la variante de cada opción ya aplicada.
        /// Si la carta no usa nada de eso, devuelve la misma carta. Si no, una copia: los datos cargados no se tocan.
        /// Los índices de opción que usan la interfaz y el guardado son los de esta carta efectiva.
        /// </summary>
        public CartaDatos Efectiva(CartaDatos c)
        {
            if (c == null) return null;
            VarianteCarta v = null;
            foreach (var x in Lista.De(c.variantes))
                if (x != null && estado.CumpleTodas(x.condiciones)) { v = x; break; }
            bool opcionesDeVariante = v != null && !Lista.Vacia(v.opciones);
            var origen = opcionesDeVariante ? v.opciones : Lista.De(c.opciones);
            bool tocaOpciones = false;
            foreach (var o in origen)
                if (o != null && (!Lista.Vacia(o.visibleSi) || !Lista.Vacia(o.variantes))) { tocaOpciones = true; break; }
            if (v == null && !tocaOpciones) return c;

            var e = c.Copia();
            e.variantes = new List<VarianteCarta>();
            int porDefecto = c.opcionPorDefecto;
            if (v != null)
            {
                if (!Texto.Vacio(v.titulo)) e.titulo = v.titulo;
                if (!Texto.Vacio(v.texto)) { e.texto = v.texto; e.matices = Lista.De(v.matices); }   // otra escena: sus matices
                if (!Texto.Vacio(v.sonido)) e.sonido = v.sonido;
                if (!Texto.Vacio(v.ambiente)) e.ambiente = v.ambiente;
                if (opcionesDeVariante) porDefecto = v.opcionPorDefecto;
            }
            var opciones = new List<OpcionCarta>();
            int nuevoPorDefecto = -1;
            for (int i = 0; i < origen.Count; i++)
            {
                var o = origen[i];
                if (o == null || !estado.CumpleTodas(o.visibleSi)) continue;
                if (i == porDefecto) nuevoPorDefecto = opciones.Count;
                opciones.Add(OpcionEfectiva(o));
            }
            e.opciones = opciones;
            e.opcionPorDefecto = nuevoPorDefecto >= 0 ? nuevoPorDefecto : Math.Max(0, opciones.Count - 1);
            return e;
        }

        /// <summary>La opción con su primera variante que cumple ya aplicada (o la misma opción si no tiene ninguna).</summary>
        OpcionCarta OpcionEfectiva(OpcionCarta o)
        {
            VarianteOpcion v = null;
            foreach (var x in Lista.De(o.variantes))
                if (x != null && estado.CumpleTodas(x.condiciones)) { v = x; break; }
            if (v == null && Lista.Vacia(o.visibleSi) && Lista.Vacia(o.variantes)) return o;
            var r = o.Copia();
            r.visibleSi = new List<string>();
            r.variantes = new List<VarianteOpcion>();
            if (v == null) return r;
            if (!Texto.Vacio(v.texto)) r.texto = v.texto;
            if (!Texto.Vacio(v.resultado)) r.resultado = v.resultado;
            if (v.sustituyeEfectos) r.efectos = new List<string>(Lista.De(v.efectos));
            else if (!Lista.Vacia(v.efectos))
            {
                r.efectos = new List<string>(Lista.De(o.efectos));
                r.efectos.AddRange(v.efectos);
            }
            if (!Texto.Vacio(v.abre)) { r.abre = v.abre; r.retraso = v.retraso; }
            return r;
        }

        // ------------------------------------------------------------ Elegir

        /// <summary>Carta forzada (pendiente de cadena u obligatoria) para esta fase, o null. La marca como vista.</summary>
        public CartaDatos ElegirForzada(string fase)
        {
            LimpiarPendientes();
            for (int i = 0; i < estado.pendientes.Count; i++)
            {
                var p = estado.pendientes[i];
                if (p.desdeDia > estado.dia) continue;
                var c = catalogo.Carta(p.id);
                if (!Cumple(c, fase)) continue;
                estado.pendientes.RemoveAt(i);
                return Marcar(c);
            }
            foreach (var c in catalogo.cartas)
                if (c.obligatoria && !c.soloEncadenada && Cumple(c, fase)) return Marcar(c);
            return null;
        }

        /// <summary>Sorteo por peso entre las cartas disponibles. excluir: ids ya salidos en esta fase. null si no hay ninguna.</summary>
        public CartaDatos ElegirPorPeso(string fase, ICollection<string> excluir = null)
        {
            candidatas.Clear();
            pesos.Clear();
            foreach (var c in catalogo.cartas)
            {
                if (c.soloEncadenada || c.obligatoria) continue;
                if (excluir != null && excluir.Contains(c.id)) continue;
                if (!Cumple(c, fase)) continue;
                float p = Peso(c);
                if (p <= 0f) continue;
                candidatas.Add(c);
                pesos.Add(p);
            }
            if (candidatas.Count == 0) return null;
            int i = estado.Azar.PorPeso(pesos);
            return i < 0 ? null : Marcar(candidatas[i]);
        }

        CartaDatos Marcar(CartaDatos c)
        {
            estado.cartasVistas.Add(c.id);
            if (CartaElegida != null) CartaElegida(c);
            return c;
        }

        /// <summary>Quita las pendientes que ya no pueden salir nunca (su ventana de días pasó o ya salieron).</summary>
        void LimpiarPendientes()
        {
            for (int i = estado.pendientes.Count - 1; i >= 0; i--)
            {
                var c = catalogo.Carta(estado.pendientes[i].id);
                bool muerta = c == null || (c.unaVez && estado.CartaVista(c.id));
                if (!muerta && !Lista.Vacia(c.dias))
                {
                    muerta = true;
                    foreach (int d in c.dias) if (d >= estado.dia) { muerta = false; break; }
                }
                if (muerta) estado.pendientes.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------ Resolver

        /// <summary>
        /// Aplica la opción elegida: efectos, carta que abre (pendiente) y devuelve el texto de resultado.
        /// null si la opción no existe o no está disponible (no se aplica nada).
        /// </summary>
        public string Resolver(CartaDatos c, int indice, bool forzar = false)
        {
            if (c == null || c.opciones == null || indice < 0 || indice >= c.opciones.Count) return null;
            var o = c.opciones[indice];
            if (!forzar && !OpcionDisponible(o)) return null;
            estado.AplicarTodos(o.efectos);
            if (!Texto.Vacio(o.abre))
            {
                if (catalogo.Carta(o.abre) == null) EstadoPartida.Avisa("la carta " + c.id + " abre una que no existe: " + o.abre);
                else if (!estado.pendientes.Exists(p => p.id == o.abre))
                    estado.pendientes.Add(new CartaPendiente { id = o.abre, desdeDia = estado.dia + Math.Max(0, o.retraso) });
            }
            string r = Texto.De(o.resultado);
            if (OpcionAplicada != null) OpcionAplicada(c, o, r);
            return r;
        }
    }
}
