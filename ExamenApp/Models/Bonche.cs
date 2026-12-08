using System;
using SQLite;

namespace ExamenApp.Models
{
    [Table("Bonches")]
    public class Bonche
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public int CajaId { get; set; }

        [Indexed]
        public int VariedadId { get; set; }

        [NotNull]
        public string Bloque { get; set; } = string.Empty;

        [NotNull]
        public string Cosechador { get; set; } = string.Empty;

        /// <summary>
        /// Regla 3: Cada bonche tiene 25 tallos, salvo los de 80 cm o más, que tienen 20.
        /// </summary>
        public int Tallos { get; set; } = 25;

        public double LongitudCm { get; set; }

        public bool Rechazado { get; set; }

        public string? CausaRechazo { get; set; }

        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        // Propiedades de navegación / presentación (Ignore para SQLite)
        [Ignore]
        public string VariedadNombre { get; set; } = string.Empty;

        [Ignore]
        public string VariedadColor { get; set; } = string.Empty;

        [Ignore]
        public string ClienteCaja { get; set; } = string.Empty;

        [Ignore]
        public string CodigoEtiquetaCaja { get; set; } = string.Empty;

        [Ignore]
        public string EstadoBadge => Rechazado ? "❌ RECHAZADO" : "✅ VÁLIDO";

        [Ignore]
        public string EstadoColorHex => Rechazado ? "#C0392B" : "#27AE60";

        [Ignore]
        public string InfoTallos => $"{Tallos} tallos ({LongitudCm:0.#} cm)";

        [Ignore]
        public string DetalleVisual => Rechazado 
            ? $"⚠️ Motivo rechazo: {CausaRechazo}" 
            : $"Bloque: {Bloque} • Cosechador: {Cosechador}";

        [Ignore]
        public string ResumenReporte => $"Caja: {CodigoEtiquetaCaja} ({ClienteCaja}) • Bloque: {Bloque} • Cortador: {Cosechador}";

        /// <summary>
        /// Regla de negocio 3:
        /// Cada bonche tiene 25 tallos, salvo los de 80 cm o más, que tienen 20.
        /// </summary>
        public static int CalcularTallos(double longitudCm)
        {
            return longitudCm >= 80.0 ? 20 : 25;
        }
    }
}
