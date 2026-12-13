using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// Encierro de la arena (niveles 5 a 8): fuera de la pelea está abierta; con el robot dentro y el jefe peleando se
    /// cierra con una pared en la entrada y otra en la salida (que no frenan a la cámara); se abre al vencerlo o si el
    /// robot reaparece.
    /// </summary>
    public class EncierroArenaTests
    {
        const string Carpeta = "Assets/Integrante3/Niveles/Escenas/";
        static readonly string[] Niveles = { "Nivel5_Mayas", "Nivel6_Aztecas", "Nivel7_Incas", "Nivel8_Archivo" };
        static readonly System.Type Base = System.Type.GetType("Unit404.Integrante3.Jefes.JefeBase, Assembly-CSharp");
        static readonly System.Type Tipo = System.Type.GetType("Unit404.Integrante3.Jefes.EncierroArena, Assembly-CSharp");

        Component encierro, jefe;
        float x0, x1;
        bool Cerrada => (bool)Tipo.GetProperty("Cerrada").GetValue(encierro);

        IEnumerator Cargar(string nivel)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                Carpeta + nivel + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            encierro = Object.FindFirstObjectByType(Tipo) as Component;
            Assert.IsNotNull(encierro, nivel + ": no tiene EncierroArena");
            jefe = GameObject.FindWithTag("Jefe").GetComponent(Base);
            x0 = (float)Base.GetField("arenaInicioX").GetValue(jefe);
            x1 = (float)Base.GetField("arenaFinX").GetValue(jefe);
        }

        // El robot quieto dentro de la arena (sin colliders: que los golpes del jefe no lo hagan reaparecer).
        IEnumerator EntrarEnPelea(string nivel)
        {
            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(x0 + 5f, Suelo(x0 + 5f) + 1f, 0f);
            for (float t = 0f; t < 3f && !Cerrada; t += Time.deltaTime) yield return null;
            Assert.IsTrue((bool)Base.GetProperty("Activo").GetValue(jefe), nivel + ": el jefe no empezó a pelear");
            Assert.IsTrue(Cerrada, nivel + ": en plena pelea la arena sigue abierta");
        }

        static float Suelo(float x)
        {
            float y = 0f, mejor = float.MaxValue;
            foreach (var h in Physics.RaycastAll(new Vector3(x, 60f, 0f), Vector3.down, 120f, LayerMask.GetMask("Entorno"), QueryTriggerInteraction.Ignore))
                if (h.transform.root.name != "Limites" && !h.collider.name.StartsWith("Techo") && h.distance < mejor) { mejor = h.distance; y = h.point.y; }
            return y;
        }

        [UnityTest]
        public IEnumerator FueraDeLaPelea_EstaAbierta([ValueSource(nameof(Niveles))] string nivel)
        {
            yield return Cargar(nivel);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsFalse(Cerrada, nivel + ": cerrada antes de llegar al jefe");
        }

        [UnityTest]
        public IEnumerator EnPelea_SeCierraEnLaEntradaYLaSalida([ValueSource(nameof(Niveles))] string nivel)
        {
            yield return Cargar(nivel);
            yield return EntrarEnPelea(nivel);
            var entrada = GameObject.Find("ParedArena_Entrada").GetComponent<Collider>();
            var salida = GameObject.Find("ParedArena_Salida").GetComponent<Collider>();
            Assert.That(entrada.bounds.max.x, Is.EqualTo(x0).Within(0.05f), nivel + ": la pared de la entrada no está en el inicio de la arena");
            Assert.That(salida.bounds.min.x, Is.EqualTo(x1).Within(0.05f), nivel + ": la pared de la salida no está en el final de la arena");
            Assert.IsFalse(entrada.isTrigger, nivel + ": la pared no frena al robot");
            Assert.AreEqual(2, entrada.gameObject.layer, nivel + ": la cámara chocaría con la pared");
            Assert.IsNotNull(entrada.transform.Find("Barrera"), nivel + ": sin cortina que marque la pared");
            // la cortina cubre el suelo junto a la pared, de un lado al otro de la arena
            var cortina = entrada.transform.Find("Barrera").GetComponent<Renderer>().bounds;
            float medioZ = (float)Base.GetField("arenaMedioZ").GetValue(jefe);
            Assert.LessOrEqual(cortina.min.y, Suelo(x0 + 2f) + 0.05f, nivel + ": la cortina flota sobre el suelo");
            float ancho = (float)Tipo.GetField("anchoCortina").GetValue(encierro);
            Assert.GreaterOrEqual(cortina.size.z, (ancho > 0f ? ancho : medioZ * 2f) - 0.05f, nivel + ": la cortina no cubre el paso");
            // ni en el plano de un muro del nivel (se pisarían y parpadearía): por delante de la pared, dentro de la arena
            Assert.Greater(cortina.min.x, x0 + 0.1f, nivel + ": la cortina de la entrada pisa el muro");
            var cortinaSalida = salida.transform.Find("Barrera").GetComponent<Renderer>().bounds;
            Assert.Less(cortinaSalida.max.x, x1 - 0.1f, nivel + ": la cortina de la salida pisa el muro");
        }

        // La cámara atraviesa las paredes: por fuera de una cortina, esta se funde para dejar ver la pelea.
        [UnityTest]
        public IEnumerator ConLaCamaraFuera_LaCortinaSeFunde([ValueSource(nameof(Niveles))] string nivel)
        {
            yield return Cargar(nivel);
            yield return EntrarEnPelea(nivel);
            var cam = Camera.main;
            foreach (var m in cam.GetComponents<MonoBehaviour>()) if (m.GetType().Name != "UniversalAdditionalCameraData") m.enabled = false;
            var metodo = Tipo.GetMethod("AlfaCortina");
            cam.transform.position = new Vector3(x0 - 3f, Suelo(x0 + 2f) + 4f, 0f);
            yield return new WaitForSeconds(0.6f);
            Assert.Less((float)metodo.Invoke(encierro, new object[] { 0 }), 0.5f, nivel + ": con la cámara fuera la cortina de la entrada tapa la pelea");
            Assert.Greater((float)metodo.Invoke(encierro, new object[] { 1 }), 0.95f, nivel + ": la cortina de la salida no debe fundirse");
            cam.transform.position = new Vector3(x0 + 6f, Suelo(x0 + 6f) + 4f, 0f);
            yield return new WaitForSeconds(0.6f);
            Assert.Greater((float)metodo.Invoke(encierro, new object[] { 0 }), 0.95f, nivel + ": con la cámara dentro la cortina no se ve");
        }

        [UnityTest]
        public IEnumerator AlVencerAlJefe_SeAbre([ValueSource(nameof(Niveles))] string nivel)
        {
            yield return Cargar(nivel);
            yield return EntrarEnPelea(nivel);
            float vida = (float)Base.GetField("vidaMaxima").GetValue(jefe);
            for (int i = 0; i < 3 && !(bool)Base.GetProperty("Derrotado").GetValue(jefe); i++)
            {
                Base.GetMethod("DanoDirecto").Invoke(jefe, new object[] { vida });
                yield return new WaitForSeconds(0.5f);
            }
            Assert.IsTrue((bool)Base.GetProperty("Derrotado").GetValue(jefe), nivel + ": el jefe no cayó");
            yield return null;
            Assert.IsFalse(Cerrada, nivel + ": jefe vencido y la arena sigue cerrada");
        }

        [UnityTest]
        public IEnumerator AlReaparecerElRobot_SeAbre([ValueSource(nameof(Niveles))] string nivel)
        {
            yield return Cargar(nivel);
            yield return EntrarEnPelea(nivel);
            // al reaparecer se abre en el acto (en el juego reaparece en el punto de control de la arena y, al volver a
            // empezar la pelea, se cierra otra vez)
            System.Type.GetType("GameEvents, Assembly-CSharp").GetMethod("RaisePlayerRespawned").Invoke(null, null);
            Assert.IsFalse((bool)Base.GetProperty("Activo").GetValue(jefe), nivel + ": el jefe no se reinició");
            Assert.IsFalse(Cerrada, nivel + ": el robot reapareció y la arena sigue cerrada");
            yield return null;
        }
    }
}
