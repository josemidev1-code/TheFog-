using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Puerta que gira sobre su bisagra, siempre alrededor de la vertical del mundo (aunque la bisagra o la hoja vengan
    /// giradas de Blender). Va en el objeto bisagra (padre de la hoja, que lleva el collider).
    /// Mirándola de cerca, E la abre o la cierra. Con «bloqueada» no se mueve: avisa al director (BosqueJuego.PuertaBloqueada),
    /// que decide qué pasa (Daniel se ha encerrado a esperar; alguien llama).
    ///
    /// La hoja no atraviesa a Daniel: si lo encuentra en su arco lo aparta, y si no puede apartarlo (una pared) se queda
    /// donde está hasta que él se mueve.
    /// Suena en tres momentos distintos y desde el centro de la hoja: el pestillo al empezar a abrir, la madera al encajar
    /// en el marco cuando termina de cerrarse, y el portazo si se cierra de golpe (CerrarDeGolpe).
    /// </summary>
    public class PuertaAbatible : Interactuable
    {
        public float anguloAbierta = 90f;
        [Tooltip("Lo que tarda en abrirse o cerrarse a mano.")]
        public float segundos = 0.9f;
        [Tooltip("Lo que tarda en cerrarse de golpe (la que se cierra sola).")]
        public float segundosPortazo = 0.32f;
        public bool abierta;
        public bool bloqueada;

        /// <summary>0 = cerrada, 1 = abierta del todo.</summary>
        public float Apertura { get { return t; } }
        public bool EnMovimiento { get { return !Mathf.Approximately(t, abierta ? 1f : 0f); } }

        /// <summary>Centro de la hoja, en el mundo: de ahí sale su sonido.</summary>
        public Vector3 CentroHoja
        {
            get
            {
                Medir();
                return transform.position + Quaternion.AngleAxis(Angulo(t), Vector3.up) * centroCerrada;
            }
        }

        Quaternion cerrada;
        Vector3 ejeLocal = Vector3.up;          // la vertical del mundo vista desde el padre de la bisagra
        float t;
        bool deGolpe, medida;
        BosqueJuego juego;
        CharacterController quien;              // Daniel

        // La hoja con la puerta cerrada, respecto a la bisagra y en ejes del mundo.
        Vector3 haciaCanto = Vector3.forward;   // de la bisagra al canto libre (horizontal, unitario)
        Vector3 centroCerrada;                  // centro de la hoja
        float ancho = 0.95f, alto = 2.1f, grosor = 0.07f, desvio;   // desvío: de la bisagra al eje de la hoja, a lo ancho del grosor
        Vector3 normal = Vector3.right;         // dirección del grosor (horizontal, unitaria)

        public override string Rotulo => abierta ? "cerrar" : "abrir";

        void Awake()
        {
            cerrada = transform.localRotation;
            ejeLocal = transform.parent != null ? transform.parent.InverseTransformDirection(Vector3.up) : Vector3.up;
            t = abierta ? 1f : 0f;
            // La hoja se mueve: con un cuerpo cinemático la física no la trata como un collider fijo que cambia de sitio.
            if (GetComponent<Rigidbody>() == null)
            {
                var rb = gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true; rb.useGravity = false;
            }
            if (!abierta) Medir();
        }

        /// <summary>Toma las medidas de la hoja. Solo valen tomadas con la puerta cerrada.</summary>
        void Medir()
        {
            if (medida) return;
            if (t > 0.001f) return;             // abierta: se espera a que cierre (mientras, valen las medidas por defecto)
            medida = true;
            var caja = GetComponentInChildren<BoxCollider>();
            if (caja == null) return;
            Transform h = caja.transform;
            Vector3 centro = h.TransformPoint(caja.center);
            // Tres ejes de la caja en el mundo: el más vertical es el alto; de los otros dos, el mayor es el ancho.
            var dir = new Vector3[3]; var tam = new float[3];
            int iAlto = 0; float masVertical = -1f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 eje = i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
                Vector3 v = h.TransformVector(eje * caja.size[i]);
                tam[i] = v.magnitude; dir[i] = tam[i] > 0.0001f ? v / tam[i] : eje;
                float vert = Mathf.Abs(Vector3.Dot(dir[i], Vector3.up));
                if (vert > masVertical) { masVertical = vert; iAlto = i; }
            }
            int a = (iAlto + 1) % 3, b = (iAlto + 2) % 3;
            int iAncho = tam[a] >= tam[b] ? a : b, iGrosor = iAncho == a ? b : a;
            alto = tam[iAlto]; ancho = tam[iAncho]; grosor = tam[iGrosor];
            Vector3 alCentro = Vector3.ProjectOnPlane(centro - transform.position, Vector3.up);
            Vector3 dAncho = Vector3.ProjectOnPlane(dir[iAncho], Vector3.up).normalized;
            if (Vector3.Dot(dAncho, alCentro) < 0f) dAncho = -dAncho;
            haciaCanto = dAncho;
            normal = Vector3.ProjectOnPlane(dir[iGrosor], Vector3.up).normalized;
            desvio = Vector3.Dot(alCentro, normal);
            centroCerrada = centro - transform.position;
        }

        public override void Usar(BosqueJuego j)
        {
            if (j != null) juego = j;
            if (bloqueada) { if (j != null) j.PuertaBloqueada(this); return; }
            if (abierta) Cerrar(); else Abrir();
        }

        /// <summary>Abre a mano: suena el pestillo.</summary>
        public void Abrir()
        {
            if (abierta) return;
            abierta = true; deGolpe = false;
            Sonar(BosqueJuego.Sonido.PuertaAbrir, 0.55f);
        }

        /// <summary>Cierra a mano; la madera suena cuando la hoja encaja, no antes.</summary>
        public void Cerrar()
        {
            if (!abierta) return;
            abierta = false; deGolpe = false;
        }

        /// <summary>La deja abierta o cerrada en el acto, sin movimiento ni sonido (un corte de escena).</summary>
        public void Poner(bool abrir)
        {
            abierta = abrir; deGolpe = false;
            t = abrir ? 1f : 0f;
            transform.localRotation = Quaternion.AngleAxis(Angulo(t), ejeLocal) * cerrada;
            if (!abrir) Medir();
        }

        /// <summary>Se cierra sola y de golpe: portazo al encajar.</summary>
        public void CerrarDeGolpe()
        {
            if (!abierta && t <= 0f) return;
            abierta = false; deGolpe = true;
        }

        float Angulo(float tt)
        {
            // A mano, arranque y llegada suaves; de golpe, acelera hasta el marco.
            return anguloAbierta * (deGolpe ? 1f - (1f - tt) * (1f - tt) : Mathf.SmoothStep(0f, 1f, tt));
        }

        void Update()
        {
            float destino = abierta ? 1f : 0f;
            if (t == destino) return;
            float dura = Mathf.Max(0.05f, deGolpe ? segundosPortazo : segundos);
            float siguiente = Mathf.MoveTowards(t, destino, Time.deltaTime / dura);
            if (!deGolpe && !DejaPaso(siguiente)) return;       // Daniel en el arco y sin sitio para apartarlo
            t = siguiente;
            transform.localRotation = Quaternion.AngleAxis(Angulo(t), ejeLocal) * cerrada;
            if (t == 0f)
            {
                Medir();
                Sonar(deGolpe ? BosqueJuego.Sonido.Portazo : BosqueJuego.Sonido.PuertaCerrar, deGolpe ? 0.9f : 0.6f);
                deGolpe = false;
            }
        }

        /// <summary>
        /// ¿Puede la hoja avanzar hasta «tt» sin pisar a Daniel? Si lo toca, lo aparta lo justo; devuelve false cuando,
        /// aun así, sigue en medio. En planta: la hoja es un segmento que sale de la bisagra y Daniel un círculo.
        /// </summary>
        bool DejaPaso(float tt)
        {
            if (quien == null)
            {
                if (juego == null) juego = Object.FindAnyObjectByType<BosqueJuego>();
                if (juego != null) quien = juego.GetComponent<CharacterController>();
                if (quien == null) return true;
            }
            if (!quien.enabled || !quien.gameObject.activeInHierarchy) return true;
            Medir();
            Vector3 c = quien.transform.TransformPoint(quien.center);
            float pie = transform.position.y;
            if (c.y < pie - quien.height * 0.5f - 0.2f || c.y > pie + alto + quien.height * 0.5f + 0.2f) return true;   // en otro piso

            Quaternion giro = Quaternion.AngleAxis(Angulo(tt), Vector3.up);
            Vector3 a3 = transform.position + giro * (normal * desvio), b3 = a3 + giro * (haciaCanto * ancho);
            Vector2 a = new Vector2(a3.x, a3.z), b = new Vector2(b3.x, b3.z);
            float hueco = quien.radius + grosor * 0.5f + 0.02f;
            for (int intento = 0; intento < 2; intento++)
            {
                Vector2 p = new Vector2(c.x, c.z);
                float u = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / Mathf.Max(0.0001f, (b - a).sqrMagnitude));
                Vector2 cerca = a + (b - a) * u, aparta = p - cerca;
                float dist = aparta.magnitude;
                if (dist >= hueco) return true;
                if (intento == 1) return false;
                // Lo empuja hacia el lado de la hoja en el que ya está (si está justo en su eje, de canto).
                Vector3 hacia = dist > 0.005f ? new Vector3(aparta.x, 0f, aparta.y) / dist : giro * normal;
                quien.Move(hacia * (hueco - dist + 0.01f));
                c = quien.transform.TransformPoint(quien.center);
            }
            return false;
        }

        void Sonar(BosqueJuego.Sonido s, float volumen)
        {
            if (juego == null) juego = Object.FindAnyObjectByType<BosqueJuego>();
            if (juego != null) juego.Sonar(s, CentroHoja, volumen);
        }
    }
}
