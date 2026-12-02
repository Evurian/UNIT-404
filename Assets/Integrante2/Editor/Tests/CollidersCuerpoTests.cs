using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

// Colliders del cuerpo de los modelos (CollidersCuerpo y ContactoCuerpoJefe): Tiamat, Apofis y Cronos.
// Chiyou se hara cuando se redisenen sus armas.
// Ejecutar: Window > General > Test Runner > EditMode > CollidersCuerpoTests.
public class CollidersCuerpoTests
{
    static readonly string[] Jefes = { "Tiamat", "Apofis", "Cronos" };

    static GameObject Prefab(string nombre)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Integrante2/Prefabs/" + nombre + ".prefab");
        Assert.IsNotNull(p, "falta el prefab " + nombre + ": menu UNIT-404 > Integrante 2 > Crear prefabs de jefes");
        return p;
    }

    static Collider[] ColliderCuerpo(GameObject jefe)
    {
        return jefe.GetComponentsInChildren<Collider>(true)
                   .Where(c => c.name.StartsWith(CollidersCuerpo.Prefijo)).ToArray();
    }

    // Caja en el mundo de un collider, calculada con su forma (Collider.bounds sale vacio fuera de Play).
    static Bounds Caja(Collider c)
    {
        Vector3 centro, tam;
        if (c is BoxCollider b) { centro = b.center; tam = b.size; }
        else
        {
            var cap = (CapsuleCollider)c;
            centro = cap.center;
            tam = Vector3.one * cap.radius * 2f;
            tam[cap.direction] = cap.height;
        }
        Transform t = c.transform;
        var caja = new Bounds(t.TransformPoint(centro), Vector3.zero);
        for (int i = 0; i < 8; i++)
        {
            var esquina = new Vector3((i & 1) == 0 ? -0.5f : 0.5f, (i & 2) == 0 ? -0.5f : 0.5f, (i & 4) == 0 ? -0.5f : 0.5f);
            caja.Encapsulate(t.TransformPoint(centro + Vector3.Scale(esquina, tam)));
        }
        return caja;
    }

    [Test]
    public void Prefabs_ElCuerpoTieneColliders()
    {
        foreach (string nombre in Jefes)
        {
            GameObject prefab = Prefab(nombre);
            Collider[] cuerpo = ColliderCuerpo(prefab);
            Assert.GreaterOrEqual(cuerpo.Length, 10, nombre + ": colliders en los huesos del modelo");
            Assert.IsNotNull(prefab.GetComponent<ContactoCuerpoJefe>(), nombre + ": golpes al tocar el cuerpo");
            Assert.IsTrue(prefab.GetComponent<Collider>() is CapsuleCollider, nombre + ": la capsula del jefe se conserva");

            foreach (Collider c in cuerpo)
            {
                Assert.IsFalse(c.isTrigger, nombre + "/" + c.name + ": es solido");
                Assert.AreEqual(prefab.layer, c.gameObject.layer, nombre + "/" + c.name + ": capa del jefe");
                Assert.IsFalse(c.CompareTag(Tags.Jefe), nombre + "/" + c.name + ": sin tag Jefe");
            }
            int conTag = prefab.GetComponentsInChildren<Transform>(true).Count(t => t.CompareTag(Tags.Jefe));
            Assert.AreEqual(1, conTag, nombre + ": un solo objeto con tag Jefe (el nivel exige uno)");
        }
    }

    [Test]
    public void Prefabs_ElCuerpoCubreMasQueLaCapsula()
    {
        foreach (string nombre in Jefes)
        {
            GameObject prefab = Prefab(nombre);
            Collider[] cuerpo = ColliderCuerpo(prefab);
            Bounds total = Caja(cuerpo[0]);
            foreach (Collider c in cuerpo) total.Encapsulate(Caja(c));

            // La capsula mide 3 m de ancho; los modelos, de 7 a 9 m de largo y 7-8 m de alto.
            float largo = Mathf.Max(total.size.x, total.size.z);
            Assert.Greater(largo, 6f, nombre + ": el cuerpo ocupa mucho mas que la capsula de 3 m (" + total.size + ")");
            Assert.Greater(total.size.y, 5f, nombre + ": y casi todo el alto del modelo (" + total.size + ")");
        }
    }

    // ---------------------------------------------------------------- en juego

    GameObject jefe;
    GameObject jugador;
    int golpesAlJugador;

    void ContarGolpe() { golpesAlJugador++; }

    [UnitySetUp]
    public IEnumerator Preparar()
    {
        if (TestContext.CurrentContext.Test.Name.StartsWith("Prefabs_")) yield break;
        // Escena vacia: si otra prueba dejo abierto un nivel, entraria en Play con su jugador y su jefe.
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        yield return new EnterPlayMode();
        golpesAlJugador = 0;
        GameEvents.OnPlayerHit += ContarGolpe;
    }

    [UnityTearDown]
    public IEnumerator Limpiar()
    {
        if (TestContext.CurrentContext.Test.Name.StartsWith("Prefabs_")) yield break;
        GameEvents.OnPlayerHit -= ContarGolpe;
        if (jefe != null) Object.Destroy(jefe);
        if (jugador != null) Object.Destroy(jugador);
        yield return new ExitPlayMode();
    }

    Tiamat CrearTiamat()
    {
        jefe = Object.Instantiate(Prefab("Tiamat"), Vector3.zero, Quaternion.identity);
        return jefe.GetComponent<Tiamat>();
    }

    // El collider del cuerpo mas alejado de la capsula (en la cola).
    Collider ColliderLejano()
    {
        Vector3 centro = jefe.transform.position;
        return ColliderCuerpo(jefe).OrderByDescending(c =>
        {
            Vector3 d = c.bounds.center - centro;
            d.y = 0f;
            return d.sqrMagnitude;
        }).First();
    }

    static IEnumerator EsperarFisica(int pasos)
    {
        for (int i = 0; i < pasos; i++) yield return new WaitForFixedUpdate();
    }

    [UnityTest]
    public IEnumerator Disparo_ALaCola_DanaAlJefe()
    {
        Tiamat t = CrearTiamat();
        t.pausaAlActivarse = 0f;
        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);   // Activar necesita un Player
        jugador.tag = Tags.Player;
        jugador.transform.position = new Vector3(0f, 30f, 0f);    // lejos del rayo
        yield return null;
        t.Activar();
        Assert.AreNotEqual(EstadoJefe.Inactivo, t.Estado, "el jefe se activa");
        yield return EsperarFisica(2);
        Physics.SyncTransforms();

        Collider cola = ColliderLejano();
        Vector3 d = cola.bounds.center - jefe.transform.position;
        d.y = 0f;
        Assert.Greater(d.magnitude, 2f, "la cola queda fuera de la capsula de 3 m: " + cola.name);

        // Un rayo desde fuera hacia esa parte choca con el cuerpo del jefe, no pasa de largo.
        Vector3 origen = cola.bounds.center + d.normalized * 15f;
        Assert.IsTrue(Physics.Raycast(origen, -d.normalized, out RaycastHit golpe, 30f, ~0, QueryTriggerInteraction.Ignore),
                      "el rayo choca con algo");
        Assert.AreSame(t, golpe.collider.GetComponentInParent<JefeBase>(), "choca con el jefe: " + golpe.collider.name);

        // Los chips (Pulso, Embestida) buscan IDamageable en el padre del collider tocado.
        float antes = t.Vida;
        Assert.IsTrue(ChipDamage.Apply(cola, 10f));
        Assert.AreEqual(antes - 10f, t.Vida, 0.001f, "el golpe en la cola le quita vida");
    }

    [UnityTest]
    public IEnumerator Contacto_ConLaCola_GolpeaAlJugador()
    {
        CrearTiamat();
        yield return EsperarFisica(2);
        Physics.SyncTransforms();
        Collider cola = ColliderLejano();

        // Cubo de prueba con tag Player (sin PlayerHealth: el golpe se avisa por GameEvents).
        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        jugador.name = "JugadorPrueba";
        jugador.tag = Tags.Player;
        var rb = jugador.AddComponent<Rigidbody>();
        rb.useGravity = false;
        Vector3 d = cola.bounds.center - jefe.transform.position;
        d.y = 0f;
        jugador.transform.position = cola.bounds.center + d.normalized * 4f;
        rb.linearVelocity = -d.normalized * 15f;

        float limite = Time.time + 2f;
        while (golpesAlJugador == 0 && Time.time < limite) yield return new WaitForFixedUpdate();
        Assert.Greater(golpesAlJugador, 0, "chocar con la cola le quita una vida al jugador");
    }

    [UnityTest]
    public IEnumerator Contacto_ConLaCapsula_LoResuelveElJugador()
    {
        CrearTiamat();
        yield return null;
        jugador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        jugador.tag = Tags.Player;
        jugador.AddComponent<Rigidbody>().useGravity = false;

        // La capsula tiene el tag Jefe: PlayerCollisions ya la maneja; aqui no se cuenta dos veces.
        Assert.IsFalse(ContactoCuerpoJefe.Resolver(jefe.GetComponent<Collider>(), jugador.GetComponent<Collider>()));
        // Un collider del cuerpo con algo que no es el jugador tampoco hace nada.
        Collider parte = ColliderCuerpo(jefe)[0];
        Assert.IsFalse(ContactoCuerpoJefe.Resolver(parte, parte));
        // Con el jugador, si.
        Assert.IsTrue(ContactoCuerpoJefe.Resolver(parte, jugador.GetComponent<Collider>()));
        Assert.AreEqual(1, golpesAlJugador);
    }
}
