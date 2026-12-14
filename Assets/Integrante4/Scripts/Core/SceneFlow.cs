using System;

namespace Unit404.Integrante4.Core
{
    // The order of Integrante 4's scenes on integrante-4 (ODD S31, T33). One source for the build list and
    // every "next scene" field, so the story cannot skip or loop by accident.
    public static class SceneFlow
    {
        public const string Start = "Inicio";
        public const string Loading = "Carga";
        public const string Map = "Mapa";       // selector de niveles del Integrante 1 (lo abre "Continuar")

        // Story order; the last scene returns to Start. A culture transition plays before every level (T34, T44).
        public static readonly string[] Story =
        {
            Start, "Introduccion",
            CinematicScript.SceneName(1), "Nivel1_Mesopotamia",
            CinematicScript.SceneName(2), "Nivel2_Egipto",
            CinematicScript.SceneName(3), "Nivel3_Grecia",
            CinematicScript.SceneName(4), "Nivel4_China",
            CinematicScript.SceneName(5), "Nivel5_Mayas",
            CinematicScript.SceneName(6), "Nivel6_Aztecas",
            CinematicScript.SceneName(7), "Nivel7_Incas",
            CinematicScript.SceneName(8), "Nivel8_Archivo",
            "Despedida", "Creditos", "Cierre",
        };

        // Build list: Start first (it opens the game), then the loading scene, the level map and the story.
        public static readonly string[] BuildOrder = BuildList();

        public static string Next(string current)
        {
            int i = Array.IndexOf(Story, current);
            return i < 0 ? Start : Story[(i + 1) % Story.Length];
        }

        // "Continuar" (ODD integracion S5d): the scene of SaveSystem.NextLevel. A level that is not in the story
        // goes on to whatever follows the last level there is.
        public static string ContinueScene(int level)
        {
            string prefix = "Nivel" + level + "_";
            string last = null;
            foreach (string scene in Story)
            {
                if (scene.StartsWith(prefix)) return scene;
                if (scene.StartsWith("Nivel")) last = scene;
            }
            return last == null ? Start : Next(last);
        }

        static string[] BuildList()
        {
            var list = new string[Story.Length + 2];
            list[0] = Start;
            list[1] = Loading;
            list[2] = Map;
            Array.Copy(Story, 1, list, 3, Story.Length - 1);
            return list;
        }
    }
}
