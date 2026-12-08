using System.Collections.Generic;

namespace ExamenApp.Models
{
    public class EstadisticasRechazo
    {
        public int TotalBonchesEvaluados { get; set; }
        public int TotalValidos { get; set; }
        public int TotalRechazados { get; set; }
        public double PorcentajeRechazo => TotalBonchesEvaluados > 0 
            ? ((double)TotalRechazados / TotalBonchesEvaluados) * 100.0 
            : 0;

        public List<DesgloseCausa> PorCausa { get; set; } = new();
        public List<DesgloseItem> PorCosechador { get; set; } = new();
        public List<DesgloseItem> PorBloque { get; set; } = new();
        public List<DesgloseItem> PorVariedad { get; set; } = new();
        public List<Bonche> BonchesRechazados { get; set; } = new();
    }

    public class DesgloseCausa
    {
        public string Causa { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public double Porcentaje { get; set; }
        public string DescripcionVisual => $"{Causa}: {Cantidad} bonche(s) ({Porcentaje:0.#}%)";
    }

    public class DesgloseItem
    {
        public string Clave { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public string DescripcionVisual => $"{Clave}: {Cantidad} rechazo(s)";
    }
}
