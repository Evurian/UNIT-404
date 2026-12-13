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
        Transform nombre = recuadro.Find("Nombre");
        if (nombre != null) Assert.Less(img.GetSiblingIndex(), nombre.GetSiblingIndex(), "detras del nombre ADA");
        Transform aura = recuadro.Find(AnimacionAda.NombreBrillo);
        Assert.IsNotNull(aura, "aura ambar");
        Assert.Less(aura.GetSiblingIndex(), img.GetSiblingIndex(), "el aura va detras de Ada");
        Assert.IsNotNull(img.GetComponent<AnimacionAda>(), "Ada animada");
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

    // ---------------------------------------------------------------- animacion

    [Test]
    public void ElAtlas_TieneTodosLosCuadrosSinReducir()
    {
        Texture2D t = AnimacionAda.Atlas;
        Assert.IsNotNull(t, "falta Resources/" + AnimacionAda.RecursoAtlas);
        Assert.AreEqual(105, AnimacionAda.Cuadros);
        Assert.AreEqual(AnimacionAda.Columnas * 256, t.width, "sin reducir (maxTextureSize 4096)");
        Assert.AreEqual(AnimacionAda.Filas * 256, t.height);
        Assert.GreaterOrEqual(AnimacionAda.Columnas * AnimacionAda.Filas, AnimacionAda.Cuadros);
    }

    [Test]
    public void Indices_SonUnicos_YSuUvCabeEnElAtlas()
    {
        var vistos = new System.Collections.Generic.HashSet<int>();
        for (int p = 0; p < AnimacionAda.Pitch.Length; p++)
            for (int y = 0; y < AnimacionAda.Yaw.Length; y++)
                for (int e = 0; e < AnimacionAda.Estados; e++)
                {
                    int i = AnimacionAda.Indice(p, y, (AnimacionAda.Estado)e);
                    Assert.IsTrue(vistos.Add(i));
                    Rect r = AnimacionAda.Uv(i);
                    Assert.GreaterOrEqual(r.xMin, -1e-5f); Assert.LessOrEqual(r.xMax, 1f + 1e-5f);
                    Assert.GreaterOrEqual(r.yMin, -1e-5f); Assert.LessOrEqual(r.yMax, 1f + 1e-5f);
                }
        Assert.AreEqual(AnimacionAda.Cuadros, vistos.Count);
        Rect primero = AnimacionAda.Uv(0);
        Assert.AreEqual(0f, primero.x, 1e-5f);
        Assert.AreEqual(1f, primero.yMax, 1e-5f, "el cuadro 0 esta arriba a la izquierda de la imagen");
    }

    [Test]
    public void Mirada_HaciaElRobot()
    {
        var pantalla = new Vector2(1920, 1080);
        Vector2 izq = AnimacionAda.MiradaHacia(new Vector2(-900, 0), pantalla);
        Vector2 arriba = AnimacionAda.MiradaHacia(new Vector2(-300, 500), pantalla);
        Vector2 abajo = AnimacionAda.MiradaHacia(new Vector2(-300, -500), pantalla);
        Assert.Less(izq.x, -10f, "robot a la izquierda: gira a la izquierda");
        Assert.Less(arriba.y, 0f, "robot arriba: mira arriba");
        Assert.Greater(abajo.y, 0f, "robot abajo: mira abajo");
        Assert.AreEqual(AnimacionAda.YawDeFrente, AnimacionAda.MiradaHacia(new Vector2(800, 0), pantalla).x, 1e-4f, "nunca gira de mas");
        Assert.AreEqual(0, AnimacionAda.Cercano(AnimacionAda.Yaw, -40f));
    }

    [Test]
    public void Histeresis_NoTiemblaEntreDosCuadros()
    {
        float[] yaw = AnimacionAda.Yaw;                    // 12 y 18 -> mitad 15
        Assert.AreEqual(6, AnimacionAda.ConHisteresis(yaw, 14.6f, 6), "cerca de la mitad se queda donde estaba");
        Assert.AreEqual(5, AnimacionAda.ConHisteresis(yaw, 15.4f, 5));
        Assert.AreEqual(5, AnimacionAda.ConHisteresis(yaw, 13f, 6), "pasada la mitad, cambia");
        Assert.AreEqual(2, AnimacionAda.ConHisteresis(yaw, -6f, 6), "un salto grande cambia siempre");
    }

    [Test]
    public void Boca_SigueLasVocales()
    {
        Assert.AreEqual(AnimacionAda.Estado.BocaB, AnimacionAda.BocaPara('a'));
        Assert.AreEqual(AnimacionAda.Estado.BocaB, AnimacionAda.BocaPara('Ó'));
        Assert.AreEqual(AnimacionAda.Estado.BocaA, AnimacionAda.BocaPara('i'));
        Assert.AreEqual(AnimacionAda.Estado.Abierta, AnimacionAda.BocaPara('m'));
        Assert.AreEqual(AnimacionAda.Estado.Abierta, AnimacionAda.BocaPara(' '));
        Assert.AreEqual("Hola UNIT", AnimacionAda.Pronunciado("Ada: <b>Hola</b> UNIT"));
        Assert.AreEqual(AnimacionAda.HablaMin, AnimacionAda.DuracionHabla("Ada: Si."), 1e-4f);
        Assert.AreEqual(AnimacionAda.HablaMax, AnimacionAda.DuracionHabla(new string('a', 500)), 1e-4f);
    }

    // En juego: cuando el panel recibe una linea nueva Ada habla (boca, mira de frente, aura) y luego se calla.
    [UnityTest]
    public IEnumerator AlRecibirUnaLinea_AdaHablaYLuegoVuelve()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Hud);
        if (prefab == null) Assert.Ignore("Falta " + Hud);
        PrefabUtility.InstantiatePrefab(prefab);
        yield return new EnterPlayMode();
        yield return null;

        var ada = Object.FindAnyObjectByType<AnimacionAda>();
        Assert.IsNotNull(ada, "el retrato tiene AnimacionAda");
        Assert.IsNotNull(ada.Mensaje, "encuentra el texto del panel de Ada");
        ada.enabled = false;                                   // el paso lo damos nosotros

        bool hablaAlEmpezar = false;
        if (!string.IsNullOrEmpty(ada.Mensaje.text))
        {
            ada.Avanzar(0.02f);
            hablaAlEmpezar = ada.Hablando;
            Assert.IsTrue(hablaAlEmpezar, "dice la linea que ya estaba al empezar");
        }
        for (int i = 0; i < 180; i++) ada.Avanzar(0.05f);
        Assert.IsFalse(ada.Hablando, "se calla tras decirla");
        float alfaCallada = ada.AlfaBrillo;
        Rect uvAntes = ada.GetComponent<RawImage>().uvRect;

        const string linea = "Ada: Mesopotamia. Cruza las orillas y recupera el primer Escrito.";
        ada.Mensaje.text = linea;
        ada.Avanzar(0.02f);
        Assert.IsTrue(ada.Hablando);
        Assert.Greater(ada.AlfaBrillo, alfaCallada, "se enciende el aura");

        bool boca = false;
        float dur = AnimacionAda.DuracionHabla(linea);
        for (float t = 0; t < dur - 0.1f; t += 0.02f)
        {
            ada.Avanzar(0.02f);
            if (ada.EstadoActual == AnimacionAda.Estado.BocaA || ada.EstadoActual == AnimacionAda.Estado.BocaB) boca = true;
        }
        Assert.IsTrue(boca, "mueve la boca");
        Assert.Greater(ada.Mirada.x, 10f, "mientras habla mira de frente");
        Assert.AreNotEqual(uvAntes, ada.GetComponent<RawImage>().uvRect);

        for (int i = 0; i < 20; i++) ada.Avanzar(0.05f);
        Assert.IsFalse(ada.Hablando, "termina de hablar");
        Assert.AreNotEqual(AnimacionAda.Estado.BocaA, ada.EstadoActual);
        Assert.AreNotEqual(AnimacionAda.Estado.BocaB, ada.EstadoActual);

        yield return new ExitPlayMode();
    }

    // En reposo: casi siempre mira al jugador (de frente), a veces echa un vistazo, y respira sin cambiar de cuadro.
    [UnityTest]
    public IEnumerator EnReposo_TeMiraEchaVistazosYRespira()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Hud);
        if (prefab == null) Assert.Ignore("Falta " + Hud);
        PrefabUtility.InstantiatePrefab(prefab);
        yield return new EnterPlayMode();
        yield return null;

        var ada = Object.FindAnyObjectByType<AnimacionAda>();
        Assert.IsNotNull(ada);
        ada.enabled = false;
        for (int i = 0; i < 180 && ada.Hablando; i++) ada.Avanzar(0.05f);     // termina la linea inicial
        Assert.IsFalse(ada.Hablando);
        Assert.IsNotNull(ada.transform.parent.GetComponent<RectMask2D>(), "el recuadro recorta a Ada al respirar");

        int deFrente = 0, vistazos = 0, pasos = 600;                         // 30 s
        float yMin = 99f, yMax = -99f, rotMin = 99f, rotMax = -99f;
        int cuadroQuieto = -1, cambiosRespirando = 0;
        for (int i = 0; i < pasos; i++)
        {
            ada.Avanzar(0.05f);
            if (AnimacionAda.Cercano(AnimacionAda.Yaw, ada.Mirada.x) == AnimacionAda.Yaw.Length - 1) deFrente++;
            if (ada.DeVistazo) vistazos++;
            float y = ada.Desplazamiento.y;
            yMin = Mathf.Min(yMin, y); yMax = Mathf.Max(yMax, y);
            float r = Mathf.DeltaAngle(0f, ada.transform.localEulerAngles.z);
            rotMin = Mathf.Min(rotMin, r); rotMax = Mathf.Max(rotMax, r);
            if (i < 60)                                                       // primeros 3 s: sin vistazo ni parpadeo largo
            {
                int cuadroSinParpado = ada.CuadroActual - (int)ada.EstadoActual;
                if (cuadroQuieto >= 0 && cuadroSinParpado != cuadroQuieto && !ada.DeVistazo) cambiosRespirando++;
                cuadroQuieto = cuadroSinParpado;
            }
        }
        Assert.Greater(deFrente, pasos / 2, "por defecto mira al jugador");
        Assert.Greater(vistazos, 0, "de vez en cuando echa un vistazo");
        Assert.Greater(yMax - yMin, 1.5f, "respira: sube y baja");
        Assert.LessOrEqual(yMax - yMin, 6f, "sin salirse del recuadro");
        Assert.Greater(rotMax - rotMin, 0.3f, "ladea la cabeza");
        Assert.AreEqual(0, cambiosRespirando, "respirar no cambia el giro de la cabeza (no tiembla)");

        yield return new ExitPlayMode();
    }
}
