using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

// Pruebas de Cronos (GDD 8.3): reloj expuesto, ataques con eco y zonas de tiempo.
// Ejecutar: Window > General > Test Runner > EditMode > CronosTests.
public class CronosTests
{
    // Cuenta cuantas veces golpea (para probar el eco sin depender de un ataque concreto).
    class AtaqueContador : AtaqueBase
    {
        public int golpes;
        public float[] momentos = new float[4];
        protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
        {
            if (golpes < momentos.Length) momentos[golpes] = Time.time;
            golpes++;
            yield break;
        }
    }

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
        jugador.transform.position = new Vector3(-10f, 1f, 0f);
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        GameEvents.OnPlayerHit -= ContarGolpe;
        Object.Destroy(objetoJefe);              // se lleva sus zonas (OnDestroy)
        Object.Destroy(jugador);
        foreach (ProyectilJefe p in Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None))
            Object.Destroy(p.gameObject);
        foreach (ZonaLenta z in Object.FindObjectsByType<ZonaLenta>(FindObjectsSortMode.None))
            Object.Destroy(z.gameObject);
        yield return null;
        yield return new ExitPlayMode();
    }

    Cronos CrearCronos()
    {
        objetoJefe = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        objetoJefe.name = "CronosPrueba";
        objetoJefe.transform.position = new Vector3(0f, 3.5f, 0f);
        objetoJefe.transform.localScale = new Vector3(3f, 3.5f, 3f);
        return objetoJefe.AddComponent<Cronos>();   // se configura sola en Awake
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

    // Un "yield return null" no asegura un Update del juego (ver ApofisTests).
    static IEnumerator CuadrosDelJuego(int n)
    {
        int hasta = Time.frameCount + n;
        float limite = Time.realtimeSinceStartup + 5f;
        while (Time.frameCount < hasta && Time.realtimeSinceStartup < limite) yield return null;
    }

    static IEnumerator EsperarHasta(System.Func<bool> condicion, float segundos)
    {
        float fin = Time.time + segundos;
        while (!condicion() && Time.time < fin) yield return null;
    }

    static Color ColorDe(Renderer r)
    {
        var b = new MaterialPropertyBlock();
        r.GetPropertyBlock(b);
        return b.GetColor("_BaseColor");
    }

    [UnityTest]
    public IEnumerator Configuracion_SigueElGDD()
    {
        Cronos c = CrearCronos();
        yield return null;

        Assert.AreEqual("Cronos", c.nombreJefe);
        Assert.AreEqual(2, c.fases.Length, "2 fases");
        Assert.AreEqual(0.5f, c.fases[1].empiezaConVida, 0.001f, "la fase 2 empieza a mitad de vida");
        Assert.IsFalse(c.soloRecibeDanoEnCastigo, "recibe dano en todo momento (salvo en el cambio de fase)");
        Assert.AreEqual(2f, c.danoExpuesto, 0.001f, "y el doble con el reloj expuesto");

        var barrido = Ataque<AtaqueBarrido>(c.fases[0], "Coz de arena");
        var columnas = Ataque<AtaqueProyectil>(c.fases[0], "Columnas");
        Assert.IsNotNull(barrido, "fase 1: coz de arena (el barrido de hoz del GDD)");
        Assert.IsNotNull(columnas, "fase 1: arroja columnas");
        Assert.IsFalse(barrido.apuntarAlJugador, "la arena va por el suelo: se salta");
        Assert.AreEqual(2f, barrido.ventanaCastigo, 0.001f, "tras la coz jadea 2 s con el reloj a la vista");
        Assert.Greater(barrido.ventanaCastigo, columnas.ventanaCastigo, "el castigo grande es tras la coz");
        var per = c.GetComponent<PersecucionJefe>();
        Assert.IsNotNull(per, "nivel 3D: camina hacia el jugador entre ataques");
        Assert.AreEqual(Cronos.VelocidadCaminar, per.velocidad, 0.001f);
        Assert.AreEqual(PrimitiveType.Cylinder, columnas.formaPrueba);
        Assert.Greater(columnas.gravedad, 0f, "las columnas caen en arco");

        Assert.IsNotNull(Ataque<AtaqueZonaLenta>(c.fases[1], "Zonas de tiempo"), "fase 2: zonas lentas");
        Assert.IsTrue(c.fases[1].ataques.Where(a => !(a is AtaqueZonaLenta)).All(a => a.repeticiones >= 1),
                      "fase 2: repite sus ataques con retraso");
        Assert.IsTrue(c.fases[0].ataques.All(a => a.repeticiones == 0), "fase 1: sin eco");
        Assert.IsNotNull(c.reloj, "reloj de arena en el pecho");
    }

    [UnityTest]
    public IEnumerator Reloj_DanoSiempreYDobleConElRelojExpuesto()
    {
        Cronos c = CrearCronos();
        c.pausaAlActivarse = 0f;
        yield return null;
        var barrido = Ataque<AtaqueBarrido>(c.fases[0], "Coz de arena");
        foreach (AtaqueBase a in c.GetComponents<AtaqueBase>()) a.enabled = a == barrido;
        barrido.tiempoAnuncio = 0.05f;
        barrido.velocidad = 200f;
        c.fases[0].pausaEntreAtaques = 5f;

        c.Activar();
        yield return CuadrosDelJuego(2);
        c.TakeDamage(10f);
        Assert.AreEqual(c.vidaMaxima - 10f, c.Vida, 0.001f, "con el reloj cubierto tambien recibe dano");
        Assert.IsFalse(c.RelojExpuesto);

        yield return EsperarHasta(() => c.Estado == EstadoJefe.Castigo, 3f);
        Assert.AreEqual(EstadoJefe.Castigo, c.Estado, "tras el barrido queda en castigo");
        yield return CuadrosDelJuego(2);
        Assert.IsTrue(c.RelojExpuesto, "el reloj queda expuesto");
        Color brillo = ColorDe(c.reloj);   // pasa por espacio lineal: comparar con tolerancia
        Assert.Less(Mathf.Abs(brillo.r - c.relojExpuesto.r) + Mathf.Abs(brillo.g - c.relojExpuesto.g)
                    + Mathf.Abs(brillo.b - c.relojExpuesto.b), 0.01f, "y brilla");

        float antes = c.Vida;
        c.TakeDamage(10f);
        Assert.AreEqual(antes - 20f, c.Vida, 0.001f, "con el reloj expuesto recibe el doble");

        yield return Esperar(2.2f);
        yield return CuadrosDelJuego(2);
        Assert.AreNotEqual(EstadoJefe.Castigo, c.Estado, "a los 2 s se recupera de la coz");
        Assert.IsFalse(c.RelojExpuesto);
    }

    [UnityTest]
    public IEnumerator Eco_RepiteElGolpeConRetrasoYSinAnuncio()
    {
        objetoJefe = new GameObject("JefeEco");
        JefeBase jefe = objetoJefe.AddComponent<JefeBase>();
        AtaqueContador ataque = objetoJefe.AddComponent<AtaqueContador>();
        ataque.tiempoAnuncio = 0.1f;
        ataque.repeticiones = 2;
        ataque.retrasoRepeticion = 0.4f;
        yield return null;

        float inicio = Time.time;
        yield return ataque.Ejecutar(jefe, jugador.transform);
        Assert.AreEqual(3, ataque.golpes, "el golpe y 2 repeticiones");
        Assert.GreaterOrEqual(ataque.momentos[1] - ataque.momentos[0], 0.35f, "la repeticion llega con retraso");
        Assert.GreaterOrEqual(ataque.momentos[2] - ataque.momentos[1], 0.35f);
        Assert.Less(Time.time - inicio, 0.1f + 0.4f * 2f + 0.5f, "las repeticiones no se vuelven a anunciar");
    }

    [UnityTest]
    public IEnumerator Zonas_TresAlrededorDelJugadorYDesaparecen()
    {
        Cronos c = CrearCronos();
        yield return null;
        var zonas = Ataque<AtaqueZonaLenta>(c.fases[1], "Zonas de tiempo");
        zonas.tiempoAnuncio = 0f;
        zonas.duracion = 0.8f;

        c.StartCoroutine(zonas.Ejecutar(c, jugador.transform));
        yield return EsperarHasta(() => ZonaLenta.Activas.Count > 0, 0.5f);
        Assert.AreEqual(3, ZonaLenta.Activas.Count, "3 zonas");
        Assert.IsTrue(ZonaLenta.Activas.Any(z => Vector3.Distance(z.transform.position, jugador.transform.position) < 0.01f),
                      "una sobre el jugador");
        Assert.IsTrue(ZonaLenta.Activas.All(z => z.Dueno == c.transform));

        yield return Esperar(1.2f);
        Assert.AreEqual(0, ZonaLenta.Activas.Count, "desaparecen solas");
    }

    [UnityTest]
    public IEnumerator ZonaLenta_FrenaAlJugadorDentroYNoFuera()
    {
        Rigidbody rb = jugador.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearDamping = 0f;
        jugador.transform.position = Vector3.zero;

        var testigo = GameObject.CreatePrimitive(PrimitiveType.Cube);   // mismo cuerpo, fuera de la zona
        testigo.tag = Tags.Player;
        testigo.transform.position = new Vector3(0f, 50f, 0f);
        Rigidbody rbTestigo = testigo.AddComponent<Rigidbody>();
        rbTestigo.useGravity = false;
        rbTestigo.linearDamping = 0f;

        ZonaLenta.Crear(Vector3.zero, 20f, 4f, 5f, Color.clear, null);
        yield return new WaitForFixedUpdate();
        rb.linearVelocity = new Vector3(3f, 0f, 0f);
        rbTestigo.linearVelocity = new Vector3(3f, 0f, 0f);

        yield return Esperar(0.5f);
        float dentro = rb.linearVelocity.magnitude;
        float fuera = rbTestigo.linearVelocity.magnitude;
        Object.Destroy(testigo);
        Assert.Less(dentro, 1f, "dentro de la zona se frena");
        Assert.Greater(fuera, 2.9f, "fuera sigue igual");
    }

    [UnityTest]
    public IEnumerator Reinicio_BorraLasZonas()
    {
        Cronos c = CrearCronos();
        c.pausaAlActivarse = 0f;
        foreach (AtaqueBase a in c.GetComponents<AtaqueBase>()) a.enabled = false;
        yield return null;
        c.Activar();
        ZonaLenta.Crear(jugador.transform.position, 3f, 4f, 30f, Color.clear, c.transform);
        ZonaLenta.Crear(jugador.transform.position + Vector3.right * 8f, 3f, 4f, 30f, Color.clear, c.transform);
        yield return CuadrosDelJuego(2);
        Assert.AreEqual(2, ZonaLenta.Activas.Count);

        c.Reiniciar();                                  // el jugador reaparecio
        yield return CuadrosDelJuego(3);
        Assert.AreEqual(0, ZonaLenta.Activas.Count, "las zonas no sobreviven al reinicio");
    }

    // ---------------------------------------------------------------- prefab

    [Test]
    public void Prefab_ExisteYEsUnJefeConfigurado()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante2/Prefabs/Cronos.prefab");
        Assert.IsNotNull(prefab, "falta el prefab: menu UNIT-404 > Integrante 2 > Crear prefabs de jefes");
        Assert.IsTrue(prefab.CompareTag(Tags.Jefe));
        Cronos c = prefab.GetComponent<Cronos>();
        Assert.IsNotNull(c);
        Assert.AreEqual(2, c.fases.Length);
        Assert.IsTrue(c.fases.All(f => f.ataques.All(a => a != null)), "los ataques de las fases estan en el prefab");
        Assert.IsNotNull(c.reloj);
        Assert.IsTrue(prefab.GetComponentsInChildren<Renderer>(true).All(r => r.sharedMaterial != null &&
                      AssetDatabase.Contains(r.sharedMaterial)), "materiales guardados como asset (si no, salen rosas)");
    }

    [UnityTest]
    public IEnumerator PrefabConModelo_AnimadoConRelojEnElPechoYCrinTransparente()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante2/Prefabs/Cronos.prefab");
        Assert.IsNotNull(prefab);
        Transform modeloPrefab = prefab.transform.Find("Modelo");
        if (modeloPrefab == null)
            Assert.Ignore("El prefab aun usa la capsula de prueba: falta el modelo (Configurar modelo > Cronos).");

        // Materiales (en el prefab: en la instancia JefeBase copia el del cuerpo para sus destellos).
        Cronos cp = prefab.GetComponent<Cronos>();
        foreach (Renderer r in modeloPrefab.GetComponentsInChildren<Renderer>())
        {
            Assert.IsTrue(AssetDatabase.Contains(r.sharedMaterial), r.name + ": material guardado como asset");
            if (r == cp.reloj) Assert.AreEqual("Cronos_Reloj", r.sharedMaterial.name, "el reloj, sin luz y pintado por script");
            else if (r.name == "Cronus_Crin" || r.name == "Cronus_Cola")
            {
                Assert.AreEqual("Cronus_Arena_Atlas", r.sharedMaterial.name);
                Assert.GreaterOrEqual(r.sharedMaterial.renderQueue, 3000, "crin y cola de arena: transparentes");
            }
            else Assert.AreEqual("Cronus_Atlas", r.sharedMaterial.name, r.name);
        }

        objetoJefe = (GameObject)Object.Instantiate(prefab, new Vector3(0f, 3.5f, 0f), Quaternion.identity);
        Cronos c = objetoJefe.GetComponent<Cronos>();
        Transform modelo = objetoJefe.transform.Find("Modelo");
        yield return null;

        Assert.IsNull(objetoJefe.GetComponent<MeshRenderer>(), "la capsula de prueba ya no se ve");
        Assert.IsNotNull(objetoJefe.GetComponent<Collider>(), "el collider del jefe se conserva");
        Animator anim = modelo.GetComponent<Animator>();
        Assert.IsNotNull(anim.runtimeAnimatorController, "el Animator tiene el controller con el Idle");
        Assert.IsFalse(anim.applyRootMotion);
        Assert.IsNotNull(modelo.GetComponent<AnimacionJefe>());
        Assert.IsTrue(c.cuerpo != null && c.cuerpo.transform.IsChildOf(modelo), "el cuerpo es una malla del modelo");

        // El reloj es el del modelo, en su hueso del pecho, y sin la pieza de prueba.
        Assert.AreEqual("Cronus_Reloj", c.reloj.name);
        Assert.AreEqual("reloj", c.reloj.transform.parent.name);
        Assert.AreEqual("chest", c.reloj.transform.parent.parent.name);
        Assert.IsNull(objetoJefe.transform.Find("Reloj"), "sin el cilindro de prueba");
        var bloque = new MaterialPropertyBlock();
        c.reloj.GetPropertyBlock(bloque);
        Color pintado = bloque.GetColor("_BaseColor");
        Assert.Less(Mathf.Abs(pintado.r - c.relojCubierto.r) + Mathf.Abs(pintado.g - c.relojCubierto.g) +
                    Mathf.Abs(pintado.b - c.relojCubierto.b), 0.01f, "empieza cubierto");

        // Mira hacia la izquierda: el pecho (reloj) queda a la izquierda del centro del jefe.
        Assert.Less(c.reloj.bounds.center.x, c.Posicion.x - 0.5f, "el pecho apunta hacia -X");
    }
}
