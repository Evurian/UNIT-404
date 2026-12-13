using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// Guardias (lanceros) y arqueros de los niveles 1 y 2 (EnemigoHumano sobre los Observadores de Blender):
// patrullan sin caerse, ven al jugador y atacan (estocada / flecha), mueren y el cono de vision no recibe dano.
// En 3D (nivel 4) tambien se mueven a los lados (Z) y su vision es un cono de verdad.
// Ejecutar: Window > General > Test Runner > EditMode > EnemigoHumanoTests.
public class EnemigoHumanoTests
{
    GameObject suelo, jugador, capsula, ajustes;
    int golpes;

    void ContarGolpe() => golpes++;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();                 // mismo paso de juego con o sin foco en la ventana
        golpes = 0;
        GameEvents.OnPlayerHit += ContarGolpe;

        suelo = GameObject.CreatePrimitive(PrimitiveType.Cube);      // plataforma de x -6 a 6, techo en y = 0
        suelo.name = "Suelo";
        suelo.transform.position = new Vector3(0f, -0.5f, 0f);
        suelo.transform.localScale = new Vector3(12f, 1f, 2f);

        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        jugador.name = "JugadorPrueba";
        jugador.tag = Tags.Player;
        var rb = jugador.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        jugador.transform.position = new Vector3(-40f, 1f, 0f);       // lejos
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        GameEvents.OnPlayerHit -= ContarGolpe;
        foreach (var p in Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None)) Object.Destroy(p.gameObject);
        foreach (var o in Object.FindObjectsByType<Observador>(FindObjectsSortMode.None)) Object.Destroy(o.gameObject);
        foreach (var o in new[] { suelo, jugador, capsula, ajustes }) if (o != null) Object.Destroy(o);
        yield return null;
        TiempoDePrueba.Soltar();
        yield return new ExitPlayMode();
    }

    // Capsula como la de LevelSceneBuilder (2 m escalada a 3 m, base en y = 0) vestida con el personaje.
    EnemigoHumano Crear(string personaje, float x)
    {
        capsula = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        capsula.name = personaje.Substring(0, personaje.IndexOf('_')) + "_1";       // Guardia_1, Arquero_1, Sacerdote_1
        capsula.tag = Tags.Observador;
        capsula.transform.position = new Vector3(x, 1.5f, 0f);
        capsula.transform.localScale = new Vector3(1f, 1.5f, 1f);
        capsula.SetActive(false);                                       // configurar antes de Awake
        CrearObservadores.Vestir(capsula, personaje);
        capsula.GetComponent<EnemigoHumano>().limiteIzqMinimo = 0f;     // estas pruebas montan su escenario junto a x 0
        capsula.SetActive(true);
        var e = capsula.GetComponent<EnemigoHumano>();
        Assert.IsNotNull(e, personaje + " debe llevar EnemigoHumano");
        return e;
    }

    // Nivel 3D: LevelSettings en Mode3D y suelo ancho (x -6 a 6, z -5 a 5).
    void Montar3D()
    {
        ajustes = new GameObject("LevelSettingsPrueba");
        ajustes.AddComponent<LevelSettings>().mode = FlightMode.Mode3D;
        suelo.transform.localScale = new Vector3(12f, 1f, 10f);
    }

    [UnityTest]
    public IEnumerator EnJuego3D_PatrullaTambienALosLados()
    {
        Montar3D();
        yield return null;
        EnemigoHumano e = Crear("Guardia_Meso", 0f);
        e.velocidadPatrulla = 3f;
        float minZ = 99f, maxZ = -99f, maxX = 0f, maxFrenteZ = 0f;
        float fin = Time.time + 10f;
        while (Time.time < fin)
        {
            Vector3 p = e.transform.position;
            minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z);
            maxX = Mathf.Max(maxX, Mathf.Abs(p.x));
            maxFrenteZ = Mathf.Max(maxFrenteZ, Mathf.Abs(e.Frente.z));
            yield return null;
        }
        Assert.IsTrue(e.Es3D);
        Assert.Greater(maxZ - minZ, 1.5f, "se mueve a los lados, no solo adelante y atras (franja " + e.LimiteAtras + " .. " + e.LimiteDelante + ", tramo " + e.LimiteIzq + " .. " + e.LimiteDer + ", estado " + e.EstadoActual + ")");
        Assert.Greater(maxFrenteZ, 0.5f, "y se gira hacia donde va");
        Assert.Less(Mathf.Max(-minZ, maxZ), 5f, "no se cae por los lados");
        Assert.Less(maxX, 6f, "ni por los extremos");
    }

    [UnityTest]
    public IEnumerator EnJuego3D_PersigueAlJugadorDeLadoYLoGolpea()
    {
        Montar3D();
        yield return null;
        EnemigoHumano e = Crear("Guardia_Meso", 2f);
        e.velocidadPatrulla = 0f;                                         // espera quieto mirando a -X
        yield return null;
        jugador.transform.position = new Vector3(-4f, 1.8f, -2.5f);     // delante y a un lado (dentro del cono)
        float fin = Time.time + 6f;
        float minZ = 0f;
        while (Time.time < fin && golpes == 0) { minZ = Mathf.Min(minZ, e.transform.position.z); yield return null; }
        Assert.Greater(golpes, 0, "lo alcanza y le da la estocada");
        Assert.Less(minZ, -0.5f, "camina hacia el lado del jugador");
        Assert.Less(e.Frente.z, -0.3f, "mira hacia el jugador, no solo a -X");
    }

    [UnityTest]
    public IEnumerator EnJuego3D_VisionEsUnConoDeVerdad()
    {
        Montar3D();
        yield return null;
        Crear("Guardia_Meso", 0f);
        yield return null;
        Observador obs = Object.FindAnyObjectByType<Observador>();
        Assert.IsTrue(obs.cono3D, "en 3D el cono se activa solo");
        Mesh m = obs.GetComponentInChildren<MeshFilter>().sharedMesh;
        Assert.AreEqual("ConoVision3D", m.name);
        Assert.Greater(m.bounds.size.x, 3f, "abierto a los lados");
        Assert.Greater(m.bounds.size.y, 3f, "y arriba y abajo");
        jugador.transform.position = obs.transform.position + obs.transform.forward * 4f + Vector3.forward * 1.5f;
        Assert.IsTrue(obs.PuedeVer(jugador.transform), "ve al jugador aunque este a un lado");
    }

    static IEnumerator Segundos(float s)
    {
        float fin = Time.time + s;
        while (Time.time < fin) yield return null;
    }

    [Test]
    public void TodosLosVillanosAtacan()
    {
        Assert.AreEqual(TipoEnemigo.Lancero, CrearObservadores.TipoPara("Guardia_Meso"));
        Assert.AreEqual(TipoEnemigo.Arquero, CrearObservadores.TipoPara("Arquero_Egipcio"));
        Assert.AreEqual(TipoEnemigo.Sacerdote, CrearObservadores.TipoPara("Sacerdote_Meso"));
        Assert.AreEqual(TipoEnemigo.Sacerdote, CrearObservadores.TipoPara("Sacerdote_Egipcio_Mujer"));
    }

    [UnityTest]
    public IEnumerator Sacerdote_PatrullaYLanzaUnHechizoQueGolpea()
    {
        EnemigoHumano e = Crear("Sacerdote_Egipcio", 4f);
        Assert.AreEqual(TipoEnemigo.Sacerdote, e.tipo);
        float x0 = e.transform.position.x;
        float fin = Time.time + 2f;
        float maxDesvio = 0f;
        while (Time.time < fin) { maxDesvio = Mathf.Max(maxDesvio, Mathf.Abs(e.transform.position.x - x0)); yield return null; }
        Assert.Greater(maxDesvio, 0.5f, "el sacerdote patrulla");

        jugador.transform.position = new Vector3(e.transform.position.x + e.Mirada * 4.5f, 1.5f, 0f);   // delante, a media distancia
        ProyectilJefe hechizo = null;
        fin = Time.time + 6f;
        while (Time.time < fin && hechizo == null) { hechizo = Object.FindAnyObjectByType<ProyectilJefe>(); yield return null; }
        Assert.IsNotNull(hechizo, "lanza un hechizo");
        Assert.AreEqual("Hechizo", hechizo.name);
        Assert.AreEqual(Tags.Enemigo, hechizo.tag);
        fin = Time.time + 3f;
        while (Time.time < fin && golpes == 0) yield return null;
        Assert.Greater(golpes, 0, "el hechizo quita una vida");
    }

    [UnityTest]
    public IEnumerator EnJuego_TagEnemigoYVisionFueraDelCuerpo()
    {
        EnemigoHumano e = Crear("Guardia_Meso", 0f);
        yield return null;
        Assert.AreEqual(Tags.Enemigo, e.tag, "chocar con el quita vida y Q lo puede fijar");
        Observador obs = Object.FindAnyObjectByType<Observador>();
        Assert.IsFalse(obs.transform.IsChildOf(e.transform), "la vision no cuelga del cuerpo");
        Assert.IsFalse(ChipDamage.Apply(obs.GetComponent<Collider>(), 1f), "el Pulso no dana al tocar el cono de vision");
        Assert.AreEqual(3f, e.Vida);
    }

    // Recorre toda la plataforma (x -6 a 6), de borde a borde, sin caerse.
    [UnityTest]
    public IEnumerator Lancero_PatrullaDeBordeABorde()
    {
        EnemigoHumano e = Crear("Guardia_Meso", 4f);
        e.velocidadPatrulla = 3f;                                        // la prueba no dura tanto
        float minX = 99f, maxX = -99f;
        float fin = Time.time + 9f;
        while (Time.time < fin)
        {
            minX = Mathf.Min(minX, e.transform.position.x);
            maxX = Mathf.Max(maxX, e.transform.position.x);
            yield return null;
        }
        Assert.IsTrue(e.LimitesListos);
        Assert.AreEqual(-5.4f, e.LimiteIzq, 0.35f, "llega hasta el borde izquierdo");
        Assert.AreEqual(5.4f, e.LimiteDer, 0.35f, "y hasta el derecho");
        Assert.Less(minX, -4.8f, "camina hasta el borde izquierdo");
        Assert.Greater(maxX, 4.8f, "y hasta el derecho");
        Assert.GreaterOrEqual(minX, -5.7f, "no se cae de la plataforma");
        Assert.LessOrEqual(maxX, 5.7f, "no se cae de la plataforma");
        Assert.AreEqual(EnemigoHumano.Estado.Patrulla, e.EstadoActual);
    }

    // Un muro en medio de la plataforma corta el tramo: patrulla de muro a borde.
    [UnityTest]
    public IEnumerator Lancero_SeDetieneEnElMuro()
    {
        var muro = GameObject.CreatePrimitive(PrimitiveType.Cube);
        muro.transform.position = new Vector3(-2f, 1.5f, 0f);
        muro.transform.localScale = new Vector3(0.5f, 3f, 2f);              // cara en x = -1,75
        try
        {
            EnemigoHumano e = Crear("Guardia_Meso", 2f);
            e.velocidadPatrulla = 3f;
            float minX = 99f;
            float fin = Time.time + 5f;
            while (Time.time < fin) { minX = Mathf.Min(minX, e.transform.position.x); yield return null; }
            Assert.Greater(e.LimiteIzq, -1.75f, "no atraviesa el muro");
            Assert.Less(e.LimiteIzq, -0.4f, "pero llega cerca de el");
            Assert.Greater(minX, -1.75f + 0.3f, "su cuerpo no se mete en el muro");
            Assert.Less(minX, -0.4f, "camina hasta el muro");
        }
        finally { Object.Destroy(muro); }
    }

    [UnityTest]
    public IEnumerator Lancero_VeAlJugadorSeAcercaYLoGolpea()
    {
        EnemigoHumano e = Crear("Guardia_Meso", 2f);
        yield return null;
        jugador.transform.position = new Vector3(-2.5f, 1f, 0f);       // delante (mira a -X), fuera del alcance de la lanza
        float fin = Time.time + 5f;
        while (Time.time < fin && golpes == 0) yield return null;
        Assert.Greater(golpes, 0, "la estocada debe quitar una vida");
        Assert.AreEqual(-1, e.Mirada);
    }

    [UnityTest]
    public IEnumerator Lancero_SeVolteaSiElJugadorPasaDetras()
    {
        EnemigoHumano e = Crear("Guardia_Meso", 0f);
        yield return null;
        jugador.transform.position = new Vector3(-1.5f, 1f, 0f);
        yield return Segundos(0.3f);
        jugador.transform.position = new Vector3(1.8f, 1f, 0f);         // detras: lo recuerda y se voltea
        yield return Segundos(0.6f);
        Assert.AreEqual(1, e.Mirada);
    }

    [UnityTest]
    public IEnumerator Arquero_DisparaFlechasQueGolpean()
    {
        EnemigoHumano e = Crear("Arquero_Egipcio", 4f);
        yield return null;
        jugador.transform.position = new Vector3(-1f, 1.5f, 0f);        // a 5 m, dentro del cono
        ProyectilJefe flecha = null;
        float fin = Time.time + 3f;
        while (Time.time < fin && flecha == null) { flecha = Object.FindAnyObjectByType<ProyectilJefe>(); yield return null; }
        Assert.IsNotNull(flecha, "dispara una flecha");
        Assert.AreEqual(Tags.Enemigo, flecha.tag);
        fin = Time.time + 2f;
        while (Time.time < fin && golpes == 0) yield return null;
        Assert.Greater(golpes, 0, "la flecha quita una vida");
        Assert.Less(e.velocidadPatrulla, 1f, "el arquero patrulla despacio");
    }

    [UnityTest]
    public IEnumerator Muere_CaeYDejaDeVigilar()
    {
        EnemigoHumano e = Crear("Guardia_Meso", 0f);
        yield return null;
        Observador obs = Object.FindAnyObjectByType<Observador>();
        e.TakeDamage(1f);
        Assert.IsFalse(e.Muerto);
        e.TakeDamage(2f);
        Assert.IsTrue(e.Muerto);
        Assert.AreNotEqual(Tags.Enemigo, e.tag, "TargetLock ya no lo fija");
        Assert.IsFalse(e.GetComponent<Collider>().enabled, "ya no choca");
        Assert.IsFalse(obs.gameObject.activeSelf, "ya no sube la anomalia");
        yield return null;
    }

    [UnityTest]
    public IEnumerator Aturdido_NoAtaca()
    {
        EnemigoHumano e = Crear("Guardia_Meso", 0f);
        yield return null;
        e.Stun(3f);
        jugador.transform.position = new Vector3(-1.5f, 1f, 0f);
        yield return Segundos(1.5f);
        Assert.AreEqual(EnemigoHumano.Estado.Aturdido, e.EstadoActual);
        Assert.AreEqual(0, golpes);
    }

    // En el nivel 2 el Arquero_1 flotaba a 3,5 m sobre el patio: Insertar lo sube al bloque mas cercano.
    [Test]
    public void Apoyar_SubeAlBloqueMasCercanoSiFlota()
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var bloque = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bloque.transform.position = new Vector3(6f, 1.5f, 0f);
        bloque.transform.localScale = new Vector3(3f, 3f, 2f);              // techo en y = 3
        var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        cap.name = "Arquero_1";
        cap.tag = Tags.Observador;
        cap.transform.position = new Vector3(0f, 5f, 0f);                   // base en 3,5, sin nada debajo
        cap.transform.localScale = new Vector3(1f, 1.5f, 1f);
        Assert.IsTrue(CrearObservadores.Apoyar(cap, escena));
        Assert.AreEqual(6f, cap.transform.position.x, 0.01f);
        Assert.AreEqual(3f, CrearObservadores.BaseMundo(cap), 0.01f);
        Assert.IsFalse(CrearObservadores.Apoyar(cap, escena), "ya apoyado: no se mueve otra vez");
        Object.Destroy(bloque); Object.Destroy(cap);
    }
}
