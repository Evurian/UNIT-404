using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

// Pruebas de Apofis (GDD 8.2): ondas (olas de arena a ras de suelo), mordida, veneno en parabola,
// arena del techo, antorchas.
// Ejecutar: Window > General > Test Runner > EditMode > ApofisTests.
public class ApofisTests
{
    GameObject jugador;
    GameObject objetoJefe;
    int golpesAlJugador;

    void ContarGolpe() { golpesAlJugador++; }

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        // Escena vacia: si otra prueba dejo abierto un nivel, entraria en Play con su jugador y su jefe.
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        golpesAlJugador = 0;
        GameEvents.OnPlayerHit += ContarGolpe;
        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        jugador.name = "JugadorPrueba";
        jugador.tag = Tags.Player;
        jugador.transform.position = new Vector3(-8f, 1f, 0f);
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        GameEvents.OnPlayerHit -= ContarGolpe;
        Object.Destroy(objetoJefe);         // se lleva sus antorchas (OnDestroy)
        Object.Destroy(jugador);
        foreach (ProyectilJefe p in Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None))
            Object.Destroy(p.gameObject);
        foreach (PulseProjectile p in Object.FindObjectsByType<PulseProjectile>(FindObjectsSortMode.None))
            Object.Destroy(p.gameObject);
        yield return null;
        yield return new ExitPlayMode();
    }

    Apofis CrearApofis()
    {
        objetoJefe = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        objetoJefe.name = "ApofisPrueba";
        objetoJefe.transform.position = new Vector3(0f, 3f, 0f);
        objetoJefe.transform.localScale = Vector3.one * 3f;
        return objetoJefe.AddComponent<Apofis>();   // se configura sola en Awake
    }

    static T Ataque<T>(FaseJefe fase, string nombre) where T : AtaqueBase
    {
        return fase.ataques.OfType<T>().FirstOrDefault(a => a.nombre == nombre);
    }

    static IEnumerator Esperar(float segundos)
    {
        float fin = Time.time + segundos;
        while (Time.time < fin) yield return null;
    }

    // Estas pruebas avanzan con el ciclo del editor: un "yield return null" no asegura que haya
    // pasado un Update del juego (Apofis.Update). Esto espera N cuadros reales.
    static IEnumerator CuadrosDelJuego(int n)
    {
        int hasta = Time.frameCount + n;
        float limite = Time.realtimeSinceStartup + 5f;     // si el editor deja de avanzar, que falle y no se cuelgue
        while (Time.frameCount < hasta && Time.realtimeSinceStartup < limite) yield return null;
    }

    static IEnumerator EsperarHasta(System.Func<bool> condicion, float segundos)
    {
        float fin = Time.time + segundos;
        while (!condicion() && Time.time < fin) yield return null;
    }

    // Lleva a Apofis a la fase 2 sin que ataque (para probar las antorchas con calma).
    IEnumerator LlevarALaOscuridad(Apofis a)
    {
        a.pausaAlActivarse = 0f;
        a.tiempoCambioDeFase = 0.1f;
        foreach (AtaqueBase at in a.GetComponents<AtaqueBase>()) at.enabled = false;
        yield return null;

        a.Activar();
        yield return null;
        a.TakeDamage(a.vidaMaxima * 0.6f);
        float limite = Time.time + 3f;
        while (!a.Oscuro && Time.time < limite) yield return null;
        Assert.IsTrue(a.Oscuro, "en la fase 2 apaga las antorchas");
        while (a.Estado == EstadoJefe.CambioDeFase && Time.time < limite) yield return null;
    }

    [UnityTest]
    public IEnumerator Configuracion_SigueElGDD()
    {
        Apofis a = CrearApofis();
        yield return null;

        Assert.AreEqual("Apofis", a.nombreJefe);
        Assert.AreEqual(2, a.fases.Length, "2 fases");
        Assert.AreEqual(0.5f, a.fases[1].empiezaConVida, 0.001f, "la fase 2 empieza a mitad de vida");
        Assert.AreEqual(1, a.faseOscura, "apaga las antorchas en la fase 2");

        var ondas = Ataque<AtaqueBarrido>(a.fases[0], "Ondas por el suelo");
        var mordida = Ataque<AtaqueMordida>(a.fases[0], "Mordida");
        var veneno = Ataque<AtaqueProyectil>(a.fases[0], "Veneno en arco");
        Assert.IsNotNull(ondas, "fase 1: ondas por el suelo");
        Assert.IsNotNull(mordida, "fase 1: mordida");
        Assert.IsNotNull(veneno, "fase 1: escupe veneno");
        Assert.LessOrEqual(ondas.alto, 2f, "la ola es baja: se salta");
        Assert.AreEqual(1, ondas.repeticiones, "dos azotes");
        Assert.Greater(veneno.gravedad, 0f, "el veneno cae en arco");
        Assert.IsNull(a.GetComponent<AtaqueCarga>(), "Apofis ya no salta en ondas");

        var arena = Ataque<AtaqueArea>(a.fases[1], "Arena del techo");
        Assert.IsNotNull(arena, "fase 2: cae arena del techo");
        Assert.AreEqual(2f, a.aturdimientoPorLuz, 0.001f, "la luz lo aturde 2 s");
        Assert.AreEqual(4, a.antorchas.Count(t => t != null), "4 antorchas");
        Assert.IsTrue(a.antorchas.All(t => t.Encendida), "empiezan encendidas");
        Assert.IsNull(a.antorchas[0].transform.parent.parent, "las antorchas se sueltan del jefe (no se mueven con el)");
        Assert.IsNotNull(a.ojos);
    }

    [UnityTest]
    public IEnumerator Veneno_SubeYCaeSobreElJugador()
    {
        Apofis a = CrearApofis();
        yield return null;
        var veneno = Ataque<AtaqueProyectil>(a.fases[0], "Veneno en arco");
        veneno.tiempoAnuncio = 0f;
        veneno.rafagas = 1;
        veneno.proyectilesPorRafaga = 1;

        a.StartCoroutine(veneno.Ejecutar(a, jugador.transform));
        yield return EsperarHasta(() => Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None).Length > 0, 0.5f);
        ProyectilJefe p = Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None).Single();
        float ySalida = p.transform.position.y;
        float yMaxima = ySalida;

        float limite = Time.time + 4f;
        while (golpesAlJugador == 0 && Time.time < limite)
        {
            if (p != null) yMaxima = Mathf.Max(yMaxima, p.transform.position.y);
            yield return null;
        }
        Assert.Greater(yMaxima, ySalida + 1f, "sube antes de caer (parabola)");
        Assert.AreEqual(1, golpesAlJugador, "cae sobre el jugador");
    }

    [UnityTest]
    public IEnumerator Ondas_DosOlasARasDeSueloSinQueApofisSeMueva()
    {
        Apofis a = CrearApofis();
        jugador.transform.position = new Vector3(-8f, 0.5f, 0f);     // en el suelo: le pega
        yield return null;
        var ondas = Ataque<AtaqueBarrido>(a.fases[0], "Ondas por el suelo");
        ondas.tiempoAnuncio = 0f;
        ondas.velocidad = 40f;
        ondas.retrasoRepeticion = 0.1f;

        Vector3 inicio = a.Posicion;
        float movido = 0f;
        bool termino = false;
        a.StartCoroutine(Envolver(ondas.Ejecutar(a, jugador.transform), () => termino = true));
        float limite = Time.time + 4f;
        while (!termino && Time.time < limite)
        {
            movido = Mathf.Max(movido, Vector3.Distance(a.Posicion, inicio));
            yield return null;
        }
        Assert.IsTrue(termino);
        Assert.Less(movido, 0.01f, "Apofis se queda en su sitio (no salta)");
        Assert.AreEqual(2, golpesAlJugador, "dos olas: le pegan las dos si no salta");
    }

    [UnityTest]
    public IEnumerator Ondas_SaltandoSeEsquivan()
    {
        Apofis a = CrearApofis();
        yield return null;
        var ondas = Ataque<AtaqueBarrido>(a.fases[0], "Ondas por el suelo");
        // Base del collider: y = 0 (capsula de 6 m centrada en 3). Por encima del alto + margen no toca.
        jugador.transform.position = new Vector3(-8f, ondas.alto + ondas.margen + 0.5f, 0f);
        ondas.tiempoAnuncio = 0f;
        ondas.velocidad = 40f;
        ondas.retrasoRepeticion = 0.1f;

        bool termino = false;
        a.StartCoroutine(Envolver(ondas.Ejecutar(a, jugador.transform), () => termino = true));
        yield return EsperarHasta(() => termino, 4f);
        Assert.IsTrue(termino);
        Assert.AreEqual(0, golpesAlJugador, "la ola pasa por debajo");
    }

    [UnityTest]
    public IEnumerator Mordida_SeDeslizaPorElSueloMuerdeYVuelve()
    {
        Apofis a = CrearApofis();
        jugador.transform.position = new Vector3(-7f, 1f, 0f);      // dentro del alcance + avance
        yield return null;
        var mordida = Ataque<AtaqueMordida>(a.fases[0], "Mordida");
        mordida.tiempoAnuncio = 0f;
        mordida.velocidadRegreso = 20f;

        Vector3 inicio = a.Posicion;
        float maxAvance = 0f, maxAltura = 0f;
        bool termino = false;
        a.StartCoroutine(Envolver(mordida.Ejecutar(a, jugador.transform), () => termino = true));
        float limite = Time.time + 4f;
        while (!termino && Time.time < limite)
        {
            maxAvance = Mathf.Max(maxAvance, inicio.x - a.Posicion.x);
            maxAltura = Mathf.Max(maxAltura, Mathf.Abs(a.Posicion.y - inicio.y));
            yield return null;
        }
        Assert.IsTrue(termino);
        Assert.AreEqual(mordida.avance, maxAvance, 0.3f, "se desliza hacia el jugador");
        Assert.Less(maxAltura, 0.01f, "sin despegarse del suelo");
        Assert.Less(Vector3.Distance(a.Posicion, inicio), 0.1f, "vuelve reptando a su sitio");
        Assert.AreEqual(1, golpesAlJugador, "muerde una sola vez");
    }

    [UnityTest]
    public IEnumerator Mordida_FueraDeAlcanceNoGolpea()
    {
        Apofis a = CrearApofis();
        yield return null;
        var mordida = Ataque<AtaqueMordida>(a.fases[0], "Mordida");
        jugador.transform.position = new Vector3(-(mordida.alcance + mordida.avance + 3f), 1f, 0f);
        mordida.tiempoAnuncio = 0f;
        mordida.velocidadRegreso = 20f;

        bool termino = false;
        a.StartCoroutine(Envolver(mordida.Ejecutar(a, jugador.transform), () => termino = true));
        yield return EsperarHasta(() => termino, 4f);
        Assert.IsTrue(termino);
        Assert.AreEqual(0, golpesAlJugador);
    }

    static IEnumerator Envolver(IEnumerator rutina, System.Action alTerminar)
    {
        yield return rutina;
        alTerminar();
    }

    [UnityTest]
    public IEnumerator Arena_CaeEnTresZonasYGolpeaAlJugador()
    {
        Apofis a = CrearApofis();
        yield return null;
        var arena = Ataque<AtaqueArea>(a.fases[1], "Arena del techo");
        arena.tiempoAnuncio = 0f;
        arena.tiempoAviso = 0.2f;

        a.StartCoroutine(arena.Ejecutar(a, jugador.transform));
        yield return EsperarHasta(() => GameObject.Find("Area (aviso)") != null, 0.5f);
        int zonas = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name == "Area (aviso)");
        Assert.AreEqual(3, zonas, "3 zonas de arena");

        yield return Esperar(1f);
        Assert.AreEqual(1, golpesAlJugador, "la zona del centro cae sobre el jugador");
        zonas = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name == "Area (aviso)");
        Assert.AreEqual(0, zonas, "las zonas se borran al terminar");
    }

    [UnityTest]
    public IEnumerator Fase2_ApagaLasAntorchasYSoloSeVenLosOjos()
    {
        Apofis a = CrearApofis();
        yield return LlevarALaOscuridad(a);

        Assert.AreEqual(1, a.FaseActual);
        Assert.AreEqual(0, a.AntorchasEncendidas, "todas apagadas");
        Assert.IsFalse(a.CuerpoVisible, "el cuerpo no se ve");
        Assert.IsTrue(a.ojos.activeInHierarchy, "los ojos si");
        Assert.IsTrue(a.ojos.GetComponentsInChildren<Renderer>().All(r => r.enabled));
    }

    [UnityTest]
    public IEnumerator Antorchas_EncenderlasLoAturde2sYLuegoLasApaga()
    {
        Apofis a = CrearApofis();
        yield return LlevarALaOscuridad(a);

        a.antorchas[0].TakeDamage(1f);
        yield return CuadrosDelJuego(2);
        Assert.AreNotEqual(EstadoJefe.Aturdido, a.Estado, "con una sola antorcha no basta");

        a.antorchas[1].TakeDamage(1f);
        yield return CuadrosDelJuego(2);
        Assert.AreEqual(EstadoJefe.Aturdido, a.Estado, "la luz lo aturde");
        Assert.IsTrue(a.Expuesto, "aturdido recibe dano");
        Assert.IsTrue(a.CuerpoVisible, "la luz lo deja a la vista");

        yield return Esperar(1.5f);
        Assert.AreEqual(EstadoJefe.Aturdido, a.Estado, "sigue aturdido antes de los 2 s");

        yield return Esperar(1f);
        Assert.AreNotEqual(EstadoJefe.Aturdido, a.Estado, "a los 2 s se recupera");
        Assert.AreEqual(0, a.AntorchasEncendidas, "y vuelve a apagarlas");
        Assert.IsFalse(a.CuerpoVisible);
    }

    [UnityTest]
    public IEnumerator Antorcha_SeEnciendeConUnDisparoDePulso()
    {
        Apofis a = CrearApofis();
        yield return null;
        Antorcha t = a.antorchas[0];
        t.Apagar();
        // Que el collider de la antorcha (recien creada y soltada del jefe) ya este en la fisica.
        Physics.SyncTransforms();
        yield return new WaitForFixedUpdate();
        yield return null;

        // Spawn borra el collider de la esfera del Pulso con Destroy (diferido). Creado desde esta
        // corrutina, el Pulso daria su primer paso con ese collider aun vivo y chocaria consigo
        // mismo; en el juego no pasa porque se crea en el Update del jugador. Se espera un cuadro.
        PulseProjectile pulso = PulseProjectile.Spawn(t.transform.position + Vector3.left * 4f, Vector3.right, 1f,
                                                      jugador.transform, null, true);
        pulso.enabled = false;
        yield return null;
        pulso.enabled = true;

        float limite = Time.time + 1f;
        while (!t.Encendida && Time.time < limite) yield return null;
        Assert.IsTrue(t.Encendida, "el Pulso enciende la antorcha (IDamageable)");
        Assert.IsTrue(t.luz.enabled && t.llama.activeSelf);
    }

    [UnityTest]
    public IEnumerator Reinicio_VuelveLaLuz()
    {
        Apofis a = CrearApofis();
        yield return LlevarALaOscuridad(a);

        a.Reiniciar();                                  // el jugador reaparecio
        yield return CuadrosDelJuego(2);
        Assert.IsFalse(a.Oscuro);
        Assert.AreEqual(4, a.AntorchasEncendidas, "antorchas encendidas otra vez");
        Assert.IsTrue(a.CuerpoVisible);
        Assert.AreEqual(0, a.FaseActual);
    }

    // ---------------------------------------------------------------- prefab

    [Test]
    public void Prefab_ExisteYEsUnJefeConfigurado()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante2/Prefabs/Apofis.prefab");
        Assert.IsNotNull(prefab, "falta el prefab: menu UNIT-404 > Integrante 2 > Crear prefabs de jefes");
        Assert.IsTrue(prefab.CompareTag(Tags.Jefe));
        Apofis a = prefab.GetComponent<Apofis>();
        Assert.IsNotNull(a);
        Assert.AreEqual(2, a.fases.Length);
        Assert.IsTrue(a.fases.All(f => f.ataques.All(x => x != null)), "los ataques de las fases estan en el prefab");
        Assert.AreEqual(4, a.antorchas.Count(t => t != null && t.transform.IsChildOf(prefab.transform)));
        Assert.IsTrue(a.ojos != null || (a.ojosModelo != null && a.ojosModelo.Length == 2),
                      "ojos de prueba o del modelo (lo unico que se ve a oscuras)");
        Assert.IsTrue(prefab.GetComponentsInChildren<Renderer>(true).All(r => r.sharedMaterial != null &&
                      AssetDatabase.Contains(r.sharedMaterial)), "materiales guardados como asset (si no, salen rosas)");
    }

    [UnityTest]
    public IEnumerator PrefabConModelo_MiraALaIzquierdaYASusOjosNoSeLosTragaLaOscuridad()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante2/Prefabs/Apofis.prefab");
        Assert.IsNotNull(prefab);
        if (prefab.transform.Find("Modelo") == null)
            Assert.Ignore("El prefab aun usa la capsula de prueba: falta el modelo (Configurar modelo > Apofis).");

        objetoJefe = (GameObject)Object.Instantiate(prefab, new Vector3(0f, 3f, 0f), Quaternion.identity);
        Apofis a = objetoJefe.GetComponent<Apofis>();
        Transform modelo = objetoJefe.transform.Find("Modelo");
        yield return null;

        Assert.IsNull(objetoJefe.GetComponent<MeshRenderer>(), "la capsula de prueba ya no se ve");
        Animator anim = modelo.GetComponent<Animator>();
        Assert.IsNotNull(anim.runtimeAnimatorController, "el Animator tiene el controller con el Idle");
        Assert.IsTrue(a.cuerpo != null && a.cuerpo.transform.IsChildOf(modelo), "el cuerpo es una malla del modelo");
        Assert.AreEqual(2, a.ojosModelo.Length);
        Assert.IsTrue(a.ojosModelo.All(r => r != null && r.transform.IsChildOf(modelo)));

        // Mira hacia la izquierda (la arena queda a su izquierda): los ojos, a la izquierda del jefe.
        float ojosX = a.ojosModelo.Average(r => r.bounds.center.x);
        Assert.Less(ojosX, a.Posicion.x - 0.5f, "la cabeza apunta hacia -X");

        // A oscuras se ocultan el cuerpo y las puas, pero no los ojos.
        a.pausaAlActivarse = 0f;
        yield return LlevarALaOscuridad(a);
        Assert.IsFalse(a.CuerpoVisible);
        Assert.IsTrue(a.ojosModelo.All(r => r.enabled), "los ojos siguen visibles");
        Assert.IsTrue(modelo.GetComponentsInChildren<Renderer>().Where(r => !a.EsOjo(r)).All(r => !r.enabled),
                      "todo lo demas del modelo se oculta");
    }
}
