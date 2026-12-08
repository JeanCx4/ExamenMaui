using System.Collections.Generic;

namespace ExamenApp.Models
{
    /// <summary>
    /// Regla 4: Muestra en tiempo real el número de bonches, total de tallos y variedades distintas.
    /// </summary>
    public class ResumenCaja
    {
        public int TotalBonches { get; set; }
        public int BonchesValidos { get; set; }
        public int BonchesRechazados { get; set; }
        public int CapacidadMaxima { get; set; }
        public int TotalTallos { get; set; }
        public int VariedadesDistintasCount { get; set; }
        public List<string> VariedadesNombres { get; set; } = new();

        public string VariedadesTexto => VariedadesNombres.Count == 0 
            ? "Ninguna" 
            : string.Join(", ", VariedadesNombres);

        public string CupoTexto => $"{BonchesValidos} / {CapacidadMaxima} bonches válidos";

        public double ProgresoCupo => CapacidadMaxima > 0 
            ? (double)BonchesValidos / CapacidadMaxima 
            : 0;

        /// <summary>
        /// Regla 1: Cupo disponible para bonches válidos
        /// </summary>
        public bool TieneCupoDisponible => BonchesValidos < CapacidadMaxima;

        /// <summary>
        /// Regla 6: No se permite cerrar una caja vacía ni una que contenga únicamente bonches rechazados.
        /// </summary>
        public bool PuedeCerrarse => BonchesValidos > 0;

        public string MotivoNoCierre
        {
            get
            {
                if (TotalBonches == 0)
                    return "No se permite cerrar una caja vacía (Regla 6).";
                if (BonchesValidos == 0)
                    return "No se permite cerrar una caja con únicamente bonches rechazados (Regla 6).";
                return string.Empty;
            }
        }
    }
}
