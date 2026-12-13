using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

// Sonidos del Integrante 2 (SonidosI2): nombres, que esten todos los clips y que cada jefe,
// ataque, enemigo y el ritual encuentren los suyos.
public class SonidosI2Tests
{
    static readonly string[] Jefes = { "tiamat", "apofis", "cronos", "chiyou" };
    static readonly string[] Comunes = { "rugido", "golpe_recibido", "derrota", "cambio_fase", "ambiente" };
    static readonly string[] Sueltos =
    {
        "lancero_ataque", "arquero_disparo", "sacerdote_hechizo", "enemigo_dano", "enemigo_muerte", "observador_alerta",
        "ritual_canto", "ritual_interrumpido", "criatura_aparece", "antorcha_encender", "brasero",
        "chiyou_quebrado", "chiyou_niebla", "cronos_reloj", "apofis_antorchas_apagar", "cronos_columnas_choque", "chiyou_tajo_choque",
    };
    static readonly string[] Prefabs =
    {
        "Assets/Integrante2/Prefabs/Tiamat.prefab", "Assets/Integrante2/Prefabs/Apofis.prefab",
        "Assets/Integrante2/Prefabs/Cronos.prefab", "Assets/Integrante2/Prefabs/Chiyou.prefab",
    };

    [Test]
    public void Clave_SinTildesEnMinusculasYElEcoUsaElMismoSonido()
    {
        Assert.AreEqual("chorro_de_agua", SonidosI2.Clave("Chorro de agua"));
        Assert.AreEqual("coz_de_arena", SonidosI2.Clave("Coz de arena con eco"));
        Assert.AreEqual("columnas", SonidosI2.Clave("Columnas con eco"));
        Assert.AreEqual("ataque_rapido", SonidosI2.Clave("Ataque  Rápido!"));
        Assert.AreEqual("chiyou", SonidosI2.Clave("Chiyou"));
        Assert.AreEqual("", SonidosI2.Clave(null));
    }

    [Test]
    public void EstanTodosLosClipsYSonUtiles()
    {
        var nombres = Jefes.SelectMany(j => Comunes.Select(c => j + "_" + c)).Concat(Sueltos).ToList();
        foreach (string n in nombres)
        {
            AudioClip c = SonidosI2.Clip(n);
            Assert.IsNotNull(c, "falta Resources/SonidosI2/" + n + ".wav");
            Assert.Greater(c.length, 0.2f, n + " no esta vacio");
            Assert.AreEqual(1, c.channels, n + " es mono");
        }
        foreach (string j in Jefes)
            Assert.GreaterOrEqual(SonidosI2.Clip(j + "_ambiente").length, 10f, "el ambiente de " + j + " es un bucle largo (no se nota que se repite)");
        Assert.AreEqual(1f, SonidosI2.Clip("cronos_reloj").length, 0.01f, "el tic-tac dura un segundo exacto");
        Assert.IsNull(SonidosI2.Clip("no_existe"), "un nombre que no esta da null, sin error");
    }

    [Test]
    public void CadaAtaqueDeLosCuatroJefesTieneAvisoYGolpe()
    {
        foreach (string ruta in Prefabs)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            Assert.IsNotNull(go, ruta);
            JefeBase jefe = go.GetComponent<JefeBase>();
            AtaqueBase[] ataques = go.GetComponents<AtaqueBase>();
            Assert.Greater(ataques.Length, 0, ruta + " tiene ataques");
            foreach (AtaqueBase a in ataques)
            {
                // Las combinaciones (Chiyou) no suenan por si mismas: cada golpe que encadenan trae el suyo.
                if (a is AtaqueCombinacion combo)
                {
                    Assert.IsTrue(combo.golpes.All(g => ataques.Contains(g)), a.nombre + ": sus golpes son ataques del jefe (se revisan aparte)");
                    continue;
                }
                string clave = a.ClaveSonido(jefe);
                Assert.IsNotNull(SonidosI2.Clip(clave + "_aviso"), "falta " + clave + "_aviso (" + a.nombre + ")");
                Assert.IsNotNull(SonidosI2.Clip(clave + "_golpe"), "falta " + clave + "_golpe (" + a.nombre + ")");
            }
        }
    }
}

// En juego: los jefes cargan sus sonidos, el ambiente suena durante la pelea, el reloj de Cronos
// hace tic-tac expuesto, los enemigos tienen los suyos y se oye segun la distancia a la camara.
public class SonidosI2JuegoTests
{
    GameObject jugador;
    GameObject objeto;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        TiempoDePrueba.Fijar();
        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        jugador.tag = Tags.Player;
        jugador.transform.position = new Vector3(-12f, 1f, 0f);
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        if (objeto != null) Object.Destroy(objeto);
        Object.Destroy(jugador);
        yield return null;
        TiempoDePrueba.Soltar();
        yield return new ExitPlayMode();
    }

    T Crear<T>() where T : JefeBase
    {
        objeto = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        objeto.name = typeof(T).Name + "Prueba";
        objeto.transform.position = new Vector3(0f, 3.5f, 0f);
        objeto.transform.localScale = new Vector3(3f, 3.5f, 3f);
        objeto.AddComponent<AudioSource>();
        T j = objeto.AddComponent<T>();
        j.pausaAlActivarse = 0f;
        foreach (AtaqueBase a in objeto.GetComponents<AtaqueBase>()) a.enabled = false;
        return j;
    }

    static IEnumerator Segundos(float s)
    {
        float fin = Time.time + s;
        while (Time.time < fin) yield return null;
    }

    [UnityTest]
    public IEnumerator Jefe_CargaSusSonidosYElAmbienteSuenaSoloEnLaPelea()
    {
        Chiyou c = Crear<Chiyou>();
        yield return null;
        Assert.AreEqual("chiyou", c.ClaveSonido);
        Assert.IsNotNull(c.sonidoActivacion, "rugido");
        Assert.IsNotNull(c.sonidoGolpeRecibido);
        Assert.IsNotNull(c.sonidoDerrota);
        Assert.IsNotNull(c.sonidoCambioFase);
        Assert.IsNotNull(c.sonidoQuebrado);
        Assert.IsNotNull(c.Ambiente, "el ambiente de la arena queda listo");
        Assert.IsFalse(c.Ambiente.Sonando, "antes de la pelea no suena");

        AtaqueBase hachazo = c.GetComponents<AtaqueBase>().First(a => a.nombre == "Hachazo");
        hachazo.CargarSonidos(c);
        Assert.AreEqual("chiyou_hachazo_aviso", hachazo.sonidoAnuncio.name);
        Assert.AreEqual("chiyou_hachazo_golpe", hachazo.sonidoGolpe.name);
        AtaqueBase tajo = c.GetComponents<AtaqueBase>().First(a => a.nombre == "Tajo");
        tajo.CargarSonidos(c);
        Assert.AreEqual("chiyou_tajo_choque", tajo.sonidoChoque.name, "el Tajo suena al romperse contra un mastil");

        c.Activar();
        yield return Segundos(2.5f);
        Assert.IsTrue(c.Ambiente.Sonando);
        Assert.Greater(c.Ambiente.VolumenActual, c.volumenAmbiente * 0.9f, "entra con fundido hasta su volumen");

        c.TakeDamage(c.vidaMaxima * 2f);
        yield return Segundos(2.5f);
        Assert.AreEqual(EstadoJefe.Derrotado, c.Estado);
        Assert.IsFalse(c.Ambiente.Sonando, "al vencerlo el ambiente se va");
        Assert.AreEqual(0f, c.Ambiente.VolumenActual, 0.01f);
    }

    [UnityTest]
    public IEnumerator Jefe_AlReaparecerElJugadorElAmbienteSeCalla()
    {
        Tiamat t = Crear<Tiamat>();
        yield return null;
        t.Activar();
        yield return Segundos(0.5f);
        Assert.IsTrue(t.Ambiente.Sonando);
        t.Reiniciar();
        Assert.IsFalse(t.Ambiente.Sonando);
    }

    [UnityTest]
    public IEnumerator Cronos_ElRelojHaceTicTacSoloExpuesto()
    {
        Cronos c = Crear<Cronos>();
        yield return null;
        Assert.IsNotNull(c.TicTac, "Cronos trae el tic-tac del reloj");
        c.Activar();
        yield return Segundos(0.3f);
        Assert.IsFalse(c.TicTac.Sonando, "cubierto: sin tic-tac");
        c.Stun(1.5f);
        yield return null;
        yield return null;
        Assert.IsTrue(c.Expuesto);
        Assert.IsTrue(c.TicTac.Sonando, "expuesto (dano doble): tic-tac");
    }

    [UnityTest]
    public IEnumerator Enemigos_CadaTipoTieneSuSonido()
    {
        objeto = new GameObject("Enemigos");
        foreach (TipoEnemigo tipo in System.Enum.GetValues(typeof(TipoEnemigo)))
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.transform.SetParent(objeto.transform);
            go.SetActive(false);
            var e = go.AddComponent<EnemigoHumano>();
            e.tipo = tipo;
            Assert.IsNotNull(e.SonidoAtaque, tipo + " ataca con sonido");
            Assert.IsNotNull(e.SonidoDano);
            Assert.IsNotNull(e.SonidoMuerte);
        }
        Assert.AreEqual("lancero_ataque", objeto.GetComponentsInChildren<EnemigoHumano>(true)[0].SonidoAtaque.name);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Reproducir_SegunLaDistanciaYSinAmontonarElMismoClip()
    {
        var cam = new GameObject("Oyente");
        cam.AddComponent<AudioListener>();
        objeto = cam;
        AudioClip clip = SonidosI2.Clip("enemigo_dano");
        yield return null;

        AudioSource cerca = SonidosI2.Reproducir(clip, new Vector3(5f, 0f, 0f));
        Assert.IsNotNull(cerca, "cerca suena");
        Assert.AreEqual(1f, cerca.volume, 0.01f);
        Assert.IsNull(SonidosI2.Reproducir(clip, new Vector3(5f, 0f, 0f)), "el mismo clip enseguida no se repite");
        yield return Segundos(0.1f);
        AudioSource medio = SonidosI2.Reproducir(clip, new Vector3(SonidosI2.DistanciaPlena + 10f, 0f, 0f));
        Assert.IsNotNull(medio);
        Assert.Less(medio.volume, 0.9f, "a media distancia baja");
        yield return Segundos(0.1f);
        Assert.IsNull(SonidosI2.Reproducir(clip, new Vector3(SonidosI2.DistanciaSilencio + 5f, 0f, 0f)), "muy lejos no suena");
        Assert.IsNull(SonidosI2.Reproducir(null, Vector3.zero), "sin clip no hace nada");
    }
}
