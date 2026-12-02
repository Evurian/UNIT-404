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
        foreach (AtaqueBase a in c.GetComponents<AtaqueBase>()) a.enabled = false;
        yield return null;

        c.Activar();
        yield return CuadrosDelJuego(1);
        c.soloRecibeDanoEnCastigo = false;           // para bajarle la vida en la prueba
        c.TakeDamage(c.vidaMaxima * 0.6f);
        c.soloRecibeDanoEnCastigo = true;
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
        Assert.IsTrue(c.soloRecibeDanoEnCastigo, "solo recibe dano expuesto");

        foreach (FaseJefe f in c.fases)
            foreach (AtaqueBase a in f.ataques)
            {
                var combo = a as AtaqueCombinacion;
                Assert.IsNotNull(combo, a.nombre + ": cada ataque es una combinacion");
                Assert.GreaterOrEqual(combo.golpes.Length, 2, combo.nombre + ": al menos 2 golpes");
                Assert.AreEqual(2f, combo.ventanaCastigo, 0.001f, "clava las armas y queda expuesto 2 s");
                Assert.IsTrue(combo.golpes.All(g => g.arma != null), combo.nombre + ": cada golpe lo anuncia su arma");
            }

        var armas = c.fases[0].ataques.Cast<AtaqueCombinacion>().SelectMany(x => x.golpes).Select(g => g.arma).Distinct();
        CollectionAssert.AreEquivalent(new[] { c.lanza, c.hacha, c.espada }, armas.ToArray(), "lanza, hacha y espada");
        Assert.IsTrue(c.fases[1].ataques.Cast<AtaqueCombinacion>().All(x => x.escalaAnuncioGolpes < 1f),
                      "en la niebla los anuncios son mas cortos");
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
        Assert.IsFalse(c.lanza.enabled || c.hacha.enabled || c.espada.enabled, "ni las armas (sin anuncio)");
    }

    [UnityTest]
    public IEnumerator Niebla_SoloSeVeElArmaQueVaAGolpear()
    {
        Chiyou c = CrearChiyou();
        yield return LlevarALaNiebla(c);

        AtaqueBase hachazo = c.GetComponents<AtaqueBase>().First(a => a.nombre == "Hacha");
        hachazo.enabled = true;
        hachazo.tiempoAnuncio = 1f;
        c.StartCoroutine(hachazo.Ejecutar(c, jugador.transform));
        yield return EsperarHasta(() => hachazo.Anunciando, 0.5f);
        yield return CuadrosDelJuego(2);

        Assert.IsTrue(c.hacha.enabled, "el hacha brilla en la niebla");
        Assert.IsFalse(c.lanza.enabled || c.espada.enabled, "las otras armas no se ven");
        Assert.IsFalse(c.CuerpoVisible, "el cuerpo tampoco");
    }

    [UnityTest]
    public IEnumerator Castigo_TrasLaCombinacionQuedaExpuestoYSeLeVe()
    {
        Chiyou c = CrearChiyou();
        yield return LlevarALaNiebla(c);

        // Una sola combinacion rapida (hacha y lanza) para llegar pronto a la ventana de castigo.
        var combo = c.fases[1].ataques.Cast<AtaqueCombinacion>().First(x => x.nombre.StartsWith("Hacha y lanza"));
        foreach (AtaqueBase g in combo.golpes) { g.enabled = true; g.tiempoAnuncio = 0.1f; }
        combo.tiempoAnuncio = 0.05f;
        combo.enabled = true;
        float vida = c.Vida;

        c.TakeDamage(5f);
        Assert.AreEqual(vida, c.Vida, 0.001f, "sin estar expuesto no recibe dano");

        yield return EsperarHasta(() => c.Estado == EstadoJefe.Castigo, 5f);
        Assert.AreEqual(EstadoJefe.Castigo, c.Estado, "tras la combinacion queda en castigo");
        yield return CuadrosDelJuego(2);
        Assert.IsTrue(c.CuerpoVisible, "expuesto se le ve en la niebla");
        Assert.IsTrue(c.lanza.enabled && c.hacha.enabled && c.espada.enabled, "con sus armas clavadas");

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
        Assert.IsTrue(c.CuerpoVisible && c.lanza.enabled && c.hacha.enabled && c.espada.enabled, "todo vuelve a verse");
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
        Renderer[] armasPrefab = { cp.lanza, cp.hacha, cp.espada };
        Assert.IsTrue(prefab.transform.Find("Modelo").GetComponentsInChildren<Renderer>().All(r =>
                      r.sharedMaterial != null && AssetDatabase.Contains(r.sharedMaterial) &&
                      r.sharedMaterial.name == (armasPrefab.Contains(r) ? "Chiyou_Armas" : "Chiyou_Atlas")),
                      "el cuerpo usa Chiyou_Atlas y las armas Chiyou_Armas (emision por script)");

        // Las armas son las del modelo, cada una en su hueso, y los golpes las hacen brillar.
        Assert.AreEqual("Chiyou_Arma_Lanza", c.lanza.name);
        Assert.AreEqual("Chiyou_Arma_Hacha", c.hacha.name);
        Assert.AreEqual("Chiyou_Arma_Espada", c.espada.name);
        Assert.AreEqual("arma_lanza", c.lanza.transform.parent.name, "la lanza cuelga de su hueso (mano izquierda)");
        Assert.AreEqual("hand.L", c.lanza.transform.parent.parent.name);
        Assert.AreEqual("hand.R", c.hacha.transform.parent.parent.name);
        Assert.AreEqual("dragon.R", c.espada.transform.parent.parent.name, "la espada, en la boca del dragon");
        Assert.IsNull(objetoJefe.transform.Find("Lanza"), "sin piezas de prueba");
        var armas = new[] { c.lanza, c.hacha, c.espada };
        Assert.IsTrue(c.GetComponents<AtaqueBase>().Where(a => a.arma != null).All(a => armas.Contains(a.arma)),
                      "cada golpe anuncia con un arma del modelo");
        Assert.IsTrue(c.lanza.sharedMaterial.IsKeywordEnabled("_EMISSION"), "las armas pueden brillar");

        // En la niebla (fase 2) no se ve nada del modelo: alas, cabeza y armadura incluidas.
        yield return LlevarALaNiebla(c);
        Assert.IsTrue(modelo.GetComponentsInChildren<Renderer>().All(r => !r.enabled),
                      "en la niebla el modelo entero se oculta");
    }
}
