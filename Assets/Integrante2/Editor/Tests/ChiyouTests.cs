using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

// Pruebas de Chiyou (GDD 8.4): combinaciones de armas que brillan, niebla y castigo.
// Ejecutar: Window > General > Test Runner > EditMode > ChiyouTests.
public class ChiyouTests
{
    // Golpe que anota en que orden se ejecuta (para probar la combinacion sin ataques reales).
    class GolpePrueba : AtaqueBase
    {
        public List<string> registro;
        protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
        {
            registro.Add(nombre);
            yield break;
        }
    }

    GameObject jugador;
    GameObject objetoJefe;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        // Escena vacia: si otra prueba dejo abierto un nivel, entraria en Play con su jugador y su jefe.
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        jugador.name = "JugadorPrueba";
        jugador.tag = Tags.Player;
        jugador.transform.position = new Vector3(-12f, 1f, 0f);
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        Object.Destroy(objetoJefe);              // se lleva su niebla (OnDestroy)
        Object.Destroy(jugador);
        yield return null;
        yield return new ExitPlayMode();
    }

    Chiyou CrearChiyou()
    {
        objetoJefe = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        objetoJefe.name = "ChiyouPrueba";
        objetoJefe.transform.position = new Vector3(0f, 3.5f, 0f);
        objetoJefe.transform.localScale = new Vector3(3f, 3.5f, 3f);
        return objetoJefe.AddComponent<Chiyou>();   // se configura sola en Awake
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

    static bool Brilla(Renderer r)
    {
        var b = new MaterialPropertyBlock();
        r.GetPropertyBlock(b);
        return !b.isEmpty;
    }

    // Lleva a Chiyou a la fase 2 sin que ataque.
    IEnumerator LlevarALaNiebla(Chiyou c)
    {
        c.pausaAlActivarse = 0f;
        c.tiempoCambioDeFase = 0.1f;
        c.usaPostura = false;                        // el golpe grande no debe quebrarlo (pruebas de la niebla)
        foreach (AtaqueBase a in c.GetComponents<AtaqueBase>()) a.enabled = false;
        yield return null;

        c.Activar();
        yield return CuadrosDelJuego(1);
        c.TakeDamage(c.vidaMaxima * 0.6f);
        yield return EsperarHasta(() => c.EnNiebla, 3f);
        Assert.IsTrue(c.EnNiebla, "en la fase 2 levanta la niebla");
        yield return EsperarHasta(() => c.Estado != EstadoJefe.CambioDeFase, 3f);
        yield return CuadrosDelJuego(2);
    }

    [UnityTest]
    public IEnumerator Configuracion_SigueElGDD()
    {
        Chiyou c = CrearChiyou();
        yield return null;

        Assert.AreEqual("Chiyou", c.nombreJefe);
        Assert.AreEqual(2, c.fases.Length, "2 fases");
        Assert.AreEqual(0.5f, c.fases[1].empiezaConVida, 0.001f, "la fase 2 empieza a mitad de vida");
        Assert.AreEqual(1, c.faseNiebla, "la niebla llega en la fase 2");
        Assert.IsFalse(c.soloRecibeDanoEnCastigo, "recibe dano en todo momento (salvo en el cambio de fase)");
        Assert.AreEqual(14f, c.GetComponents<AtaqueCarga>().First(a => a.nombre == "Embestida").velocidad, 0.01f, "embestida a 14 m/s");

        foreach (FaseJefe f in c.fases)
            foreach (AtaqueBase a in f.ataques)
            {
                var combo = a as AtaqueCombinacion;
                Assert.IsNotNull(combo, a.nombre + ": cada ataque es una combinacion");
                Assert.GreaterOrEqual(combo.golpes.Length, 2, combo.nombre + ": al menos 2 golpes");
                Assert.AreEqual(2f, combo.ventanaCastigo, 0.001f, "clava el hacha y queda expuesto 2 s");
                Assert.IsTrue(combo.golpes.All(g => g.arma == c.hacha), combo.nombre + ": cada golpe lo anuncia el hacha");
            }

        var golpes = c.fases[0].ataques.Cast<AtaqueCombinacion>().SelectMany(x => x.golpes).Distinct().ToArray();
        CollectionAssert.AreEquivalent(new[] { "Embestida", "Hachazo", "Tajo" }, golpes.Select(g => g.nombre).ToArray(),
                                       "tres golpes con el hacha");
        Assert.AreEqual(3, golpes.Select(g => g.colorAnuncio).Distinct().Count(),
                        "cada golpe brilla de un color distinto: con una sola arma, el color dice cual viene");
        Assert.IsInstanceOf<AtaqueCarga>(golpes.First(g => g.nombre == "Embestida"));
        Assert.IsInstanceOf<AtaqueArea>(golpes.First(g => g.nombre == "Hachazo"));
        Assert.IsInstanceOf<AtaqueBarrido>(golpes.First(g => g.nombre == "Tajo"));
        Assert.AreEqual(1, c.GetComponentsInChildren<Renderer>(true).Count(r => r.name == "Hacha"), "una sola arma");
        Assert.IsNull(c.transform.Find("Lanza"));
        Assert.IsNull(c.transform.Find("Espada"));
        // Alivio 2026-12-03: en la niebla los anuncios no se acortan y no hay doble embestida.
        Assert.IsTrue(c.fases[1].ataques.Cast<AtaqueCombinacion>().All(x => Mathf.Approximately(x.escalaAnuncioGolpes, 1f)),
                      "en la niebla los anuncios duran lo mismo que en la fase 1");
        Assert.IsFalse(c.fases.SelectMany(f => f.ataques).Cast<AtaqueCombinacion>().Any(x => x.golpes.Count(g => g.nombre == "Embestida") > 1),
                       "ninguna combinacion con dos embestidas");
        Assert.IsTrue(c.usaPostura, "Chiyou tiene barra de postura");
        Assert.AreEqual(2f, c.danoQuebrado, 0.001f, "quebrado recibe dano doble");
        CollectionAssert.Contains(c.GetComponents<AtaqueBarrido>().First(a => a.nombre == "Tajo").obstaculos, "Mastil",
                                  "el tajo se rompe contra los mastiles");
    }

    // ---------------------------------------------------------------- postura

    [UnityTest]
    public IEnumerator Postura_LlenaLoQuiebraConDanoDobleYLuegoSigue()
    {
        Chiyou c = CrearChiyou();
        c.pausaAlActivarse = 0.3f;
        c.tiempoQuebrado = 1f;
        yield return null;
        c.Activar();
        yield return EsperarHasta(() => c.Estado == EstadoJefe.Atacando, 5f);

        for (int i = 0; i < 9; i++) c.TakeDamage(2f);
        Assert.AreEqual(EstadoJefe.Atacando, c.Estado, "con 18 de 20 aun no se quiebra");
        Assert.AreEqual(0.9f, c.PosturaNormalizada, 0.01f);

        c.TakeDamage(2f);
        Assert.AreEqual(EstadoJefe.Quebrado, c.Estado, "postura llena: quebrado");
        Assert.IsNull(c.AtaqueEnCurso, "el ataque en curso se corta");
        Assert.IsTrue(c.Expuesto, "quebrado queda expuesto");

        float v = c.Vida;
        c.TakeDamage(1f);
        Assert.AreEqual(v - 2f, c.Vida, 0.001f, "quebrado recibe el doble");
        c.Stun(1f);
        Assert.AreEqual(EstadoJefe.Quebrado, c.Estado, "la onda de eco no corta el quebrado");

        yield return EsperarHasta(() => c.Estado != EstadoJefe.Quebrado, 3f);
        Assert.AreNotEqual(EstadoJefe.Quebrado, c.Estado, "se levanta al acabar tiempoQuebrado");
        Assert.AreEqual(0f, c.PosturaNormalizada, 0.001f, "la postura vuelve a cero");
        v = c.Vida;
        c.TakeDamage(1f);
        Assert.AreEqual(v - 1f, c.Vida, 0.001f, "ya no recibe dano doble");
        yield return EsperarHasta(() => c.Estado == EstadoJefe.Atacando, 5f);
        Assert.AreEqual(EstadoJefe.Atacando, c.Estado, "vuelve a atacar");
    }

    [UnityTest]
    public IEnumerator Postura_BajaSiNoLeGolpeanYSeVaciaAlReiniciar()
    {
        Chiyou c = CrearChiyou();
        c.pausaAlActivarse = 5f;                     // quieto: solo cuenta la postura
        c.esperaRecuperarPostura = 0.3f;
        c.recuperacionPostura = 10f;
        yield return null;
        c.Activar();
        c.TakeDamage(5f);
        Assert.AreEqual(5f, c.Postura, 0.01f);
        yield return Esperar(0.2f);
        Assert.AreEqual(5f, c.Postura, 0.01f, "durante la espera no baja");
        yield return Esperar(0.6f);
        Assert.AreEqual(0f, c.Postura, 0.01f, "pasada la espera baja sola");

        c.TakeDamage(8f);
        c.Reiniciar();
        Assert.AreEqual(0f, c.Postura, 0.01f, "al reiniciar la pelea la postura vuelve a cero");
    }

    [UnityTest]
    public IEnumerator Postura_BarraDeVidaMuestraLaPosturaYQuebrado()
    {
        Chiyou c = CrearChiyou();
        c.pausaAlActivarse = 5f;
        c.tiempoQuebrado = 2f;
        var barra = objetoJefe.AddComponent<BarraVidaJefe>();
        yield return null;
        Assert.IsTrue(barra.PosturaVisible, "Chiyou tiene barra de postura");
        c.Activar();
        c.TakeDamage(10f);
        yield return CuadrosDelJuego(2);
        Assert.AreEqual(0.5f, barra.FraccionPostura, 0.02f, "la barra muestra la postura");
        c.TakeDamage(10f);
        yield return CuadrosDelJuego(2);
        Assert.AreEqual(EstadoJefe.Quebrado, c.Estado);
        Assert.IsTrue(barra.MarcaVulnerable);
        Assert.AreEqual("QUEBRADO", barra.TextoVulnerable);
        Assert.Greater(barra.FraccionPostura, 0.8f, "recien quebrado la barra esta casi llena");
        yield return Esperar(1f);
        Assert.Less(barra.FraccionPostura, 0.7f, "y se vacia mientras dura");
    }

    [UnityTest]
    public IEnumerator Combinacion_GolpesEnOrdenYCadaArmaBrillaEnSuAnuncio()
    {
        objetoJefe = new GameObject("JefeCombo");
        JefeBase jefe = objetoJefe.AddComponent<JefeBase>();
        var registro = new List<string>();
        Renderer[] armas = new Renderer[2];
        GolpePrueba[] golpes = new GolpePrueba[2];
        for (int i = 0; i < 2; i++)
        {
            GameObject arma = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arma.transform.SetParent(objetoJefe.transform);
            armas[i] = arma.GetComponent<Renderer>();
            golpes[i] = objetoJefe.AddComponent<GolpePrueba>();
            golpes[i].nombre = "golpe" + i;
            golpes[i].registro = registro;
            golpes[i].arma = armas[i];
            golpes[i].tiempoAnuncio = 0.4f;
        }
        var combo = objetoJefe.AddComponent<AtaqueCombinacion>();
        combo.tiempoAnuncio = 0f;
        combo.golpes = golpes;
        combo.escalaAnuncioGolpes = 0.5f;            // 0.2 s por golpe
        yield return null;

        bool fin = false;
        jefe.StartCoroutine(Envolver(combo.Ejecutar(jefe, jugador.transform), () => fin = true));
        yield return EsperarHasta(() => golpes[0].Anunciando, 0.5f);
        Assert.IsTrue(Brilla(armas[0]), "brilla el arma del primer golpe");
        Assert.IsFalse(Brilla(armas[1]), "la del segundo todavia no");

        yield return EsperarHasta(() => golpes[1].Anunciando, 1f);
        Assert.IsFalse(Brilla(armas[0]), "la primera deja de brillar al golpear");
        Assert.IsTrue(Brilla(armas[1]));

        float limite = Time.time + 2f;
        while (!fin && Time.time < limite) yield return null;
        Assert.IsTrue(fin);
        CollectionAssert.AreEqual(new[] { "golpe0", "golpe1" }, registro, "en orden");
        Assert.IsFalse(Brilla(armas[1]));
    }

    static IEnumerator Envolver(IEnumerator rutina, System.Action alTerminar)
    {
        yield return rutina;
        alTerminar();
    }

    [UnityTest]
    public IEnumerator Fase2_LevantaLaNieblaYElCuerpoNoSeVe()
    {
        Chiyou c = CrearChiyou();
        yield return LlevarALaNiebla(c);

        Assert.IsNotNull(c.Niebla, "niebla en la arena");
        Assert.IsFalse(c.CuerpoVisible, "dentro de la niebla no se le ve");
        Assert.IsFalse(c.hacha.enabled, "ni el hacha (sin anuncio)");
    }

    [UnityTest]
    public IEnumerator Niebla_SoloSeVeElHachaCuandoAnuncia()
    {
        Chiyou c = CrearChiyou();
        yield return LlevarALaNiebla(c);

        AtaqueBase hachazo = c.GetComponents<AtaqueBase>().First(a => a.nombre == "Hachazo");
        hachazo.enabled = true;
        hachazo.tiempoAnuncio = 1f;
        c.StartCoroutine(hachazo.Ejecutar(c, jugador.transform));
        yield return EsperarHasta(() => hachazo.Anunciando, 0.5f);
        yield return CuadrosDelJuego(2);

        Assert.IsTrue(c.hacha.enabled, "el hacha brilla en la niebla");
        Assert.IsFalse(c.CuerpoVisible, "el cuerpo no");
    }

    [UnityTest]
    public IEnumerator Castigo_TrasLaCombinacionQuedaExpuestoYSeLeVe()
    {
        Chiyou c = CrearChiyou();
        yield return LlevarALaNiebla(c);

        // Una sola combinacion rapida (hachazo y embestida) para llegar pronto a la ventana de castigo.
        var combo = c.fases[1].ataques.Cast<AtaqueCombinacion>().First(x => x.nombre.StartsWith("Hachazo y embestida"));
        foreach (AtaqueBase g in combo.golpes) { g.enabled = true; g.tiempoAnuncio = 0.1f; }
        combo.tiempoAnuncio = 0.05f;
        combo.enabled = true;
        yield return EsperarHasta(() => c.Estado == EstadoJefe.Castigo, 5f);
        Assert.AreEqual(EstadoJefe.Castigo, c.Estado, "tras la combinacion queda en castigo");
        yield return CuadrosDelJuego(2);
        Assert.IsTrue(c.CuerpoVisible, "expuesto se le ve en la niebla");
        Assert.IsTrue(c.hacha.enabled, "con el hacha clavada");

        float vida = c.Vida;
        c.TakeDamage(5f);
        Assert.AreEqual(vida - 5f, c.Vida, 0.001f, "expuesto recibe dano");
    }

    [UnityTest]
    public IEnumerator Reinicio_DisipaLaNiebla()
    {
        Chiyou c = CrearChiyou();
        yield return LlevarALaNiebla(c);
        GameObject niebla = c.Niebla;

        c.Reiniciar();                                  // el jugador reaparecio
        yield return CuadrosDelJuego(3);
        Assert.IsFalse(c.EnNiebla);
        Assert.IsTrue(niebla == null, "la niebla se borra");
        Assert.IsTrue(c.CuerpoVisible && c.hacha.enabled, "todo vuelve a verse");
    }

    // ---------------------------------------------------------------- tajo apuntado

    int golpesAlJugador;
    void ContarGolpe() { golpesAlJugador++; }

    // Solo el Tajo, con anuncio corto, contra el jugador donde este. alSoltar se llama justo
    // despues de que sale la onda.
    IEnumerator LanzarTajo(Chiyou c, System.Action alSoltar)
    {
        var tajo = c.GetComponents<AtaqueBarrido>().First(a => a.nombre == "Tajo");
        Assert.IsTrue(tajo.apuntarAlJugador, "el tajo se apunta al robot");
        tajo.enabled = true;
        tajo.tiempoAnuncio = 0.1f;
        golpesAlJugador = 0;
        GameEvents.OnPlayerHit += ContarGolpe;
        try
        {
            bool fin = false;
            c.StartCoroutine(Envolver(tajo.Ejecutar(c, jugador.transform), () => fin = true));
            yield return EsperarHasta(() => tajo.Anunciando, 1f);
            yield return EsperarHasta(() => !tajo.Anunciando, 1f);
            yield return CuadrosDelJuego(1);
            alSoltar?.Invoke();
            yield return EsperarHasta(() => fin, 4f);
            Assert.IsTrue(fin, "el tajo termina");
        }
        finally { GameEvents.OnPlayerHit -= ContarGolpe; }
    }

    [UnityTest]
    public IEnumerator Tajo_LeLlegaAlRobotQuietoEnElAire()
    {
        Chiyou c = CrearChiyou();
        jugador.transform.position = new Vector3(-9f, 9f, 0f);      // 5,5 m sobre el centro de Chiyou
        yield return LanzarTajo(c, null);
        Assert.AreEqual(1, golpesAlJugador, "quieto en el aire, el tajo le llega");
    }

    [UnityTest]
    public IEnumerator Tajo_SeRompeContraUnMastil()
    {
        Chiyou c = CrearChiyou();
        jugador.transform.position = new Vector3(-9f, 3.5f, 0f);
        // Un mastil entre Chiyou y el robot (como Mastil_1 del nivel 4).
        GameObject mastil = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mastil.name = "Mastil_1";
        mastil.transform.position = new Vector3(-5f, 4f, 0f);
        mastil.transform.localScale = new Vector3(0.5f, 8f, 2f);
        try
        {
            yield return LanzarTajo(c, null);
            Assert.AreEqual(0, golpesAlJugador, "detras del mastil el tajo no le llega");
            Assert.IsTrue(c.GetComponents<AtaqueBarrido>().First(a => a.nombre == "Tajo").Rota, "la onda se rompe");

            mastil.name = "Caja";                     // otro objeto no la para
            yield return LanzarTajo(c, null);
            Assert.AreEqual(1, golpesAlJugador, "solo los mastiles cubren");
        }
        finally { Object.Destroy(mastil); }
    }

    [UnityTest]
    public IEnumerator Tajo_NoLoPersigueSiSeMueve()
    {
        Chiyou c = CrearChiyou();
        jugador.transform.position = new Vector3(-9f, 9f, 0f);
        // Recien soltado el golpe, el robot baja 5 m: el tajo sigue hacia donde estaba.
        yield return LanzarTajo(c, () => jugador.transform.position = new Vector3(-9f, 4f, 0f));
        Assert.AreEqual(0, golpesAlJugador, "se movio a tiempo y lo esquiva");
    }

    // ---------------------------------------------------------------- prefab

    [Test]
    public void Prefab_ExisteYEsUnJefeConfigurado()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante2/Prefabs/Chiyou.prefab");
        Assert.IsNotNull(prefab, "falta el prefab: menu UNIT-404 > Integrante 2 > Crear prefabs de jefes");
        Assert.IsTrue(prefab.CompareTag(Tags.Jefe));
        Chiyou c = prefab.GetComponent<Chiyou>();
        Assert.IsNotNull(c);
        Assert.AreEqual(2, c.fases.Length);
        Assert.IsTrue(c.fases.All(f => f.ataques.All(a => a != null)), "los ataques de las fases estan en el prefab");
        Assert.IsTrue(c.fases.SelectMany(f => f.ataques).Cast<AtaqueCombinacion>()
                       .All(x => x.golpes.All(g => g != null && g.arma != null)), "golpes y armas conectados");
        Assert.IsTrue(prefab.GetComponentsInChildren<Renderer>(true).All(r => r.sharedMaterial != null &&
                      AssetDatabase.Contains(r.sharedMaterial)), "materiales guardados como asset (si no, salen rosas)");
    }

    [UnityTest]
    public IEnumerator PrefabConModelo_AnimadoYMirandoALaIzquierda()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante2/Prefabs/Chiyou.prefab");
        Assert.IsNotNull(prefab);
        if (prefab.transform.Find("Modelo") == null)
            Assert.Ignore("El prefab aun usa la capsula de prueba: falta el modelo (Configurar modelo > Chiyou).");

        objetoJefe = (GameObject)Object.Instantiate(prefab, new Vector3(0f, 3.5f, 0f), Quaternion.identity);
        Chiyou c = objetoJefe.GetComponent<Chiyou>();
        Transform modelo = objetoJefe.transform.Find("Modelo");
        yield return null;

        Assert.IsNull(objetoJefe.GetComponent<MeshRenderer>(), "la capsula de prueba ya no se ve");
        Assert.IsNotNull(objetoJefe.GetComponent<Collider>(), "el collider del jefe se conserva");
        Animator anim = modelo.GetComponent<Animator>();
        Assert.IsNotNull(anim.runtimeAnimatorController, "el Animator tiene el controller con el Idle");
        Assert.IsFalse(anim.applyRootMotion);
        Assert.IsNotNull(modelo.GetComponent<AnimacionJefe>());
        Assert.IsTrue(c.cuerpo != null && c.cuerpo.transform.IsChildOf(modelo), "el cuerpo es una malla del modelo");

        // Mira hacia la izquierda (la arena queda a su izquierda): la cabeza, a la izquierda del centro.
        Renderer cabeza = modelo.GetComponentsInChildren<Renderer>().First(r => r.name == "Chiyou_Head");
        Assert.Less(cabeza.bounds.center.x, c.Posicion.x - 0.2f, "la cabeza apunta hacia -X");

        // Un solo material del atlas, guardado como asset (en el prefab: en la instancia, JefeBase
        // copia el material del cuerpo para sus destellos).
        Chiyou cp = prefab.GetComponent<Chiyou>();
        Assert.IsTrue(prefab.transform.Find("Modelo").GetComponentsInChildren<Renderer>().All(r =>
                      r.sharedMaterial != null && AssetDatabase.Contains(r.sharedMaterial) &&
                      r.sharedMaterial.name == (r == cp.hacha ? "Chiyou_Hacha" : "Chiyou_Atlas")),
                      "el cuerpo usa Chiyou_Atlas y el hacha Chiyou_Hacha (texturas propias, emision por script)");
        Assert.IsNotNull(cp.hacha.sharedMaterial.GetTexture("_BaseMap"), "el hacha lleva su textura");
        Assert.AreEqual("Hacha_color", cp.hacha.sharedMaterial.GetTexture("_BaseMap").name);

        // Una sola arma: el hacha del modelo, en su hueso de la mano izquierda (la que ve la camara).
        Assert.AreEqual("Chiyou_Arma_Hacha", c.hacha.name);
        Assert.AreEqual("arma_hacha", c.hacha.transform.parent.name);
        Assert.AreEqual("hand.L", c.hacha.transform.parent.parent.name, "en la mano izquierda");
        Assert.IsFalse(modelo.GetComponentsInChildren<Renderer>(true).Any(r => r.name == "Chiyou_Arma_Lanza" ||
                       r.name == "Chiyou_Arma_Espada"), "sin lanza ni espada");
        Assert.IsNull(objetoJefe.transform.Find("Hacha"), "sin pieza de prueba");
        Assert.IsTrue(c.GetComponents<AtaqueBase>().Where(a => a.arma != null).All(a => a.arma == c.hacha),
                      "cada golpe anuncia con el hacha del modelo");
        Assert.IsTrue(c.hacha.sharedMaterial.IsKeywordEnabled("_EMISSION"), "el hacha puede brillar");
        Assert.Greater(c.hacha.bounds.size.y, 1.5f, "el hacha se ve (mas de 1,5 m de alto en un jefe de 7 m)");

        // En la niebla (fase 2) no se ve nada del modelo: alas, cabeza y armadura incluidas.
        yield return LlevarALaNiebla(c);
        Assert.IsTrue(modelo.GetComponentsInChildren<Renderer>().All(r => !r.enabled),
                      "en la niebla el modelo entero se oculta");
    }

    // Balance 2026-12-02: recibe dano en todo momento (esperando, atacando, en castigo) salvo durante el
    // cambio de fase, cuando levanta la niebla.
    [UnityTest]
    public IEnumerator Dano_EnTodoMomentoMenosEnElCambioDeFase()
    {
        Chiyou c = CrearChiyou();
        c.pausaAlActivarse = 0.5f;
        c.tiempoCambioDeFase = 1.5f;
        yield return null;
        c.Activar();
        yield return CuadrosDelJuego(1);

        float v = c.Vida;
        c.TakeDamage(1f);
        Assert.AreEqual(v - 1f, c.Vida, 0.001f, "recibe dano esperando (" + c.Estado + ")");

        yield return EsperarHasta(() => c.Estado == EstadoJefe.Atacando, 5f);
        v = c.Vida;
        c.TakeDamage(1f);
        Assert.AreEqual(v - 1f, c.Vida, 0.001f, "recibe dano atacando");

        // Baja de la mitad: al terminar el ataque en curso cambia de fase y ahi no recibe dano.
        c.TakeDamage(c.Vida - c.vidaMaxima * 0.45f);
        yield return EsperarHasta(() => c.Estado == EstadoJefe.CambioDeFase, 8f);
        Assert.AreEqual(EstadoJefe.CambioDeFase, c.Estado);
        v = c.Vida;
        c.TakeDamage(5f);
        Assert.AreEqual(v, c.Vida, 0.001f, "inmune durante el cambio de fase");

        yield return EsperarHasta(() => c.Estado != EstadoJefe.CambioDeFase, 3f);
        v = c.Vida;
        c.TakeDamage(1f);
        Assert.AreEqual(v - 1f, c.Vida, 0.001f, "pasado el cambio de fase vuelve a recibir dano");
    }

    // QA 2026-12-07: en la noche de la arena del nivel 4 Chiyou quedaba en silueta negra.
    [UnityTest]
    public IEnumerator Luces_LlevaBraserosYUnFocoQueSeEnciendeAlEmpezarLaPelea()
    {
        Chiyou c = CrearChiyou();
        yield return CuadrosDelJuego(2);
        var luces = c.GetComponent<LucesChiyou>();
        Assert.IsNotNull(luces, "Chiyou trae su luz de arena");
        Assert.IsNotNull(luces.Raiz, "creada en juego");
        Assert.IsFalse(luces.Raiz.IsChildOf(c.transform), "fuera de su jerarquia: la niebla no oculta los braseros");
        Assert.AreEqual(4, luces.Raiz.GetComponentsInChildren<LlamaParpadeo>().Length, "cuatro braseros con llama");
        Assert.IsTrue(luces.Raiz.GetComponentsInChildren<Collider>().Length == 0, "los braseros no estorban");
        Assert.AreEqual(0f, luces.IntensidadClaveActual, 0.001f, "antes de la pelea el foco esta apagado");

        c.pausaAlActivarse = 0f;
        foreach (AtaqueBase a in c.GetComponents<AtaqueBase>()) a.enabled = false;
        c.Activar();
        yield return Esperar(0.8f);
        Assert.Greater(luces.IntensidadClaveActual, luces.intensidadClave * 0.9f, "en la pelea lo ilumina");
        Vector3 haciaJefe = c.transform.position - luces.LuzClave.transform.position;
        Assert.Less(luces.LuzClave.transform.position.x, c.transform.position.x, "desde el lado del jugador");
        Assert.Greater(Vector3.Dot(luces.LuzClave.transform.forward, haciaJefe.normalized), 0.8f, "y apuntandole");

        Transform raiz = luces.Raiz;
        Object.Destroy(objetoJefe);
        yield return null;
        Assert.IsTrue(raiz == null, "al destruir a Chiyou se van sus luces");
    }

    [UnityTest]
    public IEnumerator Luces_EnLaNieblaElFocoNoLoDelataSalvoExpuesto()
    {
        Chiyou c = CrearChiyou();
        var luces = c.GetComponent<LucesChiyou>();
        yield return LlevarALaNiebla(c);
        yield return Esperar(0.8f);
        Assert.IsFalse(c.Expuesto);
        Assert.Less(luces.IntensidadClaveActual, luces.intensidadClave * 0.15f, "dentro de la niebla casi no lo ilumina");

        c.Stun(2f);
        yield return Esperar(0.8f);
        Assert.IsTrue(c.Expuesto, "preparacion: aturdido");
        Assert.Greater(luces.IntensidadClaveActual, luces.intensidadClave * 0.9f, "expuesto se le ve");
    }
}

