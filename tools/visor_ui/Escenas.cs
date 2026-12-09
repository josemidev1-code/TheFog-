// Visor de interfaz: monta la interfaz del bosque con datos de BosqueGuion, la pone en cada situación y guarda un PNG.
//   dotnet run --project tools/visor_ui -- [carpeta de salida] [ancho] [alto] [filtro]
// Se ejecuta desde la raíz del proyecto (lee Assets/Resources y docs/capturas).
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using SkiaSharp;
using TheFog.Entorno;
using UnityEngine;

namespace TheFog.Visor
{
    public static class Escenas
    {
        static string salida = "docs/capturas/visor_ui";
        static string filtro;
        static SKBitmap lienzo;
        static SKBitmap fondoDentro, fondoFuera;
        static readonly EstadoFalso estado = new EstadoFalso();

        static int Main(string[] a)
        {
            if (a.Length > 0) salida = a[0];
            if (a.Length > 2) { Screen.width = int.Parse(a[1]); Screen.height = int.Parse(a[2]); }
            if (a.Length > 3) filtro = a[3];
            Directory.CreateDirectory(salida);
            Debug.Silencio = true;
            Font.CarpetasSistema.Add("tools/visor_ui/fuentes_sistema");
            Font.HaySistema = Environment.GetEnvironmentVariable("VISOR_SIN_FUENTES_SISTEMA") != "1";
            TheFog.Partida.ServicioPartida.Estado = estado;
            fondoDentro = Carga("docs/capturas/primera_entrega/edit_01_estancia_desde_la_puerta.png");
            fondoFuera = Carga("docs/capturas/bosque_21_tendido_noche.png");
            lienzo = new SKBitmap(new SKImageInfo(Screen.width, Screen.height, SKColorType.Rgba8888, SKAlphaType.Premul));
            Time.time = 100f; Time.unscaledTime = 100f;

            Hud(); Lecturas(); Aparatos(); Tarjetas();
            Console.WriteLine("Capturas en " + salida);
            return 0;
        }

        // ------------------------------------------------------------ Escenas

        static void Hud()
        {
            Escena("01_hud_mision_nueva", fondoDentro, ui =>
            {
                Base(ui);
                ui.Mision(BosqueGuion.MDiario[0], BosqueGuion.MDiario[1]);
                ui.aviso = BosqueGuion.RotDiario; ui.avisoEnObjeto = true; ui.avisoPunto = new Vector2(0.62f, 0.42f);
                ui.Pista(BosqueGuion.DiarioNueva, 6f);
                ui.diarioNuevo = true;
            }, 1.2f);
            Escena("02_hud_subtitulo_y_pensamiento", fondoDentro, ui =>
            {
                Base(ui);
                ui.Mision(BosqueGuion.MInformativo[0], BosqueGuion.MInformativo[1]);
                ui.Pensar(BosqueGuion.PiensaValdara, 8f);
                var l = BosqueGuion.Noticia[4];
                ui.Subtitulo(BosqueGuion.Locutor, l.texto, 8f, BosqueGuion.OrigenTele);
            }, 5f);
            Escena("03_hud_exterior_tablet", fondoFuera, ui =>
            {
                Base(ui); ui.hora = "04:31"; ui.rumbo = 268f; ui.tablet = true; ui.tabletAviso = true; ui.walkieLlama = true;
                ui.Mision(BosqueGuion.MTorre[0], BosqueGuion.MTorre[1]);
                ui.aviso = "abrir"; ui.avisoEnObjeto = false;
            }, 5f);
            Escena("04_opciones_fred", fondoDentro, ui =>
            {
                Base(ui); ui.hora = "04:52";
                ui.Mision(BosqueGuion.MPuerta[0], BosqueGuion.MPuerta[1]);
                ui.Opciones(BosqueGuion.FredOpciones, 1, BosqueGuion.FredPie);
            }, 5f);
            Escena("05_mision_hecha", fondoDentro, ui =>
            {
                Base(ui);
                ui.Mision(BosqueGuion.MDiario[0], BosqueGuion.MDiario[1]);
            }, 5f, ui => ui.Mision(BosqueGuion.MLeer[0], BosqueGuion.MLeer[1]), 0.5f);
        }

        static void Lecturas()
        {
            var entradas = new List<EntradaDiario>();
            foreach (var d in BosqueGuion.Diario) entradas.Add(new EntradaDiario(d[0], d[1]));
            Escena("10_diario_pagina1", fondoDentro, ui => { Base(ui); ui.AbrirDiario(entradas, 0, null, null); }, 2f);
            Escena("11_diario_pagina_ultima", fondoDentro, ui => { Base(ui); ui.AbrirDiario(entradas, entradas.Count - 1, null, null); }, 2f);
            estado.banderas.Add("borro_03"); estado.banderas.Add("d_marcha");
            var mas = new List<EntradaDiario>(entradas);
            mas.Add(new EntradaDiario(BosqueGuion.DiarioApagon[0], BosqueGuion.DiarioApagon[1]));
            mas.Add(new EntradaDiario("Cosas que no cuento", "Me fui en el coche de línea de las siete.\nNo me despedí.\n________\n________"));
            Escena("12_diario_apagon", fondoDentro, ui => { Base(ui); ui.AbrirDiario(mas, mas.Count - 2, null, null); }, 2f);
            Escena("13_diario_cosas_que_no_cuento", fondoDentro, ui => { Base(ui); ui.AbrirDiario(mas, mas.Count - 1, null, null); }, 2f);
            estado.banderas.Clear();

            Escena("20_mapa_tarde", fondoDentro, ui =>
            {
                Base(ui); Jugador(ui, 3f, -3f, 250f);
                ui.AbrirMapa(BosqueInterfaz.NotaMapa.Nada, false, Vector3.zero, null);
            }, 2f);
            Escena("21_mapa_madrugada_notas", fondoFuera, ui =>
            {
                Base(ui); Jugador(ui, -24f, 2f, 255f);
                var n = BosqueInterfaz.NotaMapa.SinLuz | BosqueInterfaz.NotaMapa.LucesFuncionan | BosqueInterfaz.NotaMapa.ValdaraSinLuz |
                        BosqueInterfaz.NotaMapa.Explosion | BosqueInterfaz.NotaMapa.CaminoCerrado | BosqueInterfaz.NotaMapa.Atajo;
                ui.AbrirMapa(n, true, new Vector3(-58f, 0f, 0f), null);   // la torre (MundoBosque.Torre)
                ui.Subtitulo(BosqueGuion.Relevo, BosqueGuion.WalkieRelevo[0].texto, 8f, "WALKIE · CANAL 3");
            }, 2.1f);

            Escena("30_nota", fondoDentro, ui =>
            {
                Base(ui);
                ui.AbrirNota("Carta de incorporación", "Servicio Forestal Provincial\nPuesto Forestal 03 · Monte de Valdara\n\nSe comunica a D. Daniel Ortega su incorporación como guarda forestal y vigilante del Puesto 03 con fecha 2 de noviembre de 1987.\n\nEl puesto dispone de grupo electrógeno. La torre de control no debe quedar sin corriente en ningún caso.\n\nEl relevo saliente deja las llaves y el parte en la mesa.");
            }, 2f);
        }

        static void Aparatos()
        {
            var n = BosqueGuion.WalkieCanales;
            Escena("40_walkie_tarde", fondoDentro, ui =>
            {
                Base(ui);
                ui.AbrirWalkie(new[]
                {
                    new CanalWalkie(n[0], BosqueGuion.WalkieSenal, BosqueGuion.WalkieTardePuesto),
                    new CanalWalkie(n[1], BosqueGuion.WalkieSenal, BosqueGuion.WalkieTardeValdara),
                    new CanalWalkie(n[2], BosqueGuion.WalkieSenal, BosqueGuion.WalkieTardeEmergencias),
                }, 1, null, null);
            }, 2f);
            Escena("41_walkie_madrugada_llamada", fondoFuera, ui =>
            {
                Base(ui); ui.hora = "04:40";
                ui.AbrirWalkie(new[]
                {
                    new CanalWalkie(n[0], BosqueGuion.WalkieSinSenal, BosqueGuion.WalkieMudo),
                    new CanalWalkie(n[1], BosqueGuion.WalkieSinSenal, BosqueGuion.WalkiePortadora, true),
                    new CanalWalkie(n[2], BosqueGuion.WalkieSinSenal, BosqueGuion.WalkieMudo),
                }, 1, null, null);
                ui.Subtitulo(BosqueGuion.Municipal, BosqueGuion.WalkieCabo[0].texto, 8f, "WALKIE · CANAL 5");
            }, 2.1f);

            var camara = Carga("docs/capturas/primera_entrega/21_cam03_pista_de_la_mina.png");
            var tex = new Texture2D(2, 2);
            using (var ms = new MemoryStream()) { camara.Encode(ms, SKEncodedImageFormat.Png, 100); tex.LoadImage(ms.ToArray()); }
            Escena("50_tablet_camaras", fondoFuera, ui =>
            {
                Base(ui); ui.hora = "04:44"; ui.tablet = true; ui.tabletPilas = 0.68f; ui.tabletSinVer = 2;
                ui.tabletGuia = BosqueGuion.TabletGuia; ui.tabletResalta = true;
                ui.AbrirMonitor(tex, BosqueGuion.CamarasNombres, 2);
            }, 2f);
            Escena("51_tablet_avisos", fondoFuera, ui =>
            {
                Base(ui); ui.hora = "04:46"; ui.tablet = true; ui.tabletPilas = 0.17f;
                ui.AbrirMonitor(tex, BosqueGuion.CamarasNombres, 2);
                ui.TabletPestana(1);
                ui.TabletAvisos(new List<AvisoTablet>
                {
                    new AvisoTablet("04:45", BosqueGuion.TabletMovimiento, true),
                    new AvisoTablet("04:41", BosqueGuion.TabletParteCamino, false),
                    new AvisoTablet("04:17", "Corte de corriente. Cámaras con batería.", false),
                }, 1);
            }, 2f);
            Escena("60_tele_rotulos", fondoDentro, ui =>
            {
                Base(ui);
                ui.teleCabecera = BosqueGuion.TeleCadena; ui.teleSubcabecera = BosqueGuion.TelePrograma; ui.telePie = "VALDARA";
                ui.AbrirTele(null, null);
                ui.Subtitulo(BosqueGuion.Locutor, BosqueGuion.Noticia[4].texto, 8f, BosqueGuion.OrigenTele);
            }, 2f);
        }

        static void Tarjetas()
        {
            Escena("70_tarjeta_inicio", null, ui => { Base(ui); ui.negro = 1f; ui.Tarjeta(BosqueGuion.InicioTitulo, BosqueGuion.InicioCuerpo, null); }, 2f);
            Escena("71_tarjeta_madrugada", null, ui => { Base(ui); ui.negro = 1f; ui.Tarjeta(BosqueGuion.MadrugadaTitulo, BosqueGuion.MadrugadaCuerpo, null); }, 2f);
            Escena("80_pausa", fondoDentro, ui => { Base(ui); ui.Pausa(1, 0); }, 2f);
            Escena("81_pausa_salir", fondoDentro, ui => { Base(ui); ui.Pausa(2, 0); }, 2f);
        }

        // ------------------------------------------------------------ Herramientas

        static void Base(BosqueInterfaz ui)
        {
            ui.hora = "22:31"; ui.rumbo = 300f; ui.accesos = true;
        }

        static void Jugador(BosqueInterfaz ui, float x, float z, float rumbo)
        {
            var g = new GameObject("Daniel");
            g.transform.position = new Vector3(x, 0f, z);
            g.transform.eulerAngles = new Vector3(0f, rumbo, 0f);
            ui.jugador = g.transform;
        }

        static SKBitmap Carga(string ruta)
        {
            if (!File.Exists(ruta)) return null;
            return SKBitmap.Decode(ruta);
        }

        static void Llama(object o, string metodo)
        {
            var m = o.GetType().GetMethod(metodo, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (m != null) m.Invoke(o, null);
        }

        /// <summary>Crea una interfaz nueva, la prepara, deja pasar «espera» segundos (y, si se pide, un segundo paso) y guarda la pantalla.</summary>
        static void Escena(string nombre, SKBitmap fondo, Action<BosqueInterfaz> preparar, float espera, Action<BosqueInterfaz> despues = null, float espera2 = 0f)
        {
            if (filtro != null && nombre.IndexOf(filtro, StringComparison.OrdinalIgnoreCase) < 0) return;
            try
            {
                var anfitrion = new GameObject("Daniel");
                var ui = BosqueInterfaz.Crear(anfitrion);
                preparar(ui);
                Pasa(ui, espera);
                if (despues != null) { despues(ui); Pasa(ui, espera2); }

                using (var c = new SKCanvas(lienzo))
                {
                    c.Clear(SKColors.Black);
                    if (fondo != null)
                        using (var p = new SKPaint { FilterQuality = SKFilterQuality.Medium })
                            c.DrawBitmap(fondo, new SKRect(0, 0, Screen.width, Screen.height), p);
                    GUI.Lienzo = c;
                    GUI.matrix = Matrix4x4.identity; GUI.color = Color.white;
                    Event.current.type = EventType.Repaint;
                    Llama(ui, "OnGUI");
                    GUI.Lienzo = null;
                }
                string ruta = Path.Combine(salida, nombre + ".png");
                using (var f = File.Create(ruta)) lienzo.Encode(f, SKEncodedImageFormat.Png, 90);
                Llama(ui, "OnDestroy");
                Console.WriteLine("  " + nombre);
            }
            catch (Exception ex)
            {
                Console.WriteLine("  FALLO en " + nombre + ": " + (ex.InnerException ?? ex));
            }
        }

        static void Pasa(BosqueInterfaz ui, float segundos)
        {
            int pasos = Mathf.Max(1, Mathf.RoundToInt(segundos / 0.1f));
            for (int i = 0; i < pasos; i++) { Time.Avanza(segundos / pasos); Llama(ui, "Update"); }
        }
    }
}
