using System;

namespace Unit404.Integrante4.Core
{
    // Loading screen timeline (GDD 11.3): eight points, one per level, with the culture and its era; UNIT-404 walks
    // from the previous point to the one being loaded while the scene loads, and a game tip or cultural fact changes
    // on every load.
    public static class LoadingTimeline
    {
        public const int Points = 8;

        static readonly string[] LongNames =
            { "Mesopotamia", "Antiguo Egipto", "Antigua Grecia", "China Han", "Mayas", "Aztecas", "Incas", "El Archivo" };
        static readonly string[] Eras =
        {
            "hacia 1800 a. C.", "hacia 1300 a. C.", "siglo V a. C.", "siglo II a. C.",
            "hacia el siglo VIII", "siglo XV", "siglo XV", "la memoria borrada",
        };
        static readonly string[] ShortEras =
            { "1800 a. C.", "1300 a. C.", "s. V a. C.", "s. II a. C.", "s. VIII", "s. XV", "s. XV", "sin fecha" };

        public static string LongName(int level) => LongNames[Check(level)];
        public static string Era(int level) => Eras[Check(level)];
        public static string ShortEra(int level) => ShortEras[Check(level)];

        // "Antiguo Egipto · hacia 1300 a. C." for a level or its transition; "" for any other scene.
        public static string Subtitle(string scene)
        {
            int level = ScreenArt.CultureOf(scene);
            return level > 0 ? LongName(level) + " · " + Era(level) : "";
        }

        // Point UNIT-404 heads to (0 = before the first culture, 1-8 = a culture).
        public static int Destination(string scene, int lastCompletedLevel)
        {
            int level = ScreenArt.CultureOf(scene);
            if (level > 0) return level;
            switch (scene)
            {
                case "Introduccion": return 0;
                case "Despedida": case "Creditos": case "Cierre": return Points;
                default: return Clamp(lastCompletedLevel, 0, Points);
            }
        }

        // Point UNIT-404 starts from: the previous culture when travelling to a new one, else where it already is.
        public static int Origin(string scene, int lastCompletedLevel)
        {
            int to = Destination(scene, lastCompletedLevel);
            return ScreenArt.CultureOf(scene) > 0 ? Math.Max(0, to - 1) : to;
        }

        // 0-1 position of a point along the line: point 0 at the start, 1-8 spread evenly after it.
        public static float PointX(int point) => Clamp(point, 0, Points) / (float)Points;

        // 0-1 position of UNIT-404 for a load progress of 0-1.
        public static float RobotX(int from, int to, float progress)
        {
            float p = progress < 0f ? 0f : progress > 1f ? 1f : progress;
            return PointX(from) + (PointX(to) - PointX(from)) * p;
        }

        static readonly string[] GameTips =
        {
            "Ser visto por un Observador no quita vida, pero llena la barra de anomalía.",
            "Si derrotas o interrumpes al sacerdote a tiempo, el ritual se cancela y la criatura no aparece.",
            "Las criaturas invocadas siempre sueltan 2 fragmentos y a veces un chip de apoyo.",
            "Cada fragmento recupera 1 unidad de combustible. Sin combustible, el propulsor se apaga.",
            "Lo que te sobre de combustible pasa al siguiente nivel, hasta un tope de 20 unidades.",
            "Pulsa E en una terminal de archivo para guardar tu avance y cambiar los chips de la carpeta.",
            "En 3D, Q fija al enemigo más cercano: el Pulso y los chips de disparo apuntan hacia él.",
            "Los ataques se anuncian antes de golpear con un brillo, un sonido o una pose. ¡Esquívalos!",
            "Cada golpe resta un 20 % al puntaje del nivel, aunque después te repares.",
            "Sellos del nivel: puntaje de 80 % o más, los 8 glifos y ningún ritual completado.",
            "Los jefes de los niveles 5 a 8 tienen tres fases.",
            "En la arena, los fragmentos reaparecen cada 30 segundos.",
        };

        static readonly string[][] CultureFacts =
        {
            new[]
            {
                "En Mesopotamia se escribía con una caña sobre tablillas de arcilla húmeda: la escritura cuneiforme.",
                "El Enuma Elish cuenta que Marduk venció a Tiamat y con su cuerpo formó el cielo y la tierra.",
                "Hammurabi, rey de Babilonia, hizo grabar sus leyes en una estela de piedra hacia 1750 a. C.",
            },
            new[]
            {
                "Los egipcios creían que Ra cruzaba cada noche el inframundo y que Apofis intentaba devorarlo.",
                "Tebas fue la gran ciudad religiosa del Imperio Nuevo, con los templos de Karnak y Luxor.",
                "Los jeroglíficos se leen hacia donde miran las figuras: de izquierda a derecha o al revés.",
            },
            new[]
            {
                "En el siglo V a. C. Atenas levantó el Partenón en la Acrópolis.",
                "En el mito, Cronos devoraba a sus hijos para que ninguno lo destronara; Zeus escapó y lo venció.",
                "Los griegos tomaron el alfabeto fenicio y le añadieron las vocales.",
            },
            new[]
            {
                "Bajo la dinastía Han se difundió el papel; la tradición atribuye a Cai Lun su mejora.",
                "La Ruta de la Seda unió la China Han con Asia Central y el Mediterráneo.",
                "Según la leyenda, Chiyou luchó contra el Emperador Amarillo en la batalla de Zhuolu.",
            },
            new[]
            {
                "Los mayas usaban el cero en su sistema de numeración y en sus calendarios.",
                "En el juego de pelota mesoamericano la pelota de hule se golpeaba con la cadera.",
                "En el Popol Vuh, Camazotz es el murciélago de la Casa de los Murciélagos de Xibalbá.",
            },
            new[]
            {
                "Tenochtitlan se fundó hacia 1325 sobre un islote del lago de Texcoco.",
                "Las chinampas eran huertos construidos sobre el lago con lodo, estacas y raíces.",
                "La ceremonia del Fuego Nuevo se celebraba cada 52 años, al cerrarse un ciclo del calendario.",
            },
            new[]
            {
                "Machu Picchu se construyó en el siglo XV, probablemente para el inca Pachacútec.",
                "Los incas llevaban sus cuentas con quipus: cuerdas de colores con nudos.",
                "En el mundo andino había tres planos: Hanan Pacha, Kay Pacha y Uku Pacha, el mundo de abajo.",
            },
            new[]
            {
                "Cada escrito recuperado vuelve a una página del Libro de la Humanidad.",
                "El Olvido copia las formas de los guardianes que ya venciste.",
                "Lo que no se recuerda se borra: por eso el Archivo guarda la memoria de las culturas.",
            },
        };

        public static int TipCount(int level) => GameTips.Length + (level >= 1 && level <= Points ? CultureFacts[level - 1].Length : 0);

        // The `turn`-th tip for a load of `level` (0 = no culture): cultural facts of that culture and game tips,
        // alternating, so consecutive loads never show the same line.
        public static string Tip(int level, int turn)
        {
            turn = Math.Abs(turn);
            if (level < 1 || level > Points) return GameTips[turn % GameTips.Length];
            string[] facts = CultureFacts[level - 1];
            return turn % 2 == 0 ? facts[(turn / 2) % facts.Length] : GameTips[(turn / 2) % GameTips.Length];
        }

        static int Check(int level)
        {
            if (level < 1 || level > Points) throw new ArgumentOutOfRangeException(nameof(level), "level must be 1-8");
            return level - 1;
        }

        static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
    }
}
