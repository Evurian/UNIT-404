using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Retrato de Ada en el recuadro "RetratoAda" del HUD (Integrante 4), puesto al cargar la escena.
// Ejecutar: Window > General > Test Runner > EditMode > RetratoAdaTests.
public class RetratoAdaTests
{
    const string Hud = "Assets/Integrante4/Prefabs/HUD.prefab";

    [Test]
    public void ElRetratoExiste_CuadradoYConTransparencia()
    {
        Texture2D t = Resources.Load<Texture2D>(RetratoAda.Recurso);
        Assert.IsNotNull(t, "falta Resources/" + RetratoAda.Recurso);
        Assert.AreEqual(t.width, t.height, "cuadrado, como el recuadro");
        Assert.GreaterOrEqual(t.width, 256);
        string ruta = AssetDatabase.GetAssetPath(t);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        Assert.IsTrue(imp.DoesSourceTextureHaveAlpha(), "fondo transparente");
    }

    [Test]
    public void ElHudTieneElRecuadro()
    {
        var hud = AssetDatabase.LoadAssetAtPath<GameObject>(Hud);
        if (hud == null) Assert.Ignore("Falta " + Hud);
        bool hay = false;
        foreach (RectTransform rt in hud.GetComponentsInChildren<RectTransform>(true))
            if (rt.name == RetratoAda.NombreRecuadro) hay = true;
        Assert.IsTrue(hay, "el HUD del Integrante 4 debe tener el recuadro '" + RetratoAda.NombreRecuadro + "'");
    }

    // Escena con el HUD; al entrar en Play (carga de escena) el recuadro recibe el retrato detras del nombre.
    [UnityTest]
    public IEnumerator AlCargarLaEscena_ElRecuadroMuestraElRetrato()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Hud);
        if (prefab == null) Assert.Ignore("Falta " + Hud);
        PrefabUtility.InstantiatePrefab(prefab);
        yield return new EnterPlayMode();
        yield return null;

        RectTransform recuadro = null;
        foreach (RectTransform rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (rt.name == RetratoAda.NombreRecuadro) recuadro = rt;
        Assert.IsNotNull(recuadro);

        Transform img = recuadro.Find(RetratoAda.NombreImagen);
        Assert.IsNotNull(img, "el recuadro tiene la imagen de Ada");
        Assert.AreEqual(0, img.GetSiblingIndex(), "detras del nombre ADA");
        var raw = img.GetComponent<RawImage>();
        Assert.IsNotNull(raw.texture);
        Assert.IsFalse(raw.raycastTarget);
        var r = (RectTransform)img;
        Assert.AreEqual(Vector2.zero, r.anchorMin);
        Assert.AreEqual(Vector2.one, r.anchorMax);

        // Llamarlo otra vez (otra escena cargada) no duplica la imagen.
        RetratoAda.PonerEnTodos();
        int n = 0;
        foreach (Transform h in recuadro) if (h.name == RetratoAda.NombreImagen) n++;
        Assert.AreEqual(1, n);

        yield return new ExitPlayMode();
    }
}
