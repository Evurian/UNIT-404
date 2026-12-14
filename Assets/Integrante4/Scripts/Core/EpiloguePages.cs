namespace Unit404.Integrante4.Core
{
    // Pages of the illustrated epilogue (GDD 11.8): the Book of Humanity rebuilds itself, the seven restored cultures
    // pass page by page (illustration on the left, what each one left us on the right) and the last page stays blank
    // with "El siguiente capítulo lo escribes tú". EpilogueBook plays it.
    public static class EpiloguePages
    {
        public const int Cultures = 7;
        public const string Rebuild = "El Libro de la Humanidad se reconstruye.";
        public const string LastPage = "El siguiente capítulo lo escribes tú";

        static readonly string[] Legacies =
        {
            "Escribieron en arcilla las primeras leyes, para que la justicia no dependiera de la memoria de un rey.",
            "Midieron las crecidas del Nilo y el paso de las estrellas para saber cuándo sembrar.",
            "Se preguntaron por qué existen las cosas y lo discutieron en voz alta, en la plaza de todos.",
            "Hicieron papel, y con él el saber pudo viajar por la Ruta de la Seda.",
            "Contaron el tiempo con el cero y con calendarios que miraban siglos adelante.",
            "Levantaron una ciudad sobre el agua y la alimentaron con jardines flotantes.",
            "Guardaron sus cuentas en nudos y unieron los Andes con caminos de piedra.",
        };

        static readonly string[] Guardians = { "Tiamat", "Apofis", "Cronos", "Chiyou", "Camazotz", "Tezcatlipoca", "Supay" };

        // Guardian defeated in culture `n` (1-7).
        public static string Guardian(int n) => Guardians[Check(n)];

        static readonly string[] Numerals = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII" };

        // What culture `n` (1-7) left to humanity.
        public static string Legacy(int n) => Legacies[Check(n)];

        public static string Numeral(int n) => n >= 1 && n <= Numerals.Length ? Numerals[n - 1] : "";

        // Resources path of the illustration of culture `n` (made by EpilogueArtBuilder).
        public static string Illustration(int n) => "Epilogo/Pagina_" + (Check(n) + 1);

        static int Check(int n)
        {
            if (n < 1 || n > Cultures) throw new System.ArgumentOutOfRangeException(nameof(n), "culture must be 1-7");
            return n - 1;
        }
    }
}
