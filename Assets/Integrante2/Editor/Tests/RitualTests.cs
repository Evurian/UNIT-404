using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Ritual de invocacion (GDD 5.4): barra de anomalia llena -> el sacerdote canta 5 s -> se interrumpe
// (golpe, derrota u Onda de eco: OnRitualInterrupted) o aparece una criatura (OnRitualCompleted) que suelta
// 2 fragmentos. La ceremonia se avanza a mano (Avanzar) para no depender del tiempo real.
// Ejecutar: Window > General > Test Runner > EditMode > RitualTests.
public class RitualTests
{
    GameObject suelo, jugador;
    int completados, interrumpidos;

    void ContarCompletado() => completados++;
    void ContarInterrumpido() => interrumpidos++;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        completados = interrumpidos = 0;
        GameEvents.OnRitualCompleted += ContarCompletado;
        GameEvents.OnRitualInterrupted += ContarInterrumpido;
        Anomalia.Reiniciar();

        suelo = GameObject.CreatePrimitive(PrimitiveType.Cube);      // plataforma de x -10 a 10, techo en y = 0
        suelo.name = "Suelo";
        suelo.transform.position = new Vector3(0f, -0.5f, 0f);
        suelo.transform.localScale = new Vector3(20f, 1f, 2f);

        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        jugador.name = "JugadorPrueba";
        jugador.tag = Tags.Player;
        jugador.AddComponent<Rigidbody>().isKinematic = true;
        jugador.transform.position = new Vector3(-8f, 6f, 0f);       // cerca, pero fuera de la vista y del alcance
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        GameEvents.OnRitualCompleted -= ContarCompletado;
        GameEvents.OnRitualInterrupted -= ContarInterrumpido;
        foreach (var e in Object.FindObjectsByType<EnemigoHumano>(FindObjectsSortMode.None)) Object.Destroy(e.gameObject);
        foreach (var o in Object.FindObjectsByType<Observador>(FindObjectsSortMode.None)) Object.Destroy(o.gameObject);
        foreach (var p in Object.FindObjectsByType<ProyectilJefe>(FindObjectsSortMode.None)) Object.Destroy(p.gameObject);
        foreach (var c in Object.FindObjectsByType<ChipPickup>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
        foreach (var f in GameObject.FindGameObjectsWithTag(Tags.Fragmento)) Object.Destroy(f);
        foreach (var o in new[] { suelo, jugador }) if (o != null) Object.Destroy(o);
        yield return null;
        yield return new ExitPlayMode();
    }

    // Capsula como la de LevelSceneBuilder (2 m escalada a 3 m, base en y = 0) vestida con el personaje.
    static EnemigoHumano Crear(string personaje, string nombre, float x)
    {
        var capsula = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        capsula.name = nombre;
        capsula.tag = Tags.Observador;
        capsula.transform.position = new Vector3(x, 1.5f, 0f);
        capsula.transform.localScale = new Vector3(1f, 1.5f, 1f);
        capsula.SetActive(false);
        CrearObservadores.Vestir(capsula, personaje);
        var e = capsula.GetComponent<EnemigoHumano>();
        e.limiteIzqMinimo = 0f;
        capsula.SetActive(true);
        return e;
    }

    static RitualSacerdote CrearSacerdote(float x = 4f)
    {
        EnemigoHumano e = Crear("Sacerdote_Meso", "Sacerdote_1", x);
        return e.gameObject.AddComponent<RitualSacerdote>();
    }

    // Llena la barra como lo haria un Observador.
    static void LlenarBarra() => Anomalia.Sumar(Anomalia.Maximo);

    [UnityTest]
    public IEnumerator BarraLlena_ElSacerdoteCercanoEmpiezaElRitualConSimbolo()
    {
        RitualSacerdote s = CrearSacerdote();
        yield return null;
        Assert.IsNotNull(s.Visual, "lleva el simbolo del ritual sobre la cabeza");
        Assert.Greater(s.Visual.Find("Simbolo").position.y, s.GetComponent<Collider>().bounds.max.y, "el simbolo va encima de la cabeza");

        LlenarBarra();
        Assert.IsTrue(s.Cantando, "al llenarse la barra empieza la ceremonia");
        Assert.IsTrue(s.IsChanting, "la Onda de eco lo ve cantando (IRitual)");
        Assert.IsTrue(Anomalia.EnRitual, "la barra queda congelada durante el ritual");
        Assert.IsFalse(s.Enemigo.enabled, "mientras canta no patrulla ni ataca");
        Assert.IsTrue(s.Visual.Find("Aro").gameObject.activeSelf, "se ve el aro de la ceremonia");
        Assert.IsTrue(s.Visual.GetComponent<AudioSource>().clip != null, "y tiene canto");
    }

    [UnityTest]
    public IEnumerator SinInterrumpir_AlCabo5sApareceUnaCriaturaQueSueltaDosFragmentos()
    {
        RitualSacerdote s = CrearSacerdote();
        yield return null;
        LlenarBarra();
        s.Avanzar(4.9f);
        Assert.IsTrue(s.Cantando, "a los 4,9 s aun canta (dura 5 s)");
        Assert.AreEqual(0, completados);
        s.Avanzar(0.2f);

        Assert.IsFalse(s.Cantando);
        Assert.AreEqual(1, completados, "OnRitualCompleted una vez");
        Assert.AreEqual(0, interrumpidos);
        Assert.AreEqual(0f, Anomalia.Valor, "la barra vuelve a 0");
        Assert.IsFalse(Anomalia.EnRitual);
        Assert.IsTrue(s.Enemigo.enabled, "el sacerdote vuelve a su patrulla");

        EnemigoHumano c = s.UltimaCriatura;
        Assert.IsNotNull(c, "aparece una criatura invocada");
        yield return null;
        Assert.IsTrue(c.cazador, "la criatura va a por el jugador");
        Assert.IsNotNull(c.GetComponent<CriaturaInvocada>());
        Renderer aura = c.GetComponent<CriaturaInvocada>().RendererAura;
        Assert.IsNotNull(aura, "lleva un aura que la distingue de un enemigo normal");
        Assert.IsTrue(aura.enabled);
        Assert.IsNull(aura.GetComponent<Collider>(), "el aura no tapa ni recibe golpes");
        Assert.Greater(aura.bounds.size.x, c.GetComponent<Collider>().bounds.size.x, "y envuelve el cuerpo");
        Assert.IsNull(c.GetComponent<RitualSacerdote>(), "la criatura no es otro sacerdote");
        Assert.IsNull(c.transform.Find(RitualSacerdote.NombreVisual), "ni lleva su simbolo");
        Assert.AreEqual(Tags.Enemigo, c.tag, "choca y se puede fijar como enemigo");
        Assert.Greater(c.transform.lossyScale.y, s.transform.lossyScale.y * 1.1f, "es mas grande");
        Assert.Less(c.transform.position.x, s.transform.position.x, "aparece del lado del jugador");
        Assert.AreEqual(0f, c.GetComponent<Collider>().bounds.min.y, 0.15f, "con los pies en el suelo del sacerdote");
        Assert.AreEqual(c.vidaMaxima, c.Vida, 0.01f);

        c.GetComponent<CriaturaInvocada>().probabilidadChip = 0f;
        c.TakeDamage(c.Vida);
        Assert.IsTrue(c.Muerto);
        GameObject[] frag = GameObject.FindGameObjectsWithTag(Tags.Fragmento);
        Assert.AreEqual(CriaturaInvocada.Fragmentos, frag.Length, "siempre suelta 2 fragmentos");
        Assert.IsTrue(frag.All(f => f.GetComponent<Collider>().isTrigger), "que se recogen al tocarlos");
    }

    [UnityTest]
    public IEnumerator CriaturaQueSueltaChip_DejaUnChipDeApoyo()
    {
        RitualSacerdote s = CrearSacerdote();
        yield return null;
        LlenarBarra();
        s.Avanzar(s.duracion);
        EnemigoHumano c = s.UltimaCriatura;
        yield return null;
        c.GetComponent<CriaturaInvocada>().probabilidadChip = 1f;
        c.TakeDamage(c.Vida);
        ChipPickup chip = Object.FindAnyObjectByType<ChipPickup>();
        Assert.IsNotNull(chip, "a veces suelta un chip de apoyo");
        CollectionAssert.Contains(CriaturaInvocada.ChipsDeApoyo, chip.chip);
    }

    [UnityTest]
    public IEnumerator OndaDeEco_InterrumpeElRitual()
    {
        RitualSacerdote s = CrearSacerdote();
        yield return null;
        LlenarBarra();
        s.Avanzar(2f);
        // Como la Onda de eco del Integrante 1 (ChipAbilities): busca IRitual en el radio y lo interrumpe.
        IRitual r = ChipDamage.InRadius<IRitual>(s.transform.position, 20f, null).FirstOrDefault();
        Assert.IsNotNull(r, "la Onda de eco encuentra al sacerdote por su collider");
        Assert.IsTrue(r.IsChanting);
        r.Interrupt();

        Assert.IsFalse(s.Cantando);
        Assert.AreEqual(1, interrumpidos, "OnRitualInterrupted una vez");
        Assert.AreEqual(0, completados);
        Assert.AreEqual(0f, Anomalia.Valor, "la barra vuelve a 0");
        s.Avanzar(10f);
        Assert.IsNull(s.UltimaCriatura, "no aparece ninguna criatura");
        Assert.AreEqual(0, completados);
    }

    [UnityTest]
    public IEnumerator UnGolpe_InterrumpeElRitual()
    {
        RitualSacerdote s = CrearSacerdote();
        yield return null;
        LlenarBarra();
        s.Avanzar(1f);
        s.Enemigo.TakeDamage(0.5f);                       // Pulso, Embestida...
        Assert.IsFalse(s.Cantando);
        Assert.IsFalse(s.Enemigo.Muerto, "no hace falta matarlo");
        Assert.AreEqual(1, interrumpidos);
        Assert.AreEqual(0, completados);
    }

    [UnityTest]
    public IEnumerator DerrotarAlSacerdote_InterrumpeElRitualYYaNoOficia()
    {
        RitualSacerdote s = CrearSacerdote();
        yield return null;
        LlenarBarra();
        s.Enemigo.TakeDamage(99f);
        Assert.IsTrue(s.Enemigo.Muerto);
        Assert.AreEqual(1, interrumpidos, "derrotarlo cancela el ritual (un solo aviso, no dos)");
        Assert.IsFalse(s.Visual.gameObject.activeSelf, "muerto ya no lleva el simbolo");

        LlenarBarra();                                    // sin sacerdotes vivos la barra se vacia sola
        Assert.AreEqual(0f, Anomalia.Valor);
        Assert.IsFalse(Anomalia.EnRitual);
        Assert.AreEqual(0, completados);
        Assert.AreEqual(1, interrumpidos);
    }

    [UnityTest]
    public IEnumerator SacerdoteLejos_LaBarraSeVaciaSinRitual()
    {
        RitualSacerdote s = CrearSacerdote();
        yield return null;
        jugador.transform.position = new Vector3(s.transform.position.x - Ritual.DistanciaMaxima - 5f, 6f, 0f);
        LlenarBarra();
        Assert.IsFalse(s.Cantando, "demasiado lejos: no se veria ni se podria evitar");
        Assert.AreEqual(0f, Anomalia.Valor);
        Assert.IsFalse(Anomalia.EnRitual);
        Assert.AreEqual(0, completados + interrumpidos);
    }

    [UnityTest]
    public IEnumerator DosSacerdotes_SoloCantaElMasCercano()
    {
        RitualSacerdote lejos = CrearSacerdote(8f);
        RitualSacerdote cerca = CrearSacerdote(-4f);
        yield return null;
        LlenarBarra();
        Assert.IsTrue(cerca.Cantando);
        Assert.IsFalse(lejos.Cantando);
        cerca.Avanzar(cerca.duracion);
        Assert.AreEqual(1, completados, "una sola criatura por barra llena");
    }

    [UnityTest]
    public IEnumerator RalentiCronal_AlargaLaCeremonia()
    {
        RitualSacerdote s = CrearSacerdote();
        yield return null;
        LlenarBarra();
        LocalTime.Begin(s.transform, 5f, 0.25f, 30f);
        try
        {
            float t0 = Time.time;
            float fin = t0 + 1.5f;
            while (Time.time < fin) yield return null;    // con Update: 1,5 s reales = ~0,4 s de ceremonia
            Assert.IsTrue(s.Cantando, "el Ralenti cronal hace mas lenta la ceremonia");
            Assert.Less(s.Progreso, 0.2f);
        }
        finally { LocalTime.Stop(); }
    }

    [UnityTest]
    public IEnumerator AlCargarElNivel_LosSacerdotesDirigenElRitual_ySinEllosLosLanceros()
    {
        EnemigoHumano guardia = Crear("Guardia_Meso", "Guardia_1", -3f);
        EnemigoHumano sacerdote = Crear("Sacerdote_Meso", "Sacerdote_1", 3f);
        yield return null;
        Assert.AreEqual(1, Ritual.Preparar(SceneManager.GetActiveScene()));
        Assert.IsNotNull(sacerdote.GetComponent<RitualSacerdote>(), "hay sacerdote: el dirige el ritual");
        Assert.IsNull(guardia.GetComponent<RitualSacerdote>());
        Assert.AreEqual(1, Ritual.Preparar(SceneManager.GetActiveScene()), "no se ponen dos veces");

        Object.DestroyImmediate(sacerdote.GetComponent<RitualSacerdote>());
        Object.DestroyImmediate(sacerdote.gameObject);
        Assert.AreEqual(1, Ritual.Preparar(SceneManager.GetActiveScene()));
        Assert.IsNotNull(guardia.GetComponent<RitualSacerdote>(), "sin sacerdotes (niveles 3 y 4) oficia el lancero");
    }

    [UnityTest]
    public IEnumerator SinLanceros_LaCriaturaEsUnSacerdoteNoUnArquero()
    {
        // Nivel sin lanceros (Egipto): la plantilla es el propio sacerdote; un arquero no sirve (no persigue).
        EnemigoHumano arquero = Crear("Arquero_Egipcio", "Arquero_1", 7f);
        RitualSacerdote s = CrearSacerdote();
        yield return null;
        LlenarBarra();
        s.Avanzar(s.duracion);
        EnemigoHumano c = s.UltimaCriatura;
        Assert.IsNotNull(c);
        Assert.AreEqual(TipoEnemigo.Sacerdote, c.tipo, "variante del sacerdote, que si persigue");
        Assert.AreNotEqual(arquero, c);
    }
}

// Las escenas guardadas de los niveles.
public class RitualNivelesTests
{

    [Test]
    public void Niveles1a4_TienenQuienDirijaElRitual([Values(1, 2, 3, 4)] int nivel)
    {
        string ruta = EditorBuildSettingsRuta(nivel);
        Scene escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
        var candidatos = Ritual.Candidatos(escena);
        Assert.IsNotEmpty(candidatos, "en " + ruta + " alguien dirige el ritual");
        if (nivel <= 2)
            Assert.IsTrue(candidatos.All(e => e.tipo == TipoEnemigo.Sacerdote), "en los niveles 1 y 2 lo dirigen los sacerdotes");
        Assert.IsTrue(candidatos.All(e => e.transform.position.x < CrearObservadores.InicioArena), "ninguno en la arena del jefe");
    }

    // Niveles 5 y 7 (solo arqueros): el ritual empieza, termina y aparece una criatura que persigue.
    [UnityTest]
    public IEnumerator NivelConSoloArqueros_ElRitualInvocaUnaCriatura([Values(5, 7)] int nivel)
    {
        EditorSceneManager.OpenScene(EditorBuildSettingsRuta(nivel), OpenSceneMode.Single);
        yield return new EnterPlayMode();
        int limite = Time.frameCount + 60;
        while (Ritual.Sacerdotes.Count == 0 && Time.frameCount < limite) yield return null;
        Assert.IsNotEmpty(Ritual.Sacerdotes, "alguien dirige el ritual al cargar el nivel");

        RitualSacerdote s = Ritual.Sacerdotes[0];
        GameObject jugador = GameObject.FindGameObjectWithTag(Tags.Player);
        jugador.transform.position = s.transform.position + new Vector3(-4f, 1f, 0f);
        Anomalia.Reiniciar();
        Anomalia.Sumar(Anomalia.Maximo);

        RitualSacerdote canta = Ritual.EnCurso;
        Assert.IsNotNull(canta, "al llenarse la barra alguien canta");
        canta.Avanzar(canta.duracion);
        Assert.IsNotNull(canta.UltimaCriatura, "aparece la criatura");
        Assert.AreEqual(TipoEnemigo.Lancero, canta.UltimaCriatura.tipo, "persigue cuerpo a cuerpo");
        Assert.IsTrue(canta.UltimaCriatura.cazador);

        yield return new ExitPlayMode();
    }

    [Test]
    public void Niveles5a7_TienenQuienDirijaElRitual([Values(5, 6, 7)] int nivel)
    {
        string ruta = EditorBuildSettingsRuta(nivel);
        Assert.IsNotEmpty(Ritual.Candidatos(EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single)), "en " + ruta + " alguien dirige el ritual");
    }

    static string EditorBuildSettingsRuta(int nivel)
    {
        string ruta = UnityEditor.EditorBuildSettings.scenes.Select(s => s.path)
                          .FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p).StartsWith("Nivel" + nivel + "_"));
        Assert.IsNotNull(ruta, "Nivel" + nivel + " en Build Settings");
        return ruta;
    }
}
