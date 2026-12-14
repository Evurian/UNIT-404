using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

// Los jefes van de mas facil a mas dificil: la vida "equivalente" de los que hay en las escenas sube nivel a nivel.
public class CurvaDificultadTests
{
    // Cuanto pesa cada punto de vida: 1 = todo el dano entra siempre. Menos de 1 = expuesto recibe el doble
    // (Cronos) o el quebrado dobla el dano (Chiyou); mas de 1 = fuera de la ventana solo entra el 45 % (5-8).
    static readonly float[] Peso = { 1f, 1f, 0.8f, 0.87f, 1.63f, 1.7f, 1.75f, 1.66f };

    [Test]
    public void LaVidaEquivalenteSubeDeNivelEnNivel()
    {
        var vidas = new float[8];
        for (int n = 1; n <= 8; n++)
        {
            string ruta = UnityEditor.EditorBuildSettings.scenes.Select(s => s.path)
                              .First(p => System.IO.Path.GetFileNameWithoutExtension(p).StartsWith("Nivel" + n + "_"));
            var escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
            var raices = escena.GetRootGameObjects();
            float vida = n <= 4
                ? raices.SelectMany(r => r.GetComponentsInChildren<global::JefeBase>(true)).Single().vidaMaxima
                : raices.SelectMany(r => r.GetComponentsInChildren<Unit404.Integrante3.Jefes.JefeBase>(true)).Single().vidaMaxima;
            vidas[n - 1] = vida * Peso[n - 1];
        }
        string curva = string.Join(", ", vidas.Select(v => Mathf.RoundToInt(v)));
        Debug.Log("[Curva] " + curva);
        for (int i = 1; i < 8; i++) Assert.Greater(vidas[i], vidas[i - 1], "nivel " + (i + 1) + " no es mas duro que el anterior: " + curva);
    }
}
