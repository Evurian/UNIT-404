using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Sonidos de los niveles 5 a 8: cada jefe lleva SonidosJefe con todos los clips de Audio/Jefes (y los que piden sus
    /// scripts existen), y cada nivel tiene su ambiente del recorrido y el de la arena.
    /// </summary>
    public class SonidosTests
    {
        const string Carpeta = "Assets/Integrante3/Niveles/Escenas/";
        static readonly string[] Niveles = { "Nivel5_Mayas", "Nivel6_Aztecas", "Nivel7_Incas", "Nivel8_Archivo" };
        static readonly System.Type Sonidos = System.Type.GetType("Unit404.Integrante3.Jefes.SonidosJefe, Assembly-CSharp");
        static readonly System.Type Ambiente = System.Type.GetType("Unit404.Integrante3.AmbienteSonoro, Assembly-CSharp");

        static AudioClip[] ClipsJefes() => AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Integrante3/Audio/Jefes" })
            .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).ToArray();

        [Test]
        public void CadaSonidoQuePidenLosJefes_Existe()
        {
            var nombres = ClipsJefes().Select(c => c.name).ToHashSet();
            Assert.Greater(nombres.Count, 0, "faltan los WAV: ejecuta Audio/Herramientas~/generar_sonidos.py");
            var pedidos = new System.Collections.Generic.HashSet<string>();
            foreach (var ruta in System.IO.Directory.GetFiles("Assets/Integrante3/Jefes/Scripts", "Jefe*.cs"))
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(ruta), "Sonar\\(\"(\\w+)\""))
                    pedidos.Add(m.Groups[1].Value);
            foreach (var ruta in System.IO.Directory.GetFiles("Assets/Integrante3/Jefes/Scripts", "Jefe*.cs"))
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(ruta), "Sonar\\([^\"]*\\? \"(\\w+)\" : \"(\\w+)\""))
                { pedidos.Add(m.Groups[1].Value); pedidos.Add(m.Groups[2].Value); }
            Assert.Greater(pedidos.Count, 20);
            foreach (var p in pedidos) Assert.IsTrue(nombres.Contains(p), "no existe Audio/Jefes/" + p + ".wav");
        }

        [TestCaseSource(nameof(Niveles))]
        public void ElJefe_LlevaSusSonidos(string nivel)
        {
            EditorSceneManager.OpenScene(Carpeta + nivel + ".unity");
            var jefe = GameObject.FindWithTag("Jefe");
            Assert.IsNotNull(jefe);
            var s = jefe.GetComponent(Sonidos);
            Assert.IsNotNull(s, jefe.name + " sin SonidosJefe");
            Assert.IsNotNull(jefe.GetComponent<AudioSource>());
            var clips = (AudioClip[])Sonidos.GetField("clips").GetValue(s);
            Assert.AreEqual(ClipsJefes().Length, clips.Count(c => c != null), "no tiene todos los clips de Audio/Jefes");
        }

        [TestCaseSource(nameof(Niveles))]
        public void ElNivel_TieneAmbienteDelRecorridoYDeLaArena(string nivel)
        {
            EditorSceneManager.OpenScene(Carpeta + nivel + ".unity");
            var a = Object.FindFirstObjectByType(Ambiente) as Component;
            Assert.IsNotNull(a, nivel + " sin AmbienteSonoro");
            var recorrido = (AudioClip)Ambiente.GetField("recorrido").GetValue(a);
            var arena = (AudioClip)Ambiente.GetField("arena").GetValue(a);
            Assert.IsNotNull(recorrido); Assert.IsNotNull(arena);
            string cultura = nivel.Substring(nivel.IndexOf('_') + 1).ToLowerInvariant();
            StringAssert.Contains(cultura, recorrido.name, "el ambiente del recorrido no es el de su cultura");
            Assert.AreEqual("amb_arena_jefe", arena.name);
            Assert.IsNotNull(Ambiente.GetField("ambiente").GetValue(a), "sin AmbienteArena: no sabría cuándo cambiar");
        }
    }
}
