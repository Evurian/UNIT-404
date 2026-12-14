using System;

namespace Unit404.Integrante4.Core
{
    // Game statistics for the closing screen (GDD 11.8): total score, seals, glyphs, guardians, achievements, rituals
    // and play time. Pure data; ClosingStatsView fills it from SaveSystem and counts each value up.
    public struct ClosingStats
    {
        public const int Levels = 8;

        public int score;            // sum of the best score of each level (0-100 each)
        public int seals, sealsMax;
        public int glyphs, glyphsMax;
        public int guardians;
        public int achievements, achievementsMax;
        public int ritualsInterrupted;
        public float playSeconds;

        public struct Row
        {
            public string label;
            public int value;        // what is counted up; the text is Value(row, shown)
            public int max;          // 0 = no "/ max"
            public bool time;        // value is seconds
        }

        public Row[] Rows() => new[]
        {
            new Row { label = "Puntaje total", value = score, max = Levels * 100 },
            new Row { label = "Sellos", value = seals, max = sealsMax },
            new Row { label = "Glifos", value = glyphs, max = glyphsMax },
            new Row { label = "Guardianes vencidos", value = guardians, max = Levels },
            new Row { label = "Logros", value = achievements, max = achievementsMax },
            new Row { label = "Rituales interrumpidos", value = ritualsInterrupted },
            new Row { label = "Tiempo de juego", value = (int)Math.Round(playSeconds), time = true },
        };

        // Text of a row while `shown` (0..value) is being counted up.
        public static string Value(Row row, int shown)
        {
            if (row.time) return FormatTime(shown);
            return row.max > 0 ? shown + " / " + row.max : shown.ToString();
        }

        // "45 s", "12 min 05 s", "1 h 07 min".
        public static string FormatTime(float seconds)
        {
            int s = Math.Max(0, (int)Math.Round(seconds));
            if (s < 60) return s + " s";
            if (s < 3600) return s / 60 + " min " + (s % 60).ToString("00") + " s";
            return s / 3600 + " h " + (s / 60 % 60).ToString("00") + " min";
        }

        // Count-up: value shown at `t` seconds for a row that starts at `start` and lasts `duration`.
        public static int Counted(int value, float t, float start, float duration)
        {
            if (t <= start) return 0;
            float p = duration <= 0f ? 1f : Math.Min(1f, (t - start) / duration);
            p = 1f - (1f - p) * (1f - p) * (1f - p);                 // ease out
            return (int)Math.Round(value * p);
        }
    }
}
