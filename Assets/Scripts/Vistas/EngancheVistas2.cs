using System.Collections;
using System.Collections.Generic;
using TheFog.Dialogo;
using TheFog.Vistas;
using UnityEngine;

namespace TheFog.Entorno
{
    /// <summary>
    /// Hilo vistas 2: lo que cambia en el bosque para que las vistas funcionen siempre, también en el prólogo, y con
    /// imágenes de verdad hechas por el propio juego (VISTAS_E_INTERFAZ.md, apartado 2). Parte de BosqueJuego (clase
    /// parcial), como EngancheVistas.cs.
    ///
    /// · Prólogo (la noche del miércoles 11): la tele, la ventana y el calendario abren la vista. La tele sigue contando lo
    ///   que el prólogo necesita: el informativo de la explosión de la mina (BosqueGuion.Noticia) suena y se subtitula
    ///   dentro de la vista, con sus rótulos, y la pantalla pasa a nieve al acabar; en el apagón, la tele apagada devuelve la
    ///   cocina. Los textos de Daniel son los de BosqueGuion (VentanaNoche, VentanaApagon, TeleMuerta…), los de siempre.
    ///   La ventana sigue contando como comprobación del apagón.
    /// · Imágenes: si existe la imagen pintada (Resources/Retratos/ventana_*, tele_*, calendario, bidon_*), se usa; si no,
    ///   la ventana es una foto real del exterior desde la ventana con las capas del guion pintadas encima; el calendario,
    ///   la hoja pintada por código; la tele, sus programas pintados o una foto de la escena tratada como imagen de tele;
    ///   el bidón, su boca con la gasolina a la altura real.
    /// </summary>
    public partial class BosqueJuego
    {
        Interactuable calendarioModelo;
        bool calendarioBuscado;

        /// <summary>El calendario que ya cuelga en la cabaña (Prop_calendar, con su Examinable «Calendario»).</summary>
        Interactuable CalendarioModelo()
        {
            if (calendarioBuscado) return calendarioModelo;
            calendarioBuscado = true;
            foreach (var ex in UnityEngine.Object.FindObjectsByType<Examinable>(FindObjectsInactive.Exclude))
                if (ex != null && ex.titulo == "Calendario") { calendarioModelo = ex; break; }
            return calendarioModelo;
        }

        bool EsCalendario(Interactuable i)
        {
            return i != null && ((calendarioPunto != null && i == calendarioPunto) || i == CalendarioModelo());
        }

        // ------------------------------------------------------------ Prólogo

        /// <summary>E sobre un objeto en el prólogo. true = lo atiende la vista (las mismas guardas que Accion).</summary>
        bool UsarVistasPrologo(Interactuable i)
        {
            if (i == null || fase == Fase.Dias || fase == Fase.Fin || bloqueado || conversando || (llamando && !llamadaHecha)) return false;
            if (VistaFog.Abierta || TransicionNegro.EnCurso) return true;
            if (i == tele && CargadorVistas.Tele != null) { Seguro(TelePrologo); return true; }
            if (i == ventana && CargadorVistas.Ventana != null) { Seguro(VentanaPrologo); return true; }
            if (EsCalendario(i) && CargadorVistas.Calendario != null)
            {
                var ex = i as Examinable;
                Seguro(() => CalendarioVista(true, ex != null ? ex.texto : null));
                return true;
            }
            return false;
        }

        /// <summary>Abre una vista del prólogo: Daniel quieto mientras mira; se cierra sola si se duerme o se va a negro.</summary>
        void AbrirVistaPrologo(PeticionVista p, System.Func<bool> ademas = null)
        {
            bloqueado = true;
            QuitarAvisoVistas();
            p.seguir = () => !durmiendo && ui.negro < 0.5f && (ademas == null || ademas());
            VistaFog.Abrir(p, null, () => { if (!durmiendo && ui.negro < 0.5f) bloqueado = false; });
        }

        void TelePrologo()
        {
            var d = CargadorVistas.Tele;
            bool tarde = fase < Fase.Durmiendo;
            bool apagon = fase == Fase.Madrugada && !hayCorriente;
            var p = new PeticionVista { titulo = d.titulo, pie = BosqueGuion.TelePieTeclas, tele = true };
            if (apagon)
            {
                // La comprobación del apagón, como antes (Comprobar), pero lo que ve Daniel sale en la vista.
                comprobaciones.Add("tele");
                sonido.SonarEn(BosqueSonido.Efecto.Boton, tele != null ? posTele : transform.position, 0.7f, 10f);
                p.linea = BosqueGuion.TeleMuerta;
                TeleApagada(p);
                AbrirVistaPrologo(p);
                return;
            }
            p.tubo = true;
            if (tarde)
            {
                // Lo que da la cadena a cada momento: el programa de antes, el informativo (o su vídeo) y la nieve.
                Texture plato = null;
                string sub = "·";
                p.imagenViva = () =>
                {
                    if (VideoHueco.Reproduciendo(video) && rtVideo != null) return rtVideo;
                    if (ui.teleCabecera == null || teleNieve) return PintorTele.Nieve(Time.unscaledTime);
                    if (sub != ui.teleSubcabecera) { sub = ui.teleSubcabecera; plato = null; }
                    // Antes del informativo, el final del concurso; luego, el plató con la mosca del programa.
                    if (plato == null) plato = ImagenPrograma(ui.teleSubcabecera == BosqueGuion.TelePrograma ? "tele_primera_noche" : "tele_primera_concurso",
                                                              ui.teleSubcabecera);
                    return plato;
                };
                p.rotuloVivo = () => ui.teleCabecera == null || teleNieve ? null : ui.telePie;
                p.subtituloVivo = () =>
                {
                    string h, t, o;
                    return ui.SubtituloAhora(out h, out t, out o) ? new SubtituloVista { hablante = h, texto = t, origen = o } : null;
                };
                AbrirVistaPrologo(p, () => hayCorriente);
                return;
            }
            // Después: la tele ha vuelto sola, con nieve.
            p.imagenViva = () => PintorTele.Nieve(Time.unscaledTime);
            p.linea = hayCorriente ? BosqueGuion.TeleVuelve : BosqueGuion.TeleMuerta;
            AbrirVistaPrologo(p);
        }

        void VentanaPrologo()
        {
            var d = CargadorVistas.Ventana;
            bool tarde = fase < Fase.Durmiendo;
            bool apagon = fase == Fase.Madrugada && !hayCorriente;
            string linea;
            if (tarde) linea = BosqueGuion.VentanaNoche;
            else if (apagon) { comprobaciones.Add("ventana"); linea = BosqueGuion.VentanaApagon; }
            else linea = BosqueGuion.VentanaLuz;
            var p = new PeticionVista { titulo = d.titulo, pie = d.pie, linea = linea, bucle = "Audio/Real/viento_interior_bucle", volumenBucle = 0.22f };
            // De madrugada ya ha bajado la niebla que anunció el informativo.
            var capas = new List<string>();
            if (!tarde) capas.Add("ventana_niebla_2");
            capas.Add("ventana_cristal_pegatina");
            string fondo = tarde ? "ventana_noche" : "ventana_madrugada";
            if (RetratosFog.Existe(fondo))
            {
                p.fondo = fondo;
                foreach (string c in capas) if (RetratosFog.Existe(c)) p.capas.Add(c);
            }
            else p.preparar = FotoVentana(p, capas, 1987);
            AbrirVistaPrologo(p);
        }

        // ------------------------------------------------------------ El calendario (prólogo y días)

        void CalendarioVista(bool prologo, string lineaPrologo)
        {
            var d = CargadorVistas.Calendario;
            var ctx = ContextoJuego.Ahora();
            if (prologo) { ctx.dia = 0; ctx.hora = "prologo"; }       // miércoles 11: lo de hoy aún no está escrito
            var p = new PeticionVista { titulo = d.titulo, pie = d.pie, golpe = "Audio/Real/papel_2", volumenGolpe = 0.25f };
            foreach (var t in CalendarioDaniel.Escribir(d, ctx))
                p.anotaciones.Add(new AnotacionVista { x = t.x, y = t.y, ancho = t.ancho, alto = t.alto, texto = t.texto, tam = t.tam,
                                                       giro = t.giro, tinta = t.tinta, tachar = t.tachar, circulo = t.circulo });
            if (RetratosFog.Existe(d.fondo)) p.fondo = d.fondo;
            else
            {
                PintorCalendario.Preparar(d.rejilla);
                p.imagen = PintorCalendario.Pared;
                p.hoja = PintorCalendario.Hoja;
                p.hojaEscala = PintorCalendario.Escala;
                p.hojaGiro = PintorCalendario.Giro;
                p.hojaDesvio = new Vector2(PintorCalendario.DesvioX, PintorCalendario.DesvioY);
                p.luz = PintorCalendario.Luz;
            }
            if (prologo)
            {
                p.linea = lineaPrologo;
                AbrirVistaPrologo(p);
                return;
            }
            p.linea = CompositorVentana.Elegir(d.lineas, ctx, "calendario:linea:" + ctx.hora, calLinea);
            if (!string.IsNullOrEmpty(p.linea)) calLinea = p.linea;
            AbrirVista(p);
        }

        // ------------------------------------------------------------ La ventana: foto real y capas

        /// <summary>Dónde se pone la cámara de la ventana: al otro lado del cristal, a la altura de los ojos, mirando al claro.</summary>
        bool CamaraVentana(out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero; rot = Quaternion.identity;
            if (casa == null || ventana == null) return false;
            Vector3 centro = ventana.transform.position;
            var col = ventana.GetComponentInChildren<Collider>();
            if (col != null) centro = col.bounds.center;
            Vector3 local = casa.InverseTransformPoint(centro);
            // La ventana está en la pared z+ de la casa (BosqueAsentamiento): hacia fuera es +z local (o −z si estuviera al revés).
            Vector3 normal = casa.TransformDirection(local.z >= 0f ? Vector3.forward : Vector3.back);
            normal.y = 0f; normal.Normalize();
            pos = casa.TransformPoint(new Vector3(local.x, 1.52f, local.z)) + normal * 0.32f;
            Vector3 dir = normal;
            var furgo = Furgoneta();
            if (furgo != null)
            {
                Vector3 a = furgo.position - pos; a.y = 0f;
                if (a.sqrMagnitude > 1f)
                {
                    // Se mira de lado, hacia la furgoneta, sin salirse de lo que deja ver el marco (45° como mucho).
                    float ang = Mathf.Clamp(Vector3.SignedAngle(normal, a.normalized, Vector3.up), -45f, 45f);
                    dir = Quaternion.Euler(0f, ang * 0.85f, 0f) * normal;
                }
            }
            rot = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(5f, 0f, 0f);
            return true;
        }

        Transform furgonetaT;
        bool furgonetaBuscada;
        Transform Furgoneta()
        {
            if (furgonetaBuscada) return furgonetaT;
            furgonetaBuscada = true;
            foreach (var ex in UnityEngine.Object.FindObjectsByType<Examinable>(FindObjectsInactive.Exclude))
                if (ex != null && ex.rotulo == "mirar la furgoneta") { furgonetaT = ex.transform; break; }
            if (furgonetaT == null)
            {
                var go = GameObject.Find("Coche");
                if (go != null) furgonetaT = go.transform;
            }
            return furgonetaT;
        }

        /// <summary>El modelo de la silueta que ya hay en la escena (la del sendero), para ponerla en el claro solo para la foto.</summary>
        Transform SiluetaModelo()
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t != null && t.name == "Silueta del sendero") return t;
            return null;
        }

        /// <summary>
        /// La foto real de la ventana, con las capas del guion encima. La figura («Alguien»), si toca, es el modelo de la
        /// silueta puesto en el límite del claro solo durante el fotograma de la foto.
        /// </summary>
        IEnumerator FotoVentana(PeticionVista p, List<string> capas, int semilla)
        {
            Vector3 pos; Quaternion rot;
            if (!CamaraVentana(out pos, out rot)) yield break;
            var e = new EscenaVentana { casa = casa, torre = torre, furgoneta = Furgoneta(), semilla = semilla };
            e.porche = casa.TransformPoint(MundoBosque.LocalPuerta + new Vector3(1.1f, -1.0f, 0f));
            Vector3 frente = rot * Vector3.forward; frente.y = 0f;
            Vector3 claro = casa.TransformDirection(Vector3.right); claro.y = 0f;
            e.haciaMonte = (frente.normalized + claro.normalized).normalized;
            GameObject copia = null;
            bool conFigura = capas.Contains("ventana_figura");
            var sil = conFigura ? SiluetaModelo() : null;
            System.Action poner = null, quitar = null;
            if (sil != null)
            {
                poner = () =>
                {
                    Vector3 lat = Vector3.Cross(Vector3.up, e.haciaMonte);
                    Vector3 sitio = FotoEscena.Suelo(e.porche + e.haciaMonte * 17f + lat * 3.5f);
                    copia = UnityEngine.Object.Instantiate(sil.gameObject);
                    copia.name = "VISTAS · silueta para la foto";
                    foreach (var c in copia.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                    foreach (var mb in copia.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
                    copia.transform.position = sitio + Vector3.up * 0.02f;
                    Vector3 mira = pos - sitio; mira.y = 0f;
                    float giro = Vector3.SignedAngle(Vector3.ProjectOnPlane(sil.forward, Vector3.up), mira, Vector3.up);
                    copia.transform.rotation = Quaternion.Euler(0f, giro, 0f) * sil.rotation;
                    copia.SetActive(true);
                    e.figuraEnEscena = true;
                };
                quitar = () => { if (copia != null) UnityEngine.Object.Destroy(copia); };
            }
            // Hilo fauna: los animales del claro, puestos solo durante el fotograma de la foto, como la figura.
            // Con el mundo de la ventana (MundoVentana), los animales salen de él: la capa de fauna no se pone.
            var fauna = CargadorVistas.MundoVentana != null ? null : GanchosVentana.Animales;
            if (fauna != null)
            {
                System.Action poner0 = poner, quitar0 = quitar;
                poner = () => { if (poner0 != null) poner0(); fauna.Poner(e, pos); };
                quitar = () => { if (quitar0 != null) quitar0(); fauna.Quitar(); };
            }
            var faltan = new List<string>();
            yield return FotoEscena.Tomar(pos, rot, 58f, 0, 16f / 9f, (l, cam) =>
            {
                if (l == null) return;
                e.cam = cam;
                if (fauna != null) fauna.Pintar(l, e, false);           // Hilo fauna: el claro levantado, bajo la niebla
                CapasVentana.Pintar(l, e, capas, faltan);
                if (fauna != null) fauna.Pintar(l, e, true);            // Hilo fauna: los ojos que devuelven la luz
                var t = l.Textura("Vistas · ventana (foto)");
                p.imagen = t; p.propias.Add(t);
            }, poner, quitar);
            if (faltan.Count > 0) Debug.Log("[Vistas] Ventana: capas que no se ven desde aquí o no se saben pintar: " + string.Join(", ", faltan.ToArray()));
        }

        // ------------------------------------------------------------ La tele: programas pintados y fotos tratadas

        Texture ImagenPrograma(string id, string cabecera)
        {
            if (RetratosFog.Existe(id)) return RetratosFog.Cargar(id);
            return PintorTele.Programa(id, cabecera);
        }

        /// <summary>Pone en la petición la imagen generada de un programa (cuando no hay imagen pintada).</summary>
        void ImagenTeleGenerada(PeticionVista p, string img, int dia)
        {
            if (PintorTele.EsNieve(img)) { p.imagenViva = () => PintorTele.Nieve(Time.unscaledTime); return; }
            if (img.StartsWith("tele_apagada")) { TeleApagada(p); return; }
            if (PintorTele.EsDeFoto(img))
            {
                bool peli = img.StartsWith("tele_segunda_pelicula");
                p.preparar = FotoTele(p, peli, dia);
                return;
            }
            var t = PintorTele.Programa(img);
            if (t != null) p.imagen = t;
            else p.imagenViva = () => PintorTele.Nieve(Time.unscaledTime);
        }

        /// <summary>La tele apagada: una foto desde la pantalla hacia la cocina, que el cristal devuelve oscura.</summary>
        void TeleApagada(PeticionVista p)
        {
            if (RetratosFog.Existe("tele_apagada")) { p.fondo = "tele_apagada"; return; }
            p.tubo = false;
            Vector3 desde = tele != null ? posTele : transform.position;
            Vector3 hacia = transform.position + Vector3.up * 1.4f;
            Vector3 dir = hacia - desde; if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            Vector3 pos = desde + dir.normalized * 0.25f;
            p.preparar = Foto(p, pos, Quaternion.LookRotation(dir.normalized, Vector3.up), 72f, l => PintorTele.Apagada(l));
        }

        /// <summary>El documental (el monte desde lo alto de la torre) y la película (el claro, la cabaña, el sendero: un plano por noche).</summary>
        IEnumerator FotoTele(PeticionVista p, bool pelicula, int dia)
        {
            Vector3 pos; Quaternion rot;
            Vector3 fuera = casa != null ? casa.TransformDirection(Vector3.right) : Vector3.forward; fuera.y = 0f; fuera.Normalize();
            Vector3 baseCasa = casa != null ? casa.position : transform.position;
            if (!pelicula)
            {
                Vector3 pie = torre != null ? torre.position : posPieTorre;
                Vector3 lejos = pie - baseCasa; lejos.y = 0f;
                if (lejos.sqrMagnitude < 1f) lejos = fuera;
                pos = pie + Vector3.up * 19f;
                rot = Quaternion.LookRotation(lejos.normalized, Vector3.up) * Quaternion.Euler(9f, 0f, 0f);
            }
            else
            {
                Vector3 porche = casa != null ? casa.TransformPoint(MundoBosque.LocalPuerta + new Vector3(1.1f, -1.0f, 0f)) : transform.position;
                switch (Mathf.Abs(dia) % 3)
                {
                    case 1:   // la primera noche: desde el porche, hacia el monte
                        pos = FotoEscena.Suelo(porche) + Vector3.up * 1.5f;
                        rot = Quaternion.LookRotation(fuera, Vector3.up);
                        break;
                    case 2:   // la segunda: desde el claro, la cabaña con su ventana encendida
                        pos = FotoEscena.Suelo(porche + fuera * 13f) + Vector3.up * 1.4f;
                        rot = Quaternion.LookRotation((baseCasa + Vector3.up * 1.6f - pos).normalized, Vector3.up);
                        break;
                    default:  // la tercera: más lejos, en el sendero, de espaldas a todo
                        pos = FotoEscena.Suelo(porche + fuera * 26f) + Vector3.up * 1.6f;
                        rot = Quaternion.LookRotation(fuera, Vector3.up);
                        break;
                }
            }
            yield return Foto(p, pos, rot, pelicula ? 52f : 46f, l => PintorTele.DeFoto(l, pelicula, 70 + dia));
        }

        IEnumerator Foto(PeticionVista p, Vector3 pos, Quaternion rot, float campo, System.Func<Lienzo, Texture2D> tratar)
        {
            yield return FotoEscena.Tomar(pos, rot, campo, 0, 16f / 9f, (l, cam) =>
            {
                if (l == null) return;
                var t = tratar(l);
                if (t != null) { p.imagen = t; p.propias.Add(t); }
            });
        }
    }
}
