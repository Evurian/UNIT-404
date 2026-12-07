using NUnit.Framework;
using UnityEditor.SceneManagement;

// Si LevelSceneBuilder.BuildAll (Integrante 4) rehizo los niveles sin el paso del Integrante 2, los jefes
// quedan como marcadores y los Observadores como capsulas grises: este test lo dice y que menu correr.
public class RegenerarNivelesTests
{
    [TestCase("Assets/Integrante4/Scenes/Nivel1_Mesopotamia.unity")]
    [TestCase("Assets/Integrante4/Scenes/Nivel2_Egipto.unity")]
    [TestCase("Assets/Integrante4/Scenes/Nivel3_Grecia.unity")]
    [TestCase("Assets/Integrante4/Scenes/Nivel4_China.unity")]
    public void Nivel_TieneJefeYObservadoresConPersonaje(string ruta)
    {
        var escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
        var faltan = RegenerarNiveles.Faltantes(escena);
        Assert.IsEmpty(faltan, escena.name + " no tiene " + string.Join(" ni ", faltan) +
                               ". Corre el menu " + RegenerarNiveles.Menu);
    }
}
