using System;
using UnityEngine;

namespace TheFog.Infectados
{
    /// <summary>
    /// Un infectado en fase cazadora en la escena: percepción, movimiento y sonido alrededor de la MaquinaCazador.
    /// Lo crea DirectorCazadores (no se coloca a mano). Sin modelo no se ve nada: solo se oye (CLAUDE.md, norma 1: nada de
    /// primitivas). Con modelo (DirectorCazadores.modeloCazador o Resources/Infectados/infectado), lo instancia como hijo y
    /// le pasa al Animator, si lo tiene, los parámetros Estado (int), Velocidad (float) y CuatroPatas (bool).
    ///
    /// Percepción: ve a Daniel dentro de un cono (anguloVista) y de una distancia que la niebla recorta
    /// (distanciaVistaMax → distanciaVistaMin con niebla 5), si nada se interpone (Linecast). Le oye si corre cerca
    /// (distanciaOido; andando, la mitad). Movimiento: en línea recta hacia Daniel o su rastro, pegado al suelo, rodeando
    /// lo que tenga delante. Nunca entra en una luz cálida ni en un refugio.
    /// </summary>
    public class CazadorInfectado : MonoBehaviour
    {
        public string idVecino = "";
        public int etapa = 3;
        public MaquinaCazador Maquina { get; private set; }
        public SonidoCazador Sonido { get; private set; }

        /// <summary>Ha alcanzado a Daniel (id del vecino).</summary>
        public event Action<CazadorInfectado> AlAlcanzar;

        ReglasInfectados r;
        Func<bool> puedeCazarAhora;
        Func<float> niebla01;
        Transform cabeza;          // la cámara de Daniel
        Vector3 rastro;            // última posición donde le percibió
        Vector3 danielAntes;
        float velocidadDaniel;
        Vector3 destinoPaseo;
        float relojPaseo;
        System.Random azar;
        Animator animator;
        bool animatorConParametros;
        static readonly int HashEstado = Animator.StringToHash("Estado");
        static readonly int HashVelocidad = Animator.StringToHash("Velocidad");
        static readonly int HashCuatroPatas = Animator.StringToHash("CuatroPatas");
        float velocidadActual;

        /// <summary>Lo llama el director justo después de crearlo.</summary>
        public void Preparar(CazadorPlaneado plan, ReglasInfectados reglas, Transform camaraDaniel, Func<bool> puedeCazar, Func<float> niebla, GameObject modelo)
        {
            r = reglas ?? new ReglasInfectados();
            idVecino = plan.id ?? "";
            etapa = plan.etapa;
            cabeza = camaraDaniel;
            puedeCazarAhora = puedeCazar;
            niebla01 = niebla;
            azar = new System.Random(plan.semilla);
            Maquina = new MaquinaCazador(r, plan.semilla);
            destinoPaseo = transform.position;
            if (cabeza != null) danielAntes = cabeza.position;

            var fuente = gameObject.GetComponent<AudioSource>();
            if (fuente == null) fuente = gameObject.AddComponent<AudioSource>();
            Sonido = gameObject.AddComponent<SonidoCazador>();
            Sonido.Preparar(plan.semilla, etapa);

            if (modelo != null)
            {
                var m = Instantiate(modelo, transform);
                m.transform.localPosition = Vector3.zero;
                m.transform.localRotation = Quaternion.identity;
                animator = m.GetComponentInChildren<Animator>();
                if (animator != null && animator.runtimeAnimatorController != null)
                {
                    // Solo se usan si están los tres (si no, Unity avisaría cada fotograma).
                    int hay = 0;
                    foreach (var p in animator.parameters)
                        if (p.nameHash == HashEstado || p.nameHash == HashVelocidad || p.nameHash == HashCuatroPatas) hay++;
                    animatorConParametros = hay == 3;
                    if (!animatorConParametros) Debug.LogWarning("[Infectados] El Animator del modelo no tiene los parámetros Estado, Velocidad y CuatroPatas: se queda en su animación por defecto.");
                }
            }
        }

        /// <summary>Daniel, a la altura de los pies (la cámara menos la altura de los ojos).</summary>
        Vector3 PiesDaniel { get { return cabeza != null ? cabeza.position - Vector3.up * 1.6f : transform.position; } }

        void Update()
        {
            if (Maquina == null || cabeza == null || Maquina.Terminado) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 pies = PiesDaniel;
            velocidadDaniel = Vector3.Distance(Plano(cabeza.position), Plano(danielAntes)) / dt;
            danielAntes = cabeza.position;

            float distancia = Vector3.Distance(Plano(transform.position), Plano(pies));
            bool percibe = Ve(distancia) || Oye(distancia);
            if (percibe) rastro = pies;

            var p = new PercepcionCazador
            {
                percibe = percibe,
                distancia = Mathf.Abs(transform.position.y - pies.y) < 2.5f ? distancia : float.MaxValue,
                danielEnLuzCalida = LuzCalida.En(pies, r.radioLuzCalida),
                cazadorEnLuzCalida = LuzCalida.En(transform.position, r.radioLuzCalida),
                danielEnRefugio = RefugioInfectados.En(pies) != null,
                puedeCazar = puedeCazarAhora == null || puedeCazarAhora(),
            };
            var antes = Maquina.Estado;
            Maquina.Paso(dt, p);
            if (Maquina.Estado == EstadoCazador.Alcanzado)
            {
                if (AlAlcanzar != null) AlAlcanzar(this);
                return;
            }
            if (antes != EstadoCazador.Mirada && Maquina.Estado == EstadoCazador.Mirada) MirarA(pies, 1f);

            Mover(dt, pies);
            Sonido.niebla01 = niebla01 != null ? niebla01() : 0f;
            Sonido.Actualizar(Maquina, velocidadActual, distancia, dt);
            Animar();
        }

        static Vector3 Plano(Vector3 v) { return new Vector3(v.x, 0f, v.z); }

        float DistanciaVista()
        {
            float n = niebla01 != null ? Mathf.Clamp01(niebla01()) : 0f;
            return Mathf.Lerp(r.distanciaVistaMax, r.distanciaVistaMin, n);
        }

        bool Ve(float distancia)
        {
            if (distancia > DistanciaVista()) return false;
            Vector3 ojos = transform.position + Vector3.up * (Maquina.ACuatroPatas ? 0.7f : 1.6f);
            Vector3 hacia = cabeza.position - ojos;
            // En plena carrera ya no hace falta que le tenga delante: va a por él.
            if (Maquina.Estado != EstadoCazador.Carrera && Vector3.Angle(Plano(transform.forward), Plano(hacia)) > r.anguloVista * 0.5f) return false;
            RaycastHit h;
            if (Physics.Linecast(ojos, cabeza.position, out h))
            {
                // Lo que choca es Daniel o algo suyo: le ve. Si no, algo se interpone.
                if (h.transform == null || !h.transform.IsChildOf(cabeza.root)) return false;
            }
            return true;
        }

        bool Oye(float distancia)
        {
            float d = velocidadDaniel > 3f ? r.distanciaOido : (velocidadDaniel > 0.5f ? r.distanciaOido * 0.5f : 0f);
            return distancia <= d;
        }

        void Mover(float dt, Vector3 pies)
        {
            float v = Maquina.Velocidad;
            int sentido = Maquina.Sentido;
            Vector3 objetivo;
            if (sentido > 0) objetivo = Maquina.Estado == EstadoCazador.Carrera ? (Maquina.SinPercibir > 0f ? rastro : pies) : rastro;
            else if (sentido < 0) objetivo = transform.position + Plano(transform.position - pies).normalized * 5f;
            else
            {
                // A lo suyo: quieto la mayor parte del tiempo, a veces unos pasos (siempre fuera de la luz).
                relojPaseo -= dt;
                if (relojPaseo <= 0f)
                {
                    relojPaseo = 6f + (float)azar.NextDouble() * 10f;
                    if (azar.NextDouble() < 0.45)
                    {
                        double ang = azar.NextDouble() * Math.PI * 2.0;
                        destinoPaseo = transform.position + new Vector3((float)Math.Cos(ang), 0f, (float)Math.Sin(ang)) * (2f + (float)azar.NextDouble() * 4f);
                    }
                    else destinoPaseo = transform.position;
                }
                objetivo = destinoPaseo;
                if (Maquina.Estado == EstadoCazador.Normal && Plano(destinoPaseo - transform.position).sqrMagnitude > 0.04f) v = r.velocidadAndar;
                if (Maquina.Estado == EstadoCazador.Mirada) v = 0f;
            }

            Vector3 dir = Plano(objetivo - transform.position);
            if (dir.sqrMagnitude < 0.04f)
            {
                if (Maquina.Estado == EstadoCazador.PierdeRastro) Maquina.LlegoAlRastro();
                velocidadActual = 0f;
                return;
            }
            dir.Normalize();
            dir = Rodear(dir);
            Vector3 siguiente = transform.position + dir * v * dt;
            // Nunca entra en una luz cálida ni en un refugio (salvo para salir de ellos).
            if (!LuzCalida.En(transform.position, r.radioLuzCalida) && (LuzCalida.En(siguiente, r.radioLuzCalida) || RefugioInfectados.En(siguiente) != null))
            {
                velocidadActual = 0f;
                return;
            }
            siguiente = AlSuelo(siguiente);
            transform.position = siguiente;
            velocidadActual = v;
            if (sentido >= 0) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Mathf.Clamp01(dt * (Maquina.Estado == EstadoCazador.Carrera ? 10f : 3f)));
        }

        /// <summary>Si hay algo delante (a la altura de las rodillas), prueba a los lados.</summary>
        Vector3 Rodear(Vector3 dir)
        {
            Vector3 o = transform.position + Vector3.up * 0.5f;
            RaycastHit h;
            if (!Physics.SphereCast(o, 0.3f, dir, out h, 1.2f) || h.normal.y > 0.6f || (cabeza != null && h.transform != null && h.transform.IsChildOf(cabeza.root))) return dir;
            float[] giros = { 45f, -45f, 90f, -90f };
            foreach (float g in giros)
            {
                Vector3 d = Quaternion.Euler(0f, g, 0f) * dir;
                if (!Physics.SphereCast(o, 0.3f, d, out h, 1.2f) || h.normal.y > 0.6f) return d;   // el suelo en cuesta no estorba
            }
            return Vector3.zero;
        }

        static Vector3 AlSuelo(Vector3 p)
        {
            RaycastHit h;
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out h, 12f)) p.y = h.point.y;
            return p;
        }

        void MirarA(Vector3 p, float t)
        {
            Vector3 d = Plano(p - transform.position);
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d.normalized);
        }

        void Animar()
        {
            if (!animatorConParametros || animator == null) return;
            animator.SetInteger("Estado", (int)Maquina.Estado);
            animator.SetFloat(HashVelocidad, velocidadActual);
            animator.SetBool(HashCuatroPatas, Maquina.Estado == EstadoCazador.Carrera);
        }

        /// <summary>Lejos y fuera de la vista de Daniel (para retirarlo sin que se note).</summary>
        public bool FueraDeVista(float distanciaMinima)
        {
            if (cabeza == null) return true;
            Vector3 d = transform.position - cabeza.position;
            if (d.magnitude < distanciaMinima) return false;
            return Vector3.Angle(cabeza.forward, d) > 75f;
        }
    }
}
