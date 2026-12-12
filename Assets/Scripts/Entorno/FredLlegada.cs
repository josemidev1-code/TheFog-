using System;
using System.Collections;
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// La llegada de Fred al cuartel: viene andando por el sendero, se planta de frente a la puerta, da dos golpes en la
    /// hoja con los nudillos y se queda esperando en el porche. Antes, durante la primera vigilancia, se le ve parado en
    /// la pista de la mina por la cámara de la tablet, descargando el peso de una pierna.
    ///
    /// Va en el objeto raíz «FRED». El constructor de la escena le da las referencias acordadas con la ficha de
    /// producción: inicio del sendero (camino[0]), posición y orientación de espera («espera») y punto de contacto de
    /// la mano en la hoja («contacto»), más por dónde se marcha («salida») y dónde se queda si entra («dentro»).
    /// La llegada se activa una sola vez (Llegar) y deja a Fred en Estado.Esperando, disponible para la conversación;
    /// después puede volver a llamar (LlamarOtraVez), apartarse de la hoja (Apartarse), entrar (PonerDentro) o
    /// marcharse (Marcharse). No decide nada de la partida ni reproduce sonido: avisa con eventos.
    ///
    /// El cuerpo es el hijo «cuerpo». Con Animator (el personaje de Fred, con su Avatar) se le pasan «Velocidad» (m/s),
    /// «Ritmo» (velocidad del ciclo de andar, 1 = normal), «Llamar» (disparo) y «Esperando» (bool), y los dos golpes
    /// llegan por eventos de animación (FredEventos.Golpe). Mientras llama cierra el puño: es la forma «Puno» de su
    /// malla (tools/fred_puno.py), que este componente lleva de 0 a 100.
    /// Sin Animator (malla provisional) el gesto se marca por tiempo y el cuerpo se mece para descargar la pierna.
    /// </summary>
    public class FredLlegada : MonoBehaviour
    {
        /// <summary>Apartado = un paso atrás, dejando sitio a la hoja; Marchando = se va; Dentro = en el cuartel, junto a la estufa.</summary>
        public enum Estado { Oculto, EnCamara, Andando, Llamando, Esperando, Apartado, Marchando, Dentro }

        /// <summary>
        /// Lo que la animación de llamar da por hecho (tools/fred_animaciones.py: ACORDADO y HOJA_NORMAL), en el marco de
        /// Fred plantado en «espera» (x = su derecha, y = arriba, z = delante): dónde toca la mano y hacia dónde mira la
        /// madera. Desde el 27/11 Fred se planta de frente a la hoja (antes esperaba junto al pomo, con la hoja en
        /// diagonal, y daba de revés casi en el canto). El contacto está sobre la cara de fuera de la hoja.
        /// El constructor de la escena lo cumple; THE FOG → Bosque → 3 y la prueba en Play lo comprueban.
        /// </summary>
        public static readonly Vector3 ContactoPrevisto = new Vector3(0.12f, 1.32f, 0.43f);
        public static readonly Vector3 HojaPrevista = new Vector3(0f, 0f, -1f);
        /// <summary>Cuánto sigue la hoja desde el contacto hacia el canto del pomo (tools/fred_animaciones.py: HACIA_POMO).</summary>
        public const float ContactoAlPomo = 0.40f;

        [Header("Referencias de la escena (las pone el constructor)")]
        [Tooltip("De «Fred inicio» al pie del porche, en orden. El último tramo acaba en «espera».")]
        public Transform[] camino;
        [Tooltip("Dónde planta los pies ante la puerta; su frente (z) es hacia donde mira.")]
        public Transform espera;
        [Tooltip("Punto de la hoja que toca la mano derecha.")]
        public Transform contacto;
        [Tooltip("Dónde se le ve por la cámara de la pista de la mina.")]
        public Transform enCamara;
        [Tooltip("Por dónde se marcha, en orden: del porche al camino de Valdara. Al llegar al último punto deja de verse.")]
        public Transform[] salida;
        [Tooltip("Dónde se queda si Daniel le abre: de pie junto a la estufa, mirando hacia donde mire este punto.")]
        public Transform dentro;
        public Transform cuerpo;

        [Header("Marcha")]
        public float velocidad = 1.25f;
        public float giro = 200f;          // grados por segundo
        public float zancada = 0.72f;      // metros entre pisadas

        [Header("Gesto sin animación (malla provisional)")]
        public float primerGolpe = 0.55f;
        public float segundoGolpe = 1.0f;
        public float finDelGesto = 1.7f;

        public Estado estado = Estado.Oculto;
        /// <summary>true desde que se ha pedido la llegada: no se repite.</summary>
        public bool LlegadaIniciada { get; private set; }
        public bool Esperando { get { return estado == Estado.Esperando; } }
        public int Golpes { get; private set; }

        /// <summary>Cada nudillo en la hoja: posición del contacto.</summary>
        public event Action<Vector3> AlGolpe;
        /// <summary>Fin del gesto de llamar: Fred pasa a esperar. Lo escucha el guion de la puerta.</summary>
        public event Action AlTerminarLlamada;
        /// <summary>Cada pisada: dónde y si es sobre las tablas del porche.</summary>
        public event Action<Vector3, bool> AlPaso;
        /// <summary>Se ha marchado: ya no se le ve.</summary>
        public event Action AlMarcharse;
        /// <summary>¿Trae su malla la forma del puño cerrado?</summary>
        public bool TienePuno { get { return formaPuno >= 0; } }
        /// <summary>Cuánto tiene cerrado el puño, de 0 a 1.</summary>
        public float Puno { get { return puno; } }

        Animator animator;
        Collider propio;
        SkinnedMeshRenderer piel;          // la malla que lleva la forma del puño
        int formaPuno = -1;
        float puno;
        float andado, tEstado, fase;
        Vector3 cuerpoPos0;
        Quaternion cuerpoRot0;
        bool cuerpoGuardado;
        static readonly RaycastHit[] golpes = new RaycastHit[12];

        static readonly int pVelocidad = Animator.StringToHash("Velocidad");
        static readonly int pLlamar = Animator.StringToHash("Llamar");
        static readonly int pEsperando = Animator.StringToHash("Esperando");
        static readonly int pRitmo = Animator.StringToHash("Ritmo");

        void Awake()
        {
            if (cuerpo == null && transform.childCount > 0) cuerpo = transform.GetChild(0);
            if (cuerpo != null)
            {
                animator = cuerpo.GetComponentInChildren<Animator>(true);
                if (animator != null && animator.runtimeAnimatorController == null) animator = null;
                cuerpoPos0 = cuerpo.localPosition; cuerpoRot0 = cuerpo.localRotation; cuerpoGuardado = true;
                foreach (var r in cuerpo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var m = r.sharedMesh;
                    if (m == null) continue;
                    for (int i = 0; i < m.blendShapeCount && formaPuno < 0; i++)
                        if (m.GetBlendShapeName(i).EndsWith("Puno", StringComparison.OrdinalIgnoreCase)) { piel = r; formaPuno = i; }
                    if (formaPuno >= 0) break;
                }
            }
            propio = GetComponent<Collider>();
            Ver(estado != Estado.Oculto);
        }

        void Ver(bool on)
        {
            if (cuerpo != null && cuerpo.gameObject.activeSelf != on) cuerpo.gameObject.SetActive(on);
            if (propio != null) propio.enabled = on;
        }

        void Poner(Estado e)
        {
            estado = e; tEstado = 0f;
            if (animator != null && animator.isActiveAndEnabled)
            {
                animator.SetBool(pEsperando, e == Estado.Esperando || e == Estado.EnCamara || e == Estado.Apartado || e == Estado.Dentro);
                if (e != Estado.Andando) animator.SetFloat(pVelocidad, 0f);
            }
        }

        /// <summary>
        /// Mientras Daniel mira el monitor: Fred aparece parado en la pista de la mina (o deja de verse). No hace nada si
        /// la llegada ya ha empezado.
        /// </summary>
        public void MostrarEnCamara(bool on)
        {
            if (LlegadaIniciada) return;
            if (on && enCamara != null)
            {
                transform.SetPositionAndRotation(AlSuelo(enCamara.position), Quaternion.Euler(0f, enCamara.eulerAngles.y, 0f));
                Ver(true);
                Poner(Estado.EnCamara);
            }
            else
            {
                Ver(false);
                Poner(Estado.Oculto);
            }
        }

        /// <summary>Empieza la llegada. Solo la primera llamada hace algo; devuelve false si ya estaba en marcha o faltan referencias.</summary>
        public bool Llegar()
        {
            if (LlegadaIniciada) return false;
            if (espera == null || camino == null || camino.Length == 0 || camino[0] == null)
            {
                Debug.LogWarning("[Bosque] Fred no tiene camino o punto de espera: no puede llegar.");
                return false;
            }
            LlegadaIniciada = true;
            StartCoroutine(Llegada());
            return true;
        }

        IEnumerator Llegada()
        {
            transform.SetPositionAndRotation(AlSuelo(camino[0].position), Quaternion.LookRotation(Plano(Destino(1) - camino[0].position)));
            Ver(true);
            Poner(Estado.Andando);
            andado = 0f;

            // De punto en punto; el último destino es el de espera.
            int total = camino.Length + 1;
            for (int i = 1; i < total; i++)
            {
                Vector3 destino = Destino(i);
                bool ultimo = i == total - 1;
                float tope = Time.time + 90f;                      // ningún tramo dura tanto: si algo lo retiene, salta al punto
                while (Time.time < tope)
                {
                    Vector3 a = Plano(destino - transform.position);
                    float d = a.magnitude;
                    if (d < (ultimo ? 0.05f : 0.3f)) break;
                    float v = velocidad;
                    if (ultimo) v = Mathf.Lerp(0.35f, velocidad, Mathf.Clamp01(d / 1.3f));   // se frena al llegar a la puerta
                    Avanzar(a / d, Mathf.Min(v * Time.deltaTime, d), v);
                    yield return null;
                }
                if (ultimo) transform.position = AlSuelo(destino);
            }

            // Se cuadra ante la hoja y planta los dos pies.
            // La orientación es la del punto de espera: deja el contacto un poco a su derecha, delante del hombro que llama.
            Vector3 hacia = Plano(espera.forward);
            if (hacia.sqrMagnitude < 1e-4f && contacto != null) hacia = Plano(contacto.position - transform.position);
            Quaternion meta = Quaternion.LookRotation(hacia.normalized);
            if (animator != null) animator.SetFloat(pVelocidad, 0f);
            for (float t = 0f; t < 2f && Quaternion.Angle(transform.rotation, meta) > 1f; t += Time.deltaTime)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, meta, giro * 0.6f * Time.deltaTime);
                yield return null;
            }
            transform.rotation = meta;
            yield return new WaitForSeconds(0.45f);

            // Dos golpes con la derecha.
            Poner(Estado.Llamando);
            yield return Gesto();

            Poner(Estado.Esperando);
            var fin = AlTerminarLlamada;
            if (fin != null) fin();
        }

        /// <summary>El gesto de llamar: dos golpes. El estado ya es Llamando.</summary>
        IEnumerator Gesto()
        {
            Golpes = 0;
            if (animator != null)
            {
                animator.SetTrigger(pLlamar);
                // Los golpes llegan por los eventos de la animación; si a los 4 s falta alguno, se dan aquí.
                for (float t = 0f; t < 4f && Golpes < 2; t += Time.deltaTime) yield return null;
                while (Golpes < 2) { Golpe(); yield return new WaitForSeconds(0.45f); }
                yield return new WaitForSeconds(0.7f);
            }
            else
            {
                yield return new WaitForSeconds(primerGolpe);
                Golpe();
                yield return new WaitForSeconds(Mathf.Max(0.2f, segundoGolpe - primerGolpe));
                Golpe();
                yield return new WaitForSeconds(Mathf.Max(0.2f, finDelGesto - segundoGolpe));
            }
        }

        /// <summary>
        /// Vuelve a dar dos golpes (Daniel no contesta, o le ha dicho que no abre). Solo si está esperando ante la hoja.
        /// No avisa con AlTerminarLlamada: ese aviso es el de la llegada.
        /// </summary>
        public bool LlamarOtraVez()
        {
            if (estado != Estado.Esperando) return false;
            StartCoroutine(OtraLlamada());
            return true;
        }

        IEnumerator OtraLlamada()
        {
            // Sin tocar el parámetro «Esperando» del Animator: así la toma de llamar vuelve sola a la de esperar.
            estado = Estado.Llamando; tEstado = 0f;
            yield return Gesto();
            Poner(Estado.Esperando);
        }

        /// <summary>
        /// Da unos pasos atrás, sin volverse, para dejar sitio a la hoja (abre hacia fuera y él está delante).
        /// Devuelve false si no está esperando ante la puerta. Al acabar queda en Estado.Apartado.
        /// </summary>
        public bool Apartarse(float metros)
        {
            if (estado != Estado.Esperando) return false;
            StartCoroutine(Retroceso(Mathf.Max(0.1f, metros)));
            return true;
        }

        IEnumerator Retroceso(float metros)
        {
            Poner(Estado.Apartado);
            Vector3 atras = -Plano(transform.forward).normalized;
            const float v = 0.7f;
            for (float hecho = 0f; hecho < metros;)
            {
                float paso = Mathf.Min(v * Time.deltaTime, metros - hecho);
                Vector3 p = transform.position + atras * paso;
                p.y = Mathf.MoveTowards(transform.position.y, AlSuelo(p).y, 2.2f * Time.deltaTime);
                transform.position = p;
                if (animator != null) { animator.SetFloat(pVelocidad, v); animator.SetFloat(pRitmo, -0.6f); }   // el ciclo de andar, al revés
                hecho += paso; andado += paso;
                if (andado >= zancada * 0.6f)
                {
                    andado = 0f;
                    var ap = AlPaso;
                    if (ap != null) ap(transform.position, SobreTablas);
                }
                yield return null;
            }
            if (animator != null) { animator.SetFloat(pVelocidad, 0f); animator.SetFloat(pRitmo, 1f); }
        }

        /// <summary>
        /// Se marcha por «salida» (sin ella, por donde vino) y deja de verse al llegar al último punto. Avisa con
        /// AlMarcharse. Devuelve false si no está en el porche (esperando o apartado).
        /// </summary>
        public bool Marcharse()
        {
            if (estado != Estado.Esperando && estado != Estado.Apartado) return false;
            StopAllCoroutines();
            if (animator != null) animator.SetFloat(pRitmo, 1f);
            StartCoroutine(Marcha());
            return true;
        }

        IEnumerator Marcha()
        {
            Poner(Estado.Marchando);
            andado = 0f;
            bool hayRuta = salida != null && salida.Length > 0;
            int n = hayRuta ? salida.Length : (camino != null ? camino.Length : 0);
            for (int i = 0; i < n; i++)
            {
                Transform punto = hayRuta ? salida[i] : camino[n - 1 - i];
                if (punto == null) continue;
                float tope = Time.time + 90f;
                while (Time.time < tope)
                {
                    Vector3 a = Plano(punto.position - transform.position);
                    float d = a.magnitude;
                    if (d < 0.3f) break;
                    Avanzar(a / d, Mathf.Min(velocidad * Time.deltaTime, d), velocidad);
                    yield return null;
                }
            }
            Ver(false);
            Poner(Estado.Oculto);
            var fin = AlMarcharse;
            if (fin != null) fin();
        }

        /// <summary>Daniel le ha abierto: aparece dentro del cuartel, en el punto «dentro» (o donde se le diga), y se queda de pie.</summary>
        public void PonerDentro()
        {
            if (dentro == null) return;
            StopAllCoroutines();
            if (animator != null) { animator.SetFloat(pVelocidad, 0f); animator.SetFloat(pRitmo, 1f); }
            transform.SetPositionAndRotation(dentro.position, Quaternion.Euler(0f, dentro.eulerAngles.y, 0f));
            Ver(true);
            Poner(Estado.Dentro);
        }

        /// <summary>Un nudillo en la hoja. Lo llama el evento de la animación (FredEventos) o, sin ella, el gesto por tiempo.</summary>
        public void Golpe()
        {
            if (estado != Estado.Llamando || Golpes >= 2) return;
            Golpes++;
            var g = AlGolpe;
            if (g != null) g(contacto != null ? contacto.position : transform.position + transform.forward * 0.5f + Vector3.up * 1.4f);
        }

        Vector3 Destino(int i)
        {
            if (i < camino.Length && camino[i] != null) return camino[i].position;
            return espera.position;
        }

        static Vector3 Plano(Vector3 v) { v.y = 0f; return v; }

        void Avanzar(Vector3 dir, float paso, float v)
        {
            if (dir.sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), giro * Time.deltaTime);
            Vector3 p = transform.position + dir * paso;
            Vector3 suelo = AlSuelo(p);
            p.y = Mathf.MoveTowards(transform.position.y, suelo.y, 2.2f * Time.deltaTime);
            transform.position = p;
            if (animator != null)
            {
                animator.SetFloat(pVelocidad, v);
                animator.SetFloat(pRitmo, Mathf.Clamp(v / Mathf.Max(0.1f, velocidad), 0.35f, 1.2f));   // el ciclo de andar se acompasa al frenar
            }
            andado += paso;
            if (andado >= zancada)
            {
                andado -= zancada;
                var ap = AlPaso;
                if (ap != null) ap(transform.position, SobreTablas);
            }
        }

        /// <summary>¿Lo último que pisó era del edificio (las tablas del porche) y no el terreno?</summary>
        public bool SobreTablas { get; private set; }

        /// <summary>El punto sobre el suelo (terreno, porche o lo que haya), sin contar el propio cuerpo.</summary>
        Vector3 AlSuelo(Vector3 p)
        {
            int n = Physics.RaycastNonAlloc(new Vector3(p.x, p.y + 1.6f, p.z), Vector3.down, golpes, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float mejor = float.MinValue; bool tablas = false;
            for (int i = 0; i < n; i++)
            {
                var c = golpes[i].collider;
                if (c == null || c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<CharacterController>() != null) continue;   // Daniel no es suelo
                if (golpes[i].point.y > mejor) { mejor = golpes[i].point.y; tablas = !(c is TerrainCollider); }
            }
            if (mejor > float.MinValue) { p.y = mejor; SobreTablas = tablas; }
            return p;
        }

        void Update()
        {
            tEstado += Time.deltaTime;
            // El puño: se cierra al levantar la mano para llamar y se abre al bajarla. Aquí solo se calcula; se aplica
            // en LateUpdate (ver allí por qué).
            if (formaPuno >= 0 && piel != null)
            {
                float meta = estado == Estado.Llamando ? 1f : 0f;
                if (puno != meta) puno = Mathf.MoveTowards(puno, meta, Time.deltaTime / (meta > puno ? 0.28f : 0.5f));
            }
            if (animator != null || cuerpo == null || !cuerpoGuardado) return;

            // Malla provisional, sin huesos: el cuerpo entero se mece. Al andar, un cabeceo por paso (más corto sobre la
            // pierna que le duele); parado, descarga el peso de esa pierna y cada tanto lo cambia un momento.
            Vector3 pos = cuerpoPos0; Quaternion rot = cuerpoRot0;
            if (estado == Estado.Andando || estado == Estado.Marchando)
            {
                fase += Time.deltaTime * velocidad / zancada * Mathf.PI;
                float s = Mathf.Sin(fase);
                pos += new Vector3(0f, Mathf.Abs(s) * 0.022f, 0f);
                rot = cuerpoRot0 * Quaternion.Euler(1.2f, 0f, s > 0f ? s * 2.4f : s * 1.1f);
            }
            else if (estado == Estado.Esperando || estado == Estado.EnCamara || estado == Estado.Apartado || estado == Estado.Dentro)
            {
                float ciclo = Mathf.Repeat(tEstado, 7.5f);
                // 0-6 s cargado sobre la izquierda; de 6 a 7,5 s prueba la otra pierna y vuelve.
                float cambio = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 6.5f, ciclo)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(7f, 7.5f, ciclo)));
                float lado = Mathf.Lerp(1f, -0.35f, cambio) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tEstado / 1.2f));
                pos += new Vector3(-0.045f * lado, -0.012f * Mathf.Abs(lado), 0f);
                rot = cuerpoRot0 * Quaternion.Euler(0f, 0f, 2.6f * lado);
            }
            else if (estado == Estado.Llamando)
            {
                // Se inclina hacia la hoja en cada golpe.
                float a = Mathf.Max(Pulso(tEstado - primerGolpe), Pulso(tEstado - segundoGolpe));
                rot = cuerpoRot0 * Quaternion.Euler(4.5f * a, 0f, 0f);
            }
            cuerpo.localPosition = Vector3.Lerp(cuerpo.localPosition, pos, Time.deltaTime * 8f);
            cuerpo.localRotation = Quaternion.Slerp(cuerpo.localRotation, rot, Time.deltaTime * 8f);
        }

        /// <summary>
        /// El puño se aplica aquí, después del Animator y en todos los fotogramas. Hasta el 9/12/2026 se ponía en Update y
        /// solo cuando cambiaba: las cuatro tomas de Fred.fbx traían una curva de la forma «Puno» fijada a 0 (Blender la
        /// exporta siempre que la malla tiene formas) y el Animator, que evalúa después de Update, la devolvía a 0 en
        /// cada fotograma. Fred llamaba con la mano abierta aunque la malla trajera el puño y el menú 3 lo diera por bueno.
        /// Desde esa fecha la toma «Fred_Llamar» trae además su propia curva del puño (tools/fred_exportar.py), por si
        /// algún día se reproduce sin este componente; mientras esté, manda lo que se pone aquí.
        /// </summary>
        void LateUpdate()
        {
            if (formaPuno < 0 || piel == null) return;
            piel.SetBlendShapeWeight(formaPuno, puno * 100f);
        }

        /// <summary>
        /// Lo que tiene puesto de verdad la malla en la forma del puño, de 0 a 1 (no lo que este componente quiere poner).
        /// Para la prueba de Play: si algo lo pisa después de LateUpdate, aquí se ve.
        /// </summary>
        public float PunoEnLaMalla { get { return formaPuno >= 0 && piel != null ? piel.GetBlendShapeWeight(formaPuno) / 100f : 0f; } }

        static float Pulso(float t) { return Mathf.Clamp01(1f - Mathf.Abs(t + 0.08f) / 0.16f); }
    }
}
