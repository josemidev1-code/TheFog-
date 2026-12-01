// Contrato compartido entre el sistema de diálogos y el motor de partida.
// NO MODIFICAR sin avisar: lo usan dos ramas a la vez (claude/dialogos y claude/motor-eventos).
//
// Gramática de EFECTOS (texto, uno por cadena):
//   "medida:<nombre>+N" / "medida:<nombre>-N"   medidas: verdad, exposicion, pueblo, fred, elena, lealtad_vertice, lealtad_gobierno, lealtad_pueblo
//   "recurso:<nombre>+N" / "recurso:<nombre>-N" recursos: gasolina, pilas, lena, comida, mantas, dosis
//   "bandera:<id>"   activa una bandera      "bandera:!<id>"  la quita
//   "niebla+N" / "niebla-N"
//   "diario:<idEntrada>"  añade una entrada al diario (el texto lo resuelve quien implemente)
// Gramática de CONDICIONES (todas deben cumplirse; lista vacía = siempre):
//   "medida:<nombre><op>N"  op: >= <= > < ==        "recurso:<nombre><op>N"
//   "bandera:<id>"  "!bandera:<id>"   "dia<op>N"   "niebla<op>N"   "fase:<manana|dia|tarde|noche|madrugada>"
namespace TheFog.Partida
{
    public interface IEstadoPartida
    {
        void Aplicar(string efecto);
        bool Cumple(string condicion);
    }

    public static class ServicioPartida
    {
        // Lo rellena el motor de partida al arrancar. Si es null, los diálogos funcionan sin efectos.
        public static IEstadoPartida Estado;

        public static void Aplicar(string efecto) { if (Estado != null) Estado.Aplicar(efecto); }
        public static bool Cumple(string condicion) { return Estado == null || Estado.Cumple(condicion); }
    }
}
