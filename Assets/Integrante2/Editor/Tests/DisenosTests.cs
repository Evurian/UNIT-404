using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

// Disenos que reemplazan a las figuras de prueba. Con U404_CAPTURA guarda una imagen de cada uno.
public class DisenosTests
{
    Camera cam;

    [SetUp]
    public void Escena()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        cam = new GameObject("Camara") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.2f, 0.27f);
        var luz = new GameObject("Luz").AddComponent<Light>();
        luz.type = LightType.Directional;
        luz.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
    }

    static GameObject Figura(PrimitiveType tipo, Vector3 escala)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.transform.localScale = escala;
        return go;
    }

    void Foto(string nombre, Vector3 desde, Vector3 hacia)
    {
        cam.transform.position = desde;
        cam.transform.LookAt(hacia);
        string carpeta = System.Environment.GetEnvironmentVariable("U404_CAPTURA");
        foreach (var v in Object.FindObjectsByType<Disenos.Vivo>(FindObjectsSortMode.None)) v.Mostrar(1.3f);
        if (string.IsNullOrEmpty(carpeta)) return;
        var rt = new RenderTexture(960, 640, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(960, 640, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 640), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(carpeta, "diseno_" + nombre + ".png"), tex.EncodeToPNG());
    }

    [Test]
    public void ZonaDeTiempo()
    {
        var zona = Figura(PrimitiveType.Sphere, Vector3.one * 7f);
        Assert.IsNotNull(Disenos.ZonaTiempo(zona, 3.5f));
        Foto("zona_tiempo", new Vector3(0f, 1f, -11f), Vector3.zero);
    }

    [TestCase(true, "arena")]
    [TestCase(false, "hachazo")]
    public void Area_AvisoYGolpe(bool arena, string nombre)
    {
        float radio = arena ? 1.8f : 5f;
        var zona = Figura(PrimitiveType.Sphere, Vector3.one * radio * 2f);
        Disenos.Area a = arena ? Disenos.ArenaDelTecho(zona, radio) : Disenos.Hachazo(zona, radio);
        Assert.IsFalse(zona.GetComponent<Renderer>().enabled, "la esfera de prueba no se ve");
        var desde = new Vector3(0f, radio * 0.6f, -radio * 4f);
        Foto(nombre + "_aviso", desde, Vector3.up * radio * 0.3f);
        a.Golpear();
        Foto(nombre + "_golpe", desde, Vector3.up * radio * 0.3f);
    }

    [Test]
    public void Niebla()
    {
        var esfera = Figura(PrimitiveType.Sphere, Vector3.one * 32f);
        Disenos.Niebla(esfera, 16f, new Color(0.75f, 0.78f, 0.8f, 0.55f));
        Figura(PrimitiveType.Capsule, new Vector3(2f, 3f, 2f));
        Foto("niebla", new Vector3(0f, 3f, -28f), Vector3.zero);
    }

    [Test]
    public void Barrera()
    {
        var pared = new GameObject("Pared");
        Disenos.Sellos(pared.transform, Vector3.zero, new Vector3(0.6f, 12f, 8f), new Color(1f, 0.8f, 0.35f, 0.18f));
        Foto("barrera", new Vector3(-13f, 2f, -5f), Vector3.zero);
    }

    [TestCase(false, "peligro_aviso")]
    [TestCase(true, "peligro_golpe")]
    public void Peligro(bool activa, string nombre)
    {
        var caja = Figura(PrimitiveType.Cube, new Vector3(5f, 1.5f, 5f));
        Disenos.Peligro(caja, new Color(1f, 0.4f, 0.1f), () => activa);
        Assert.IsFalse(caja.GetComponent<Renderer>().enabled);
        Foto(nombre, new Vector3(0f, 5f, -9f), Vector3.zero);
    }

    [Test]
    public void Espejo()
    {
        var disco = Figura(PrimitiveType.Cylinder, new Vector3(1.6f, 0.08f, 1.6f));
        disco.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        Disenos.Espejo(disco);
        Foto("espejo", new Vector3(0.6f, 0.4f, -3.2f), Vector3.zero);
    }

    [Test]
    public void ChipParaRecoger()
    {
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;   // ChipPickup usa renderer.material (solo avisa fuera de Play)
        var chip = ChipPickup.Spawn(ChipId.Iman, Vector3.zero);
        Assert.IsFalse(chip.GetComponent<Renderer>().enabled);
        Foto("chip", new Vector3(0.5f, 0.4f, -2.2f), Vector3.zero);
    }
}
