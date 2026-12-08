using System;
using SQLite;

namespace ExamenApp.Models
{
    [Table("Cajas")]
    public class Caja
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [NotNull]
        public string Cliente { get; set; } = string.Empty;

        /// <summary>
        /// "QB" (Quarter Box, máx 4 bonches) o "HB" (Half Box, máx 8 bonches)
        /// </summary>
        [NotNull]
        public string TipoCaja { get; set; } = "QB";

        [NotNull, Unique]
        public string CodigoEtiqueta { get; set; } = string.Empty;

        /// <summary>
        /// "Armando" o "Cerrada"
        /// </summary>
        [NotNull]
        public string Estado { get; set; } = "Armando";

        public DateTime? FechaCierre { get; set; }

        public string? MotivoReapertura { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Ignore]
        public int CapacidadMaxima => TipoCaja?.ToUpper() == "HB" ? 8 : 4;

        [Ignore]
        public bool EsCerrada => Estado == "Cerrada";

        [Ignore]
        public bool PuedeEditar => !EsCerrada;

        [Ignore]
        public string EstadoBadge => EsCerrada ? "🔒 Cerrada" : "📦 Armando";

        [Ignore]
        public string EstadoColorHex => EsCerrada ? "#C0392B" : "#27AE60";

        [Ignore]
        public string TipoCajaDescripcion => TipoCaja == "HB" ? "Half Box (HB - Máx 8)" : "Quarter Box (QB - Máx 4)";

        [Ignore]
        public string SubtituloLista => $"{TipoCaja} | {EstadoBadge} | Creada: {FechaCreacion:dd/MM/yyyy HH:mm}";
    }
}
