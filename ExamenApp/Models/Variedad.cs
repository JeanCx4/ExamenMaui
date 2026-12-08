using SQLite;

namespace ExamenApp.Models
{
    [Table("Variedades")]
    public class Variedad
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [NotNull]
        public string Nombre { get; set; } = string.Empty;

        [NotNull]
        public string Color { get; set; } = string.Empty;

        public double LongitudMinCm { get; set; }

        public double LongitudMaxCm { get; set; }

        [Ignore]
        public string RangoLongitudTexto => $"{LongitudMinCm:0.#} - {LongitudMaxCm:0.#} cm";

        [Ignore]
        public string DescripcionCompleta => $"{Nombre} ({Color}) [{RangoLongitudTexto}]";

        public override string ToString() => DescripcionCompleta;
    }
}
