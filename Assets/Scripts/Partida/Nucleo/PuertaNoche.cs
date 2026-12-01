using System;
using System.Collections.Generic;

namespace TheFog.Partida
{
    /// <summary>Un vecino en la puerta esta noche.</summary>
    public class Visitante
    {
        public VecinoDatos datos;
        public VecinoEstado estado;
        /// <summary>Las señales que enseña esta noche (según su estado real y el azar).</summary>
        public readonly List<SenalVecino> senales = new List<SenalVecino>();
        /// <summary>Lo que Daniel ha averiguado al comprobar señales (en orden).</summary>
        public readonly List<string> hallazgos = new List<string>();
        public readonly HashSet<int> comprobadas = new HashSet<int>();
        /// <summary>"", "abrir", "manta" o "no_abrir".</summary>
        public string decision = "";
        public bool Resuelto { get { return decision.Length > 0; } }
    }

    /// <summary>
    /// La puerta por la noche: 1–3 visitantes según el día y la niebla; comprobar una señal gasta lo que diga su vecino;
    /// abrir (si quedan camas: cuartel 4, torre 2), pasar una manta sin abrir o no abrir. Sin interfaz: eventos y métodos.
    /// Lo que pasa con los de fuera esa noche se decide en la madrugada (MotorPartida).
    /// </summary>
    public class PuertaNoche
    {
        readonly CatalogoPartida catalogo;
        readonly EstadoPartida estado;

        public event Action<Visitante> VisitanteLlega;
        /// <summary>Visitante y texto de lo que ha pasado.</summary>
        public event Action<Visitante, string> VisitanteResuelto;

        public PuertaNoche(CatalogoPartida catalogo, EstadoPartida estado)
        {
            this.catalogo = catalogo;
            this.estado = estado;
        }

        ReglasPartida R { get { return estado.reglas; } }

        /// <summary>Cuántos llaman esta noche: 1 + (día ≥ 3) + (niebla ≥ 3) + (luz del porche) + azar, entre el mínimo y el máximo.</summary>
        public int CuantosEstaNoche()
        {
            int n = R.visitantesMin;
            if (estado.dia >= R.diaSegundoVisitante) n++;
            if (estado.niebla >= R.nieblaVisitanteExtra) n++;
            if (!Texto.Vacio(R.banderaVisitanteExtra) && estado.Bandera(R.banderaVisitanteExtra)) n++;
            if (estado.Azar.Probabilidad(R.probVisitanteAzar)) n++;
            return EstadoPartida.Limita(n, R.visitantesMin, R.visitantesMax);
        }

        /// <summary>Prepara la fila de visitantes de esta noche (puede salir vacía si no queda nadie fuera).</summary>
        public List<Visitante> PrepararNoche()
        {
            var fila = new List<Visitante>();
            int n = CuantosEstaNoche();
            var libres = new List<VecinoDatos>();
            var pesos = new List<float>();
            foreach (var d in catalogo.vecinos)
            {
                var v = estado.Vecino(d.id);
                if (v == null || v.ido || v.Dentro || estado.dia < d.primerDia || v.ultimaVisita == estado.dia) continue;
                if (estado.Bandera("no_viene_" + d.id)) continue;
                libres.Add(d);
                pesos.Add(d.pesoVisita * (v.estado == "sano" ? 1f : R.factorVisitaEnfermo));
            }
            for (int k = 0; k < n && libres.Count > 0; k++)
            {
                int i = estado.Azar.PorPeso(pesos);
                if (i < 0) break;
                fila.Add(Crear(libres[i]));
                libres.RemoveAt(i);
                pesos.RemoveAt(i);
            }
            return fila;
        }

        Visitante Crear(VecinoDatos d)
        {
            var v = new Visitante { datos = d, estado = estado.Vecino(d.id) };
            v.estado.visitas++;
            v.estado.ultimaVisita = estado.dia;
            foreach (var s in Lista.De(d.senales))
            {
                bool tira = estado.Azar.Probabilidad(s.probabilidad);   // se tira siempre, para no depender del estado al repetir
                bool etapa = v.estado.estado != "infectado" || v.estado.Etapa >= s.etapaMinima;
                if (tira && etapa && Lista.De(s.mostrarSi).Contains(v.estado.estado)) v.senales.Add(s);
            }
            return v;
        }

        /// <summary>Avisa a la interfaz de que el visitante está en la puerta (lo llama el motor al pasar a él).</summary>
        public void Anunciar(Visitante v)
        {
            if (VisitanteLlega != null) VisitanteLlega(v);
        }

        // ------------------------------------------------------------ Comprobar

        public bool PuedeComprobar(Visitante v, int indice)
        {
            if (v == null || v.Resuelto || indice < 0 || indice >= v.senales.Count) return false;
            if (v.comprobadas.Contains(indice) || v.comprobadas.Count >= R.comprobacionesPorVisitante) return false;
            var c = v.senales[indice].comprobar;
            if (c == null) return false;
            if (!estado.CumpleTodas(c.condiciones)) return false;
            // El coste tiene que poder pagarse: un «recurso:x-N» exige tener N.
            foreach (string e in Lista.De(c.coste))
            {
                Gramatica.Efecto ef; string error;
                if (Gramatica.LeerEfecto(e, out ef, out error) && ef.tipo == Gramatica.TipoEfecto.Recurso && ef.signo == '-' && estado.Recurso(ef.nombre) < ef.numero)
                    return false;
            }
            return true;
        }

        /// <summary>Comprueba una señal: paga el coste y devuelve lo que se averigua según el estado real. null si no se puede.</summary>
        public string Comprobar(Visitante v, int indice)
        {
            if (!PuedeComprobar(v, indice)) return null;
            var c = v.senales[indice].comprobar;
            estado.AplicarTodos(c.coste);
            v.comprobadas.Add(indice);
            string r;
            switch (v.estado.estado)
            {
                case "infectado": r = c.resultadoInfectado; break;
                case "expuesto": r = c.resultadoExpuesto; break;
                default: r = c.resultadoSano; break;
            }
            r = Texto.De(r);
            v.hallazgos.Add(r);
            return r;
        }

        // ------------------------------------------------------------ Decidir

        public bool PuedeAbrir(Visitante v) { return v != null && !v.Resuelto && estado.PlazasLibres() > 0; }
        public bool PuedeDarManta(Visitante v) { return v != null && !v.Resuelto && estado.Recurso("mantas") > 0; }

        public string Abrir(Visitante v)
        {
            if (!PuedeAbrir(v)) return null;
            estado.Meter(v.estado);
            estado.AplicarTodos(v.datos.efectosAbrir);
            Recuerda(v, "acogido", "c_abrio");   // Hilo caminos
            string t = Texto.Vacio(v.datos.textoAbrir) ? catalogo.T("puerta_abrir", v.datos.nombre) : v.datos.textoAbrir;
            if (v.estado.refugio == "torre") t += "\n\n" + catalogo.T("puerta_a_la_torre", v.datos.nombre);
            return Cierra(v, "abrir", t);
        }

        public string DarManta(Visitante v)
        {
            if (!PuedeDarManta(v)) return null;
            estado.Aplicar("recurso:mantas-1");
            estado.AplicarTodos(v.datos.efectosManta);
            v.estado.mantaDia = estado.dia;
            v.estado.rechazadoDia = estado.dia;
            Recuerda(v, "manta", "c_manta");   // Hilo caminos
            string t = Texto.Vacio(v.datos.textoManta) ? catalogo.T("puerta_manta", v.datos.nombre) : v.datos.textoManta;
            return Cierra(v, "manta", t);
        }

        public string NoAbrir(Visitante v)
        {
            if (v == null || v.Resuelto) return null;
            estado.AplicarTodos(v.datos.efectosNoAbrir);
            v.estado.rechazadoDia = estado.dia;
            Recuerda(v, "fuera", "c_fuera");   // Hilo caminos
            string t = Texto.Vacio(v.datos.textoNoAbrir) ? catalogo.T("puerta_no_abrir", v.datos.nombre) : v.datos.textoNoAbrir;
            return Cierra(v, "no_abrir", t);
        }

        /// <summary>
        /// Hilo caminos: la puerta deja memoria por vecino (guion maestro, apartados 4 y 10.4): «&lt;vecino&gt;_acogido»,
        /// «&lt;vecino&gt;_manta» o «&lt;vecino&gt;_fuera», y suma al contador de esa salida (c_abrio, c_manta, c_fuera).
        /// Las banderas no se quitan: son recuerdos; si hace falta saber si está dentro ahora, es «vecino:&lt;id&gt;:dentro».
        /// </summary>
        void Recuerda(Visitante v, string que, string contador)
        {
            estado.Aplicar("bandera:" + v.datos.id + "_" + que);
            estado.Aplicar("cuenta:" + contador + "+1");
        }

        string Cierra(Visitante v, string decision, string texto)
        {
            v.decision = decision;
            if (VisitanteResuelto != null) VisitanteResuelto(v, texto);
            return texto;
        }
    }
}
