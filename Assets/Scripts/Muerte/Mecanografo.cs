namespace TheFog.Muerte
{
    /// <summary>
    /// Ritmo del texto que se escribe letra a letra (pantalla de muerte). Lógica pura, sin UnityEngine.
    /// Cada letra tiene su instante de aparición; tras un punto, «…», «?» o «!» hay una pausa larga y tras una coma, punto
    /// y coma, dos puntos o salto de línea, una corta. Así la última frase (la espina) llega después de un silencio.
    /// </summary>
    public sealed class Mecanografo
    {
        readonly string texto;
        readonly float[] instantes;   // instantes[i] = segundo en que aparece la letra i

        public string Texto => texto;
        public int Longitud => texto.Length;
        /// <summary>Segundo en que aparece la última letra.</summary>
        public float Duracion => instantes.Length == 0 ? 0f : instantes[instantes.Length - 1];

        public Mecanografo(string texto, float letrasPorSegundo, float pausaPunto, float pausaComa)
        {
            this.texto = texto ?? "";
            if (letrasPorSegundo <= 0f) letrasPorSegundo = 24f;
            float paso = 1f / letrasPorSegundo, t = 0f;
            instantes = new float[this.texto.Length];
            for (int i = 0; i < this.texto.Length; i++)
            {
                if (i > 0)
                {
                    t += paso;
                    char a = this.texto[i - 1];
                    // La pausa va tras el signo, y solo si después viene un espacio o un salto (no en «4.17» ni en «…»«…»).
                    bool corte = this.texto[i] == ' ' || this.texto[i] == '\n';
                    if (corte && (a == '.' || a == '…' || a == '?' || a == '!')) t += pausaPunto;
                    else if (corte && (a == ',' || a == ';' || a == ':')) t += pausaComa;
                    else if (a == '\n') t += pausaComa;
                }
                instantes[i] = t;
            }
        }

        /// <summary>Cuántas letras se ven en el segundo t (desde que empieza a escribirse).</summary>
        public int Visibles(float t)
        {
            if (t < 0f || instantes.Length == 0) return 0;
            // Búsqueda binaria de la primera letra que aún no ha aparecido.
            int lo = 0, hi = instantes.Length;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (instantes[mid] <= t) lo = mid + 1; else hi = mid;
            }
            return lo;
        }

        public bool Terminado(float t) => Visibles(t) >= texto.Length;

        /// <summary>Si la letra i suena al aparecer (los espacios y saltos no).</summary>
        public bool Suena(int i) => i >= 0 && i < texto.Length && !char.IsWhiteSpace(texto[i]);
    }
}
