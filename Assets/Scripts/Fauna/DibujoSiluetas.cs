using TheFog.Vistas;
using UnityEngine;

namespace TheFog.Fauna
{
    /// <summary>
    /// Hilo fauna (FAUNA.md, apartado 4): las sombras de los animales, dibujadas por código. Siluetas planas, negras, sin
    /// detalle, de perfil (mirando a la derecha), con el contorno deshecho por la niebla: el borde se difumina y se come
    /// a trozos con ruido. Cada animal tiene 2–4 posturas que se alternan como una sombra chinesca. Solo se ven de lejos
    /// (más de 25 m) y dentro de la niebla: es la única excepción a «todo es un modelo 3D», pedida por Josemi.
    ///
    /// Todos los lienzos miden Ancho × Alto. El animal ocupa de y = Arriba (orejas, cabeza) a y = Pies (pezuñas): su alto en
    /// metros es FraccionAlto del lienzo. No usa nada de Unity salvo Color y Mathf (y Lienzo, del hilo vistas 2).
    /// </summary>
    public static class DibujoSiluetas
    {
        public const int Ancho = 128, Alto = 96;
        public const float Arriba = 10f, Pies = 90f;
        /// <summary>Parte del alto del lienzo que ocupa el animal (de la cabeza a las patas).</summary>
        public const float FraccionAlto = (Pies - Arriba) / Alto;
        /// <summary>Parte del alto del lienzo que queda por debajo de las patas (para apoyar la sombra en el suelo).</summary>
        public const float FraccionBajoPies = (Alto - Pies) / Alto;

        /// <summary>Casi negro, un punto verdoso (la paleta del juego); la niebla del shader y la de VidaDelLugar hacen el resto.</summary>
        public static readonly Color Sombra = new Color(0.035f, 0.04f, 0.035f, 1f);

        /// <summary>Cuántas posturas tiene cada animal.</summary>
        public static int Posturas(string animal)
        {
            switch (animal)
            {
                case "corzo": case "jabali": case "lobo": return 4;
                case "zorro": case "buho": case "cuervos": return 2;
                default: return 1;
            }
        }

        /// <summary>El lienzo de un animal en una postura (y la semilla del borde deshecho).</summary>
        public static Lienzo Dibujar(string animal, int postura, int semilla = 11)
        {
            var l = new Lienzo(Ancho, Alto);
            postura = Mathf.Clamp(postura, 0, Mathf.Max(0, Posturas(animal) - 1));
            switch (animal)
            {
                case "corzo": Corzo(l, postura); break;
                case "jabali": Jabali(l, postura); break;
                case "zorro": Zorro(l, postura); break;
                case "lobo": Lobo(l, postura); break;
                case "buho": Buho(l, postura); break;
                case "cuervos": Cuervo(l, postura); break;
                default: l.Elipse(64, 60, 20, 25, Sombra); break;
            }
            Deshacer(l, semilla + postura * 31 + animal.Length * 7);
            return l;
        }

        // ------------------------------------------------------------ el borde comido por la niebla

        /// <summary>Difumina el contorno y lo come a trozos con ruido: la sombra nunca tiene un borde limpio.</summary>
        static void Deshacer(Lienzo l, int semilla)
        {
            l.Desenfocar(2);
            for (int y = 0; y < l.h; y++)
                for (int x = 0; x < l.w; x++)
                {
                    Color c = l.Leer(x, y);
                    if (c.a <= 0.001f) continue;
                    // El borde (alfa intermedio) se deshace más que el centro; abajo (las patas, el suelo), más todavía:
                    // la niebla se pega al suelo y se come las pezuñas.
                    float n = Lienzo.Fractal(x * 0.16f, y * 0.16f, semilla, 3);
                    float n2 = Lienzo.Fractal(x * 0.05f, y * 0.05f, semilla + 77, 2);
                    float borde = 1f - Mathf.Abs(c.a * 2f - 1f);
                    float abajo = Mathf.Clamp01((y - Pies + 14f) / 14f);
                    float a = c.a * (1f - (borde * 0.9f + abajo * 0.55f) * (1f - n)) * (0.82f + n2 * 0.18f);
                    a = Mathf.Clamp01((a - 0.16f) / 0.7f);
                    l.Escribir(x, y, new Color(Sombra.r, Sombra.g, Sombra.b, a * a * (3f - 2f * a)));
                }
            l.Desenfocar(1);
        }

        static void Pata(Lienzo l, float x0, float y0, float x1, float y1, float g)
        {
            l.Linea(x0, y0, x1, y1, Sombra, 1f, g);
        }

        /// <summary>Una pata con rodilla: muslo y caña (el corzo, el lobo).</summary>
        static void PataDoble(Lienzo l, float x0, float y0, float xr, float yr, float x1, float y1, float g0, float g1)
        {
            l.Linea(x0, y0, xr, yr, Sombra, 1f, g0);
            l.Linea(xr, yr, x1, y1, Sombra, 1f, g1);
        }

        /// <summary>Un triángulo lleno (orejas, penachos). El desenfoque de Deshacer le quita el filo.</summary>
        static void Tri(Lienzo l, float ax, float ay, float bx, float by, float cx, float cy)
        {
            int x0 = Mathf.FloorToInt(Mathf.Min(ax, Mathf.Min(bx, cx))), x1 = Mathf.CeilToInt(Mathf.Max(ax, Mathf.Max(bx, cx)));
            int y0 = Mathf.FloorToInt(Mathf.Min(ay, Mathf.Min(by, cy))), y1 = Mathf.CeilToInt(Mathf.Max(ay, Mathf.Max(by, cy)));
            float area = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
            if (Mathf.Abs(area) < 0.01f) return;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float w0 = ((bx - px) * (cy - py) - (by - py) * (cx - px)) / area;
                    float w1 = ((cx - px) * (ay - py) - (cy - py) * (ax - px)) / area;
                    float w2 = 1f - w0 - w1;
                    if (w0 >= 0f && w1 >= 0f && w2 >= 0f) l.Poner(x, y, Sombra, 1f);
                }
        }

        /// <summary>Una oreja en punta que nace en (x, y) y acaba en (xp, yp), de ancho «a» en la base.</summary>
        static void Oreja(Lienzo l, float x, float y, float xp, float yp, float a)
        {
            float dx = xp - x, dy = yp - y, lg = Mathf.Max(0.01f, Mathf.Sqrt(dx * dx + dy * dy));
            float nx = -dy / lg * a * 0.5f, ny = dx / lg * a * 0.5f;
            Tri(l, x + nx, y + ny, x - nx, y - ny, xp, yp);
            l.Elipse(x + dx * 0.35f, y + dy * 0.35f, a * 0.42f, a * 0.42f, Sombra);
        }

        // ------------------------------------------------------------ corzo: andar A, andar B, alerta (mira), salto

        static void Corzo(Lienzo l, int p)
        {
            if (p == 3)
            {
                // Salto: el cuerpo estirado hacia arriba, las manos recogidas bajo el pecho, las patas de atrás empujando.
                l.Elipse(62, 46, 28, 11, Sombra);
                l.Elipse(82, 42, 10, 10, Sombra);
                l.Linea(86, 38, 95, 25, Sombra, 1f, 10f);
                l.Elipse(100, 23, 8.5f, 6f, Sombra);
                l.Linea(103, 25, 111, 27, Sombra, 1f, 5f);
                Oreja(l, 96, 19, 92, 10, 5f);
                Oreja(l, 99, 18, 100, 9, 5f);
                PataDoble(l, 82, 50, 92, 54, 86, 62, 5f, 3f);
                PataDoble(l, 78, 52, 88, 58, 82, 66, 5f, 3f);
                PataDoble(l, 42, 50, 32, 62, 20, 72, 7f, 3f);
                PataDoble(l, 47, 52, 38, 66, 25, 77, 7f, 3f);
                return;
            }
            bool alerta = p == 2;
            l.Elipse(58, 52, 27, 13.5f, Sombra);                    // cuerpo, recogido
            l.Elipse(78, 49, 11, 13f, Sombra);                      // pecho
            l.Elipse(38, 50, 9, 12f, Sombra);                       // la grupa, más alta que la cruz
            if (alerta)
            {
                // Cuello recto y la cabeza vuelta hacia quien mira: las dos orejas abiertas, el hocico de frente, corto.
                l.Linea(82, 46, 87, 26, Sombra, 1f, 11f);
                l.Elipse(88, 22, 7f, 7.5f, Sombra);
                l.Elipse(88, 28, 4f, 3.5f, Sombra);
                Oreja(l, 84, 17, 74, 9, 7f);
                Oreja(l, 92, 17, 102, 9, 7f);
            }
            else
            {
                l.Linea(82, 46, 93, 30, Sombra, 1f, 10.5f);
                l.Elipse(98, 28, 9, 6.5f, Sombra);
                l.Linea(100, 30, 110, 33, Sombra, 1f, 5.5f);
                Oreja(l, 94, 23, 88, 12, 7f);
                Oreja(l, 97, 23, 99, 11, 7f);
            }
            float s = p == 0 ? 1f : p == 1 ? -1f : 0f;               // paso: patas abiertas, cruzadas o rectas
            PataDoble(l, 79, 58, 80 + 3 * s, 74, 81 + 7 * s, Pies, 5.5f, 3f);
            PataDoble(l, 74, 58, 74 - 3 * s, 74, 73 - 6 * s, Pies, 5.5f, 3f);
            PataDoble(l, 39, 58, 35 - 3 * s, 73, 38 - 6 * s, Pies, 8f, 3f);
            PataDoble(l, 45, 58, 46 + 3 * s, 73, 47 + 7 * s, Pies, 8f, 3f);
        }

        // ------------------------------------------------------------ jabalí: hoza A, hoza B, trote A, trote B

        static void Jabali(Lienzo l, int p)
        {
            // Hilo coordinación: rehecho. El jabalí es una cuña: todo el peso delante (la joroba de los hombros, alta,
            // con la crin de punta), la grupa baja y estrecha, la cabeza grande y triangular que sale de los hombros sin
            // cuello, el hocico corto y romo, las orejas pequeñas y las patas cortas y finas. Hozando, la cabeza baja
            // entera hacia la tierra, pero sigue siendo corta: nunca un morro largo.
            bool hoza = p <= 1;
            float sube = p == 3 ? -1.5f : 0f;
            l.Elipse(54, 63 + sube, 29, 14f, Sombra);                // el tronco, como un barril
            l.Elipse(73, 57 + sube, 17, 19f, Sombra);                // los hombros: lo más alto y lo más ancho
            l.Elipse(78, 67 + sube, 12, 11f, Sombra);                // el pecho, hondo
            l.Elipse(31, 63 + sube, 12, 12f, Sombra);                // la grupa, más baja que la cruz
            for (int i = 0; i < 8; i++)                              // la crin, de punta sobre la cruz
                l.Linea(61 + i * 3f, 41 + sube + i * 0.4f, 60 + i * 3f, 35 + sube + i * 0.2f, Sombra, 1f, 2.2f);
            if (hoza)
            {
                float m = p == 0 ? 0f : 2f;                          // la cabeza va y viene contra la tierra
                Tri(l, 80, 46, 82, 76, 97 + m, 86);                  // la cabeza, de frente abajo
                Tri(l, 80, 46, 97 + m, 86, 101 + m, 79);
                l.Elipse(99 + m, 83, 4.5f, 4f, Sombra);               // el hocico, romo, casi en el suelo
                Oreja(l, 83, 49, 81, 40, 5.5f);
            }
            else
            {
                Tri(l, 82, 44 + sube, 85, 75 + sube, 106, 75 + sube); // la cabeza: cuña corta que sale de los hombros
                Tri(l, 82, 44 + sube, 106, 75 + sube, 106, 65 + sube);
                l.Elipse(106, 70 + sube, 3f, 5f, Sombra);             // el disco del hocico
                Oreja(l, 86, 47 + sube, 83, 38 + sube, 5.5f);
            }
            l.Linea(20, 58 + sube, 17, 68 + sube, Sombra, 1f, 1.8f); // el rabo, fino y colgando
            l.Elipse(17, 69 + sube, 1.6f, 2.4f, Sombra);              // el pincel del rabo
            float s = p == 2 ? 1f : p == 3 ? -1f : 0.15f;            // patas cortas y recias: va cerca del suelo
            Pata(l, 80, 74, 82 + 4 * s, Pies, 7f);
            Pata(l, 73, 74, 71 - 4 * s, Pies, 7f);
            Pata(l, 34, 72, 32 - 4 * s, Pies, 7f);
            Pata(l, 41, 72, 43 + 4 * s, Pies, 7f);
        }

        // ------------------------------------------------------------ zorro: carrera A, carrera B (bajo, rápido)

        static void Zorro(Lienzo l, int p)
        {
            float s = p == 0 ? 1f : -1f;
            l.Elipse(60, 65, 27, 10f, Sombra);
            l.Linea(82, 62, 91, 55, Sombra, 1f, 9f);
            l.Elipse(95, 53, 9, 7, Sombra);
            Tri(l, 98, 50, 98, 58, 112, 57);                         // el hocico, fino
            Oreja(l, 91, 48, 89, 39, 6f);
            Oreja(l, 96, 48, 98, 39, 6f);
            // La cola, tan larga como el cuerpo, gruesa, casi tocando el suelo.
            l.Linea(36, 63, 14, 71 + 2 * s, Sombra, 1f, 10f);
            l.Elipse(15, 72 + 2 * s, 8, 5f, Sombra);
            Pata(l, 80, 70, 86 + 7 * s, Pies, 3.5f);
            Pata(l, 76, 70, 72 - 7 * s, Pies, 3.5f);
            Pata(l, 42, 70, 36 - 7 * s, Pies, 4f);
            Pata(l, 47, 70, 52 + 7 * s, Pies, 4f);
        }

        // ------------------------------------------------------------ lobo: mira (de frente), mira (de perfil), anda A, anda B

        static void Lobo(Lienzo l, int p)
        {
            l.Elipse(58, 47, 30, 13, Sombra);
            l.Elipse(80, 46, 13, 15, Sombra);                       // el pecho hondo
            l.Elipse(84, 38, 10, 9, Sombra);                        // el pelo del cuello
            if (p == 0)
            {
                // La cabeza vuelta hacia Daniel: ancha, las orejas arriba, quieta.
                l.Linea(84, 42, 91, 28, Sombra, 1f, 13f);
                l.Elipse(93, 24, 10, 8.5f, Sombra);
                l.Elipse(93, 31, 4.5f, 4f, Sombra);
                Oreja(l, 88, 18, 84, 9, 7f);
                Oreja(l, 98, 18, 102, 9, 7f);
            }
            else
            {
                l.Linea(84, 42, 96, 30, Sombra, 1f, 13f);
                l.Elipse(101, 29, 10, 7.5f, Sombra);
                Tri(l, 104, 26, 104, 35, 119, 35);
                Oreja(l, 97, 24, 95, 14, 7f);
                Oreja(l, 101, 24, 103, 14, 7f);
            }
            l.Linea(31, 44, 22, 68, Sombra, 1f, 8f);                // la cola, colgando, espesa
            l.Elipse(22, 66, 4.5f, 6f, Sombra);
            float s = p == 2 ? 1f : p == 3 ? -1f : 0f;
            PataDoble(l, 82, 56, 83 + 3 * s, 72, 84 + 7 * s, Pies, 6.5f, 4f);
            PataDoble(l, 76, 56, 76 - 3 * s, 72, 75 - 6 * s, Pies, 6.5f, 4f);
            PataDoble(l, 38, 54, 34 - 3 * s, 70, 37 - 6 * s, Pies, 9f, 4f);
            PataDoble(l, 45, 54, 47 + 3 * s, 70, 47 + 7 * s, Pies, 9f, 4f);
        }

        // ------------------------------------------------------------ búho: de frente, cabeza girada

        static void Buho(Lienzo l, int p)
        {
            float g = p == 1 ? 4f : 0f;
            l.Elipse(64, 62, 18, 25, Sombra);                       // el cuerpo
            l.Elipse(64, 46, 16, 14, Sombra);                       // los hombros, sin cuello
            l.Elipse(64 + g, 33, 15, 12.5f, Sombra);                // la cabeza, ancha, hundida en el cuerpo
            Oreja(l, 55 + g * 1.3f, 26, 52 + g * 1.5f, 15, 6f);     // los penachos
            Oreja(l, 73 + g * 0.6f, 26, 77 + g * 0.4f, 15, 6f);
            Tri(l, 52, 80, 76, 80, 64, 88);                          // la cola corta
            l.Linea(58, 84, 57, Pies, Sombra, 1f, 3f);              // las garras sobre el poste o la rama
            l.Linea(70, 84, 71, Pies, Sombra, 1f, 3f);
        }

        // ------------------------------------------------------------ cuervo: alas arriba, alas abajo

        static void Cuervo(Lienzo l, int p)
        {
            l.Elipse(64, 52, 15, 5.5f, Sombra);
            l.Elipse(80, 49, 4.5f, 4f, Sombra);
            Tri(l, 83, 47, 83, 51, 92, 50);                          // el pico
            Tri(l, 52, 50, 52, 54, 36, 58);                          // la cola en cuña
            Tri(l, 52, 50, 40, 50, 36, 58);
            if (p == 0)
            {
                Tri(l, 54, 50, 70, 50, 42, 18); Tri(l, 46, 26, 40, 16, 24, 12); l.Linea(56, 46, 42, 20, Sombra, 1f, 6f);
                Tri(l, 58, 50, 74, 50, 82, 20); Tri(l, 76, 26, 82, 16, 98, 12); l.Linea(70, 46, 82, 22, Sombra, 1f, 6f);
            }
            else
            {
                Tri(l, 54, 54, 70, 54, 44, 76); Tri(l, 48, 70, 42, 78, 30, 88); l.Linea(58, 56, 44, 74, Sombra, 1f, 6f);
                Tri(l, 58, 54, 74, 54, 82, 74); Tri(l, 78, 70, 84, 78, 98, 86); l.Linea(70, 56, 82, 72, Sombra, 1f, 6f);
            }
        }
    }
}
