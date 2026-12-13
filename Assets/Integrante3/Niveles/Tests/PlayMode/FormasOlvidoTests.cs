using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Unit404.Integrante3.Tests
{
    /// <summary>
    /// El Olvido toma la forma de los siete guardianes con sus modelos (los cuatro del Integrante 2 con sus propios clips),
    /// la coz de Cronos es una ola de tinta que se salta, el golpe de la forma real un géiser de tinta, y el charco de un
    /// impacto queda en el suelo, no encima del robot.
    /// </summary>
    public class FormasOlvidoTests
    {
        static System.Type T(string n) => System.Type.GetType("Unit404.Integrante3.Jefes." + n + ", Assembly-CSharp");
        const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;

        static IEnumerator Cargar()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Integrante3/Niveles/Escenas/Nivel8_Archivo.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
        }

        static MonoBehaviour Jefe() => (MonoBehaviour)GameObject.FindWithTag("Jefe").GetComponent(T("JefeOlvido"));

        [UnityTest]
        public IEnumerator Formas_SonLosModelosDeLosGuardianesConSusClips()
        {
            yield return Cargar();
            var jefe = Jefe();
            var formas = (System.Array)T("JefeOlvido").GetField("formas").GetValue(jefe);
            var tipoForma = formas.GetType().GetElementType();
            var estados = new System.Collections.Generic.Dictionary<string, string[]>
            {
                { "Tiamat", new[] { "Idle", "Chorro" } }, { "Apofis", new[] { "Idle", "Veneno" } },
                { "Cronos", new[] { "Idle", "Coz" } }, { "Chiyou", new[] { "Idle", "Tajo", "Hachazo", "Embestida" } },
            };
            foreach (var f in formas)
            {
                string g = (string)tipoForma.GetField("guardian").GetValue(f);
                var modelo = (GameObject)tipoForma.GetField("modelo").GetValue(f);
                Assert.IsNotNull(modelo, g + " no tiene modelo: lo haría la masa");
                Assert.IsNotNull(modelo.GetComponent(System.Type.GetType("TintaOlvido, Assembly-CSharp")), g + " no está cubierto de tinta");
                var r = modelo.GetComponentsInChildren<Renderer>(true).Where(x => !(x is ParticleSystemRenderer)).ToArray();
                Bounds b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds);
                Assert.That(b.size.y, Is.InRange(5f, 13f), g + ": tamaño raro (del tamaño de su jefe: de 6 a 12,4 m)");
                Assert.Less(new Vector2(b.center.x - jefe.transform.position.x, b.center.z - jefe.transform.position.z).magnitude, 2.5f, g + " no está sobre El Olvido");
                if (!estados.ContainsKey(g)) continue;
                var anim = modelo.GetComponentInChildren<Animator>(true);
                Assert.IsNotNull(anim.runtimeAnimatorController, g + " sin controlador");
                modelo.SetActive(true);
                yield return null;
                foreach (var e in estados[g]) Assert.IsTrue(anim.HasState(0, Animator.StringToHash(e)), g + " sin el clip " + e);
                anim.Play("Idle", 0, 0f);
                for (int i = 0; i < 5; i++) yield return null;
                // de pie sobre las páginas en su Idle: nada se mete bajo ellas y algo las toca (no flota)
                float holgura = float.MaxValue;
                int entorno = LayerMask.GetMask("Entorno");
                foreach (var smr in modelo.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var m = new Mesh(); smr.BakeMesh(m, true);
                    var vs = m.vertices;
                    for (int i = 0; i < vs.Length; i += 3)
                    {
                        Vector3 p = smr.transform.TransformPoint(vs[i]);
                        if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit h, 6f, entorno, QueryTriggerInteraction.Ignore))
                            holgura = Mathf.Min(holgura, p.y - h.point.y);
                    }
                    Object.Destroy(m);
                }
                Assert.Greater(holgura, -0.06f, g + " se mete dentro del Libro");
                Assert.Less(holgura, 0.3f, g + " flota sobre el Libro");
                modelo.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Cronos_SueltaUnaOlaDeTintaQueSeSalta()
        {
            yield return Cargar();
            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(134f, 3f, 0f);
            var jefe = Jefe();
            jefe.StartCoroutine((IEnumerator)T("JefeOlvido").GetMethod("AtaqueDe", Privado).Invoke(jefe, new object[] { "Cronos", 1f }));
            Component ola = null;
            for (float t = 0f; t < 2f && ola == null; t += Time.deltaTime)
            {
                yield return null;
                ola = Object.FindFirstObjectByType(T("OlaTinta")) as Component;
            }
            Assert.IsNotNull(ola, "Cronos no suelta la ola");
            Assert.IsNull(Object.FindFirstObjectByType(T("AreaPeligro")), "sigue habiendo una caja de aviso");
            Assert.AreEqual("Enemigo", ola.tag, "la ola no golpea");
            var caja = ola.GetComponent<BoxCollider>();
            Assert.IsTrue(caja.isTrigger);
            Assert.Less(caja.size.y, 1f, "la ola es demasiado alta para saltarla");
            Vector3 antes = ola.transform.position;
            yield return new WaitForSeconds(0.4f);
            Vector3 d = ola.transform.position - antes; d.y = 0f;
            Assert.Greater(d.magnitude, 2f, "la ola no avanza");
            Assert.Greater(Vector3.Dot(d.normalized, (jugador.transform.position - jefe.transform.position).normalized), 0.5f, "la ola no va hacia el robot");
        }

        [UnityTest]
        public IEnumerator Chiyou_SaleDelLibroHastaElRobotYVuelve()
        {
            yield return Cargar();
            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(131f, 0.6f, 3f);   // en el suelo de la arena, fuera del Libro
            var jefe = Jefe();
            var libro = (Bounds)T("JefeOlvido").GetField("zonaLibro").GetValue(jefe);
            jefe.StartCoroutine((IEnumerator)T("JefeOlvido").GetMethod("AtaqueDe", Privado).Invoke(jefe, new object[] { "Chiyou", 1f }));
            float cerca = float.MaxValue, salio = 0f;
            for (float t = 0f; t < 9f; t += Time.deltaTime)
            {
                yield return null;
                Vector3 p = jefe.transform.position;
                salio = Mathf.Max(salio, libro.min.x - p.x);
                cerca = Mathf.Min(cerca, new Vector2(p.x - 131f, p.z - 3f).magnitude);
            }
            Assert.Greater(salio, 2f, "Chiyou no sale del Libro");
            float llega = (float)T("JefeOlvido").GetField("radio").GetValue(jefe) * jefe.transform.lossyScale.y + 0.7f;   // se para al tocarlo
            Assert.Less(cerca, llega, "Chiyou no llega al robot");
            Vector3 fin = jefe.transform.position;
            Assert.IsTrue(fin.x >= libro.min.x - 0.1f && fin.x <= libro.max.x + 0.1f, "no vuelve al Libro");
        }

        [UnityTest]
        public IEnumerator Tezcatlipoca_RayoA12YFino()
        {
            yield return Cargar();
            var jefe = Jefe();
            jefe.StartCoroutine((IEnumerator)T("JefeOlvido").GetMethod("AtaqueDe", Privado).Invoke(jefe, new object[] { "Tezcatlipoca", 1.5f }));   // ritmo de la fase 2
            Component rayo = null;
            for (float t = 0f; t < 2f && rayo == null; t += Time.deltaTime)
            {
                yield return null;
                rayo = Object.FindFirstObjectByType(T("ProyectilJefe")) as Component;
            }
            Assert.IsNotNull(rayo, "no lanza el rayo");
            var vel = (Vector3)T("ProyectilJefe").GetField("velocidad").GetValue(rayo);
            Assert.AreEqual(12f, vel.magnitude, 0.3f, "el rayo de su forma de Tezcatlipoca va a 12 m/s, también en la fase 2");
            Assert.Less(rayo.transform.localScale.x, 0.5f, "el rayo es más grueso que el del original");
        }

        [UnityTest]
        public IEnumerator Interfaz_SeBorraDeUnaEnUnaPorPrioridadYVuelve()
        {
            yield return Cargar();
            var hud = GameObject.Find("HUD");
            var borrado = hud.GetComponent(T("BorradoInterfaz"));
            Assert.IsNotNull(borrado, "el HUD del Archivo no tiene BorradoInterfaz");
            var tipo = T("BorradoInterfaz");
            var aviso = (System.Action<float>)T("JefeOlvido").GetField("OnBorrarInterfaz", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).GetValue(null);
            var visible = tipo.GetMethod("Visible");
            float V(int i) => (float)visible.Invoke(borrado, new object[] { i });
            int Borradas() => (int)tipo.GetProperty("PiezasBorradas").GetValue(borrado);
            int n = ((System.Array)tipo.GetField("piezas").GetValue(borrado)).Length;
            Assert.GreaterOrEqual(n, 8, "pocas etapas");
            foreach (var nombre in new[] { "ProgresoGlifos", "Minimapa", "Nucleos", "BarraCombustible", "Ranuras", "PanelSuperiorDerecho", "PanelAda" })
                Assert.IsNotNull(GameObject.Find(nombre), "falta la pieza " + nombre + " en el HUD");

            // un pulso (0,2) libera dos piezas: la primera (glifos) ya, la segunda (minimapa) después, nunca a la vez
            aviso.Invoke(0.2f);
            yield return null;
            Assert.AreEqual(1, Borradas(), "se borró más de una pieza a la vez");
            Assert.Greater((int)tipo.GetProperty("DestellosVivos").GetValue(borrado), 3, "no hay destello ni chispas al borrarse");
            yield return new WaitForSecondsRealtime(1f);
            Assert.Greater(V(1), 0.95f, "el minimapa se borró a la vez que los glifos");
            yield return new WaitForSecondsRealtime(2.6f);
            Assert.Less(V(0), 0.05f, "los glifos no se borran");
            Assert.Less(V(1), 0.05f, "el minimapa no se borra");
            Assert.AreEqual(2, Borradas());
            Assert.Greater(V(2), 0.95f, "se borró más de lo que tocaba");

            // todo de una vez: aun así van de una en una y en orden de prioridad; las vidas y su cuadro, al final
            aviso.Invoke(1f);
            float[] cuando = Enumerable.Repeat(-1f, n).ToArray();
            int maxSimultaneas = 0;
            for (float t = 0f; t < 22f && cuando.Any(c => c < 0f); t += Time.unscaledDeltaTime)
            {
                yield return null;
                int borrandose = 0;
                for (int i = 0; i < n; i++)
                {
                    float v = V(i);
                    if (cuando[i] < 0f && v < 0.95f) cuando[i] = t;
                    if (v > 0.05f && v < 0.95f) borrandose++;
                }
                maxSimultaneas = Mathf.Max(maxSimultaneas, borrandose);
            }
            Assert.IsTrue(cuando.All(c => c >= 0f), "no se borró todo");
            for (int i = 3; i < n; i++) Assert.Greater(cuando[i], cuando[i - 1] + 1f, "la pieza " + i + " no espera a la anterior");
            Assert.LessOrEqual(maxSimultaneas, 2, "se borran varias de golpe");
            yield return new WaitForSecondsRealtime(1.8f);
            foreach (var cuadro in new[] { "PanelSuperiorDerecho", "PanelAda" })
                Assert.Less(GameObject.Find(cuadro).GetComponent<CanvasGroup>().alpha, 0.05f, "queda el cuadro " + cuadro);

            aviso.Invoke(0f);                                        // lo vence o muere el robot: todo vuelve
            yield return new WaitForSecondsRealtime(0.8f);
            for (int i = 0; i < n; i++) Assert.Greater(V(i), 0.95f, "la pieza " + i + " no vuelve");
        }

        [UnityTest]
        public IEnumerator FormaReal_GolpeEsUnGeiserDeTinta()
        {
            yield return Cargar();
            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(136f, 1f, 2f);
            var jefe = Jefe();
            jefe.StartCoroutine((IEnumerator)T("JefeOlvido").GetMethod("TurnoFormaReal", Privado).Invoke(jefe, null));
            GameObject geiser = null;
            for (float t = 0f; t < 6f && geiser == null; t += Time.deltaTime) { yield return null; geiser = GameObject.Find("Geiser_Tinta"); }
            Assert.IsNotNull(geiser, "el golpe no hace brotar tinta");
            Assert.IsFalse(geiser.GetComponent<Renderer>().enabled, "se ve la caja del aviso");
            Assert.Less(Mathf.Abs(geiser.transform.position.x - 136f), 0.5f, "no brota bajo el robot");
            Assert.IsNotNull(Object.FindFirstObjectByType(T("ManchaTinta")), "sin el charco que avisa");
            GameObject brote = null;
            for (float t = 0f; t < 1.5f && brote == null; t += Time.deltaTime) { yield return null; brote = GameObject.Find("Geiser_Brote"); }
            Assert.IsNotNull(brote, "la tinta no brota");
        }

        [UnityTest]
        public IEnumerator FormaReal_PaginasOrbitanElNucleoLateYLaMareaCruzaLaArena()
        {
            yield return Cargar();
            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(112f, 1f, 2f);   // fuera de la arena: que el jefe no empiece su propio combate
            var tipoCamara = System.Type.GetType("CameraFollow, Assembly-CSharp");
            var camara = Object.FindFirstObjectByType(tipoCamara);
            var escala = tipoCamara.GetField("distanceScale3D");
            float antes = (float)escala.GetValue(camara);

            var jefe = Jefe();
            var formaReal = (GameObject)T("JefeOlvido").GetField("formaReal").GetValue(jefe);
            float alto = (float)T("JefeOlvido").GetField("altoFormaReal").GetValue(jefe);
            jefe.StartCoroutine((IEnumerator)T("JefeOlvido").GetMethod("TurnoFormaReal", Privado).Invoke(jefe, null));
            for (float t = 0f; t < 5f && !formaReal.activeSelf; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1.8f);                  // ya ha subido del Libro

            var presencia = formaReal.GetComponent(T("PresenciaFormaReal"));
            Assert.IsNotNull(presencia, "la forma real no tiene páginas ni núcleo vivos");
            var paginas = ((System.Collections.IEnumerable)T("PresenciaFormaReal").GetProperty("Paginas").GetValue(presencia)).Cast<Transform>().ToArray();
            Assert.GreaterOrEqual(paginas.Length, 10, "pocas páginas a su alrededor");
            Vector3 centro = jefe.transform.position;
            var antesPos = paginas.Select(p => p.position).ToArray();
            foreach (var p in paginas)
            {
                Vector3 d = p.position - centro;
                Assert.IsTrue(p.gameObject.activeInHierarchy, "una página no se ve");
                Assert.That(new Vector2(d.x, d.z).magnitude, Is.InRange(2.5f * jefe.transform.lossyScale.y, 7f * jefe.transform.lossyScale.y), "página fuera de la órbita");
                Assert.That(d.y, Is.InRange(1f, (alto + 1.5f) * jefe.transform.lossyScale.y), "página a una altura rara");
                Assert.IsNotNull(p.GetComponent<Renderer>().sharedMaterial, "página sin material");
            }

            var luz = (Light)T("PresenciaFormaReal").GetProperty("Luz").GetValue(presencia);
            float min = float.MaxValue, max = 0f;
            for (float t = 0f; t < 1.4f; t += Time.deltaTime) { min = Mathf.Min(min, luz.intensity); max = Mathf.Max(max, luz.intensity); yield return null; }
            Assert.IsTrue(luz.enabled && luz.gameObject.activeInHierarchy, "el núcleo no da luz");
            Assert.Greater(max - min, 1f, "el núcleo no late");
            int movidas = paginas.Where((p, i) => Vector3.Distance(p.position, antesPos[i]) > 0.3f).Count();
            Assert.Greater(movidas, paginas.Length * 3 / 4, "las páginas no orbitan");
            if (antes < 0.99f) Assert.Greater((float)escala.GetValue(camara), antes + 0.05f, "la cámara no se aleja de la forma real");

            GameObject ola = null;
            for (float t = 0f; t < 8f && ola == null; t += Time.deltaTime) { yield return null; ola = GameObject.Find("Ola_Tinta"); }
            Assert.IsNotNull(ola, "no hay marea de tinta");
            float ancho = (float)T("JefeOlvido").GetProperty("AnchoMarea").GetValue(jefe);
            Assert.GreaterOrEqual(ancho, 12f);
            Assert.GreaterOrEqual(ola.GetComponent<BoxCollider>().size.x, ancho - 0.1f, "la marea no cubre la arena de lado a lado");
            Vector3 hacia = ola.transform.forward;
            Assert.Greater(hacia.x * (112f - jefe.transform.position.x), 0f, "la marea no va hacia el robot");

            Object.Destroy(jefe.gameObject);                          // al irse, la cámara vuelve a su distancia
            yield return null;
            Assert.AreEqual(antes, (float)escala.GetValue(camara), 0.001f, "la cámara se queda lejos");
        }

        [UnityTest]
        public IEnumerator FormaReal_AlMorirLasPaginasCaenYSeDesvanecen()
        {
            yield return Cargar();
            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in jugador.GetComponentsInChildren<Collider>()) c.enabled = false;
            jugador.transform.position = new Vector3(112f, 1f, 2f);
            var jefe = Jefe();
            var formaReal = (GameObject)T("JefeOlvido").GetField("formaReal").GetValue(jefe);
            jefe.StartCoroutine((IEnumerator)T("JefeOlvido").GetMethod("TurnoFormaReal", Privado).Invoke(jefe, null));
            for (float t = 0f; t < 5f && !formaReal.activeSelf; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1.8f);
            var presencia = formaReal.GetComponent(T("PresenciaFormaReal"));
            var paginas = ((System.Collections.IEnumerable)T("PresenciaFormaReal").GetProperty("Paginas").GetValue(presencia)).Cast<Transform>().ToArray();
            float alturaAntes = paginas.Average(p => p.position.y);

            // lo vence
            var tipoBase = T("JefeBase");
            tipoBase.GetProperty("Activo").SetValue(jefe, true);     // el robot está fuera de la arena: en juego ya estaría activo
            tipoBase.GetMethod("DanoDirecto").Invoke(jefe, new object[] { (float)tipoBase.GetField("vidaMaxima").GetValue(jefe) * 2f });
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue((bool)T("PresenciaFormaReal").GetProperty("Soltada").GetValue(presencia), "las páginas no se sueltan al morir");
            Assert.Less(paginas.Average(p => p.position.y), alturaAntes - 0.8f, "las páginas no caen");
            yield return new WaitForSeconds(2.5f);
            Assert.IsTrue(paginas.All(p => !p.gameObject.activeInHierarchy || p.localScale.magnitude < 0.05f), "siguen páginas flotando tras vencerlo");
            var luz = (Light)T("PresenciaFormaReal").GetProperty("Luz").GetValue(presencia);
            Assert.Less(luz.intensity, 1f, "el núcleo sigue brillando");
        }

        [UnityTest]
        public IEnumerator Charco_QuedaEnElSueloNoEncimaDelRobot()
        {
            yield return Cargar();
            var jugador = GameObject.FindWithTag("Player");
            jugador.GetComponent<Rigidbody>().isKinematic = true;
            jugador.transform.position = new Vector3(126f, 0f, 0f);
            yield return new WaitForFixedUpdate();
            Physics.SyncTransforms();
            Assert.IsTrue(Physics.Raycast(new Vector3(126f, 10f, 0f), Vector3.down, out RaycastHit h, 20f, ~0, QueryTriggerInteraction.Ignore));
            Assert.IsTrue(h.collider.transform.IsChildOf(jugador.transform), "la prueba necesita que el rayo choque primero con el robot");
            var efectos = Jefe().GetComponent(T("TintaAtaques"));
            var tipo = System.Enum.Parse(T("TintaAtaques").GetNestedType("Tipo"), "Chorro");
            T("TintaAtaques").GetMethod("Salpicar", Privado).Invoke(efectos, new object[] { h.point + Vector3.up * 0.1f, tipo, Color.blue, 0.5f });
            yield return null;
            var mancha = Object.FindObjectsByType(T("ManchaTinta"), FindObjectsSortMode.None).Cast<Component>().OrderByDescending(m => m.GetInstanceID()).FirstOrDefault();
            Assert.IsNotNull(mancha, "no dejó charco");
            Assert.Less(mancha.transform.position.y, h.point.y - 0.3f, "el charco quedó encima del robot");
            Assert.Less(Mathf.Abs(mancha.transform.position.y - 0.03f), 0.1f, "el charco no está en el suelo del Archivo (y = 0)");
        }
    }
}
