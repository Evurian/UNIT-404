using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Pruebas del aturdimiento de los jefes (IStunnable, Onda de eco).
// Son pruebas de editor que entran en Play Mode: el proyecto tiene desactivada la recarga
// de dominio al entrar en Play, asi que la pelea corre de verdad (corrutinas y tiempos reales).
// Ejecutar: Window > General > Test Runner > EditMode > JefeAturdimientoTests.
public class JefeAturdimientoTests
{
    // Ataque de prueba: anuncia poco y luego "golpea" durante mucho tiempo,
    // para poder aturdir al jefe en medio del ataque.
    class AtaqueDePrueba : AtaqueBase
    {
        public bool detenido;
        public int vecesEjecutado;

        protected override IEnumerator Golpear(JefeBase jefe, Transform objetivo)
        {
            vecesEjecutado++;
            yield return new WaitForSeconds(30f);
        }

        public override void Detener() { detenido = true; }
    }

    GameObject jugador;
    GameObject objetoJefe;
    JefeBase jefe;
    AtaqueDePrueba ataque;

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        // Escena vacia: si otra prueba dejo abierto un nivel, entraria en Play con su jugador y su jefe.
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();

        jugador = new GameObject("JugadorPrueba") { tag = Tags.Player };

        objetoJefe = new GameObject("JefePrueba");
        jefe = objetoJefe.AddComponent<JefeBase>();
        ataque = objetoJefe.AddComponent<AtaqueDePrueba>();
        ataque.tiempoAnuncio = 0.1f;
        ataque.ventanaCastigo = 0.2f;

        jefe.nombreJefe = "JefePrueba";
        jefe.pausaAlActivarse = 0f;
        jefe.soloRecibeDanoEnCastigo = true;
        jefe.inmunidadTrasAturdir = 1f;
        jefe.fases = new[] { new FaseJefe { nombre = "Fase 1", empiezaConVida = 1f, ataques = new AtaqueBase[] { ataque }, pausaEntreAtaques = 0.1f } };
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        Object.Destroy(objetoJefe);
        Object.Destroy(jugador);
        yield return new ExitPlayMode();
    }

    static IEnumerator Esperar(float segundos)
    {
        float fin = Time.time + segundos;
        while (Time.time < fin) yield return null;
    }

    // Activa al jefe y espera a que este en medio de su ataque.
    IEnumerator ActivarYEsperarAtaque()
    {
        jefe.Activar();
        yield return Esperar(0.3f);
        Assert.AreEqual(EstadoJefe.Atacando, jefe.Estado, "el jefe deberia estar en medio del ataque");
    }

    [UnityTest]
    public IEnumerator Aturdir_CortaElAtaqueYLoDejaExpuesto()
    {
        yield return ActivarYEsperarAtaque();

        jefe.Stun(0.5f);

        Assert.AreEqual(EstadoJefe.Aturdido, jefe.Estado);
        Assert.IsTrue(jefe.Expuesto, "aturdido debe contar como expuesto");
        Assert.IsTrue(ataque.detenido, "el ataque en curso debe detenerse");

        // soloRecibeDanoEnCastigo esta activo: aun asi recibe dano por estar aturdido.
        jefe.TakeDamage(10f);
        Assert.AreEqual(90f, jefe.Vida, 0.001f);
    }

    [UnityTest]
    public IEnumerator Aturdir_AlTerminarVuelveAPelear()
    {
        yield return ActivarYEsperarAtaque();
        int antes = ataque.vecesEjecutado;

        jefe.Stun(0.5f);
        yield return Esperar(0.9f);

        Assert.AreNotEqual(EstadoJefe.Aturdido, jefe.Estado);
        Assert.Greater(ataque.vecesEjecutado, antes, "debe volver a atacar despues del aturdimiento");
    }

    [UnityTest]
    public IEnumerator Aturdir_RespetaLaInmunidad()
    {
        yield return ActivarYEsperarAtaque();

        jefe.Stun(0.3f);
        yield return Esperar(0.5f);            // ya termino el aturdimiento, sigue inmune 1 s
        jefe.Stun(0.3f);
        Assert.AreNotEqual(EstadoJefe.Aturdido, jefe.Estado, "durante la inmunidad no se puede aturdir");

        yield return Esperar(1.2f);            // ya paso la inmunidad
        jefe.Stun(0.3f);
        Assert.AreEqual(EstadoJefe.Aturdido, jefe.Estado, "pasada la inmunidad se puede aturdir otra vez");
    }

    [UnityTest]
    public IEnumerator Aturdir_SeIgnoraSiEstaInactivoONoEsAturdible()
    {
        yield return null;
        jefe.Stun(1f);
        Assert.AreEqual(EstadoJefe.Inactivo, jefe.Estado, "inactivo: no se aturde");

        jefe.aturdible = false;
        yield return ActivarYEsperarAtaque();
        jefe.Stun(1f);
        Assert.AreEqual(EstadoJefe.Atacando, jefe.Estado, "aturdible = false: no se aturde");
    }

    [UnityTest]
    public IEnumerator Reiniciar_DuranteElAturdimiento_LoDejaInactivoYSinInmunidad()
    {
        yield return ActivarYEsperarAtaque();
        jefe.Stun(5f);
        jefe.TakeDamage(30f);

        jefe.Reiniciar();
        Assert.AreEqual(EstadoJefe.Inactivo, jefe.Estado);
        Assert.AreEqual(jefe.vidaMaxima, jefe.Vida, 0.001f);

        // El aturdimiento anterior no debe reactivar el combate por su cuenta.
        yield return Esperar(0.3f);
        Assert.AreEqual(EstadoJefe.Inactivo, jefe.Estado);

        // Tras reiniciar no queda inmunidad pendiente.
        yield return ActivarYEsperarAtaque();
        jefe.Stun(0.5f);
        Assert.AreEqual(EstadoJefe.Aturdido, jefe.Estado);
    }
}
