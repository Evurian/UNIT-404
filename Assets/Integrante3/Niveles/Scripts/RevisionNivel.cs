#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using Unit404.Integrante3.Jefes;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Herramienta de revisión (solo en el editor y en builds de desarrollo): cámara libre y panel para probar al
    /// jefe sin tener que llegar volando hasta la arena. Aparece sola en cualquier escena con un JefeBase, así que no
    /// hay que tocar las escenas. F1 muestra u oculta el panel; todo se puede hacer con los botones del panel.
    ///
    /// Atajos: F1 panel · F2 cámara libre · F3 robot a la arena · F4 modo dios · F5 jefe -10 % · F6 siguiente fase
    /// · F7 aturdir (abre la ventana de castigo) · F8 velocidad del juego.
    /// Cámara libre: WASD mover, Espacio/Ctrl subir/bajar, Shift rápido, botón derecho del ratón para mirar.
    /// </summary>
    public class RevisionNivel : MonoBehaviour
    {
        static readonly float[] Velocidades = { 1f, 0.5f, 0.25f, 2f };

        bool panel, camaraLibre, modoDios;
        int velocidad;
        Jefes.JefeBase jefe;
        Transform robot;
        Rigidbody rbRobot;
        Behaviour controlRobot;          // PlayerController del Integrante 1
        PlayerHealth vidaRobot;
        Camera camara;
        CameraFollow seguir;
        float yaw, pitch;
        bool eraKinematic, vulnerableAntes;
        readonly List<string> registro = new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            SceneManager.sceneLoaded += AlCargarEscena;
        }

        static void AlCargarEscena(Scene escena, LoadSceneMode modo)
        {
            if (FindFirstObjectByType<RevisionNivel>() != null) return;
            if (FindFirstObjectByType<Jefes.JefeBase>() == null) return;
            new GameObject("RevisionNivel (solo editor)").AddComponent<RevisionNivel>();
        }

        void Start()
        {
            jefe = FindFirstObjectByType<Jefes.JefeBase>();
            var p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                robot = p.transform;
                rbRobot = p.GetComponent<Rigidbody>();
                controlRobot = p.GetComponent<PlayerController>();
                vidaRobot = p.GetComponent<PlayerHealth>();
            }
            if (jefe != null)
            {
                jefe.OnFaseCambiada += f => Anotar("Cambio a FASE " + f);
                jefe.OnVidaCambiada += (v, m) => { if (v <= 0f) Anotar("Jefe DERROTADO"); };
            }
            Anotar("Revisión lista. Pulsa F1 o el botón para ver el panel.");
        }

        void OnDestroy()
        {
            if (camaraLibre) CamaraLibre(false);
            if (Time.timeScale > 0f) Time.timeScale = 1f;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) panel = !panel;
            if (Input.GetKeyDown(KeyCode.F2)) CamaraLibre(!camaraLibre);
            if (Input.GetKeyDown(KeyCode.F3)) RobotALaArena();
            if (Input.GetKeyDown(KeyCode.F4)) modoDios = !modoDios;
            if (Input.GetKeyDown(KeyCode.F5)) QuitarVida(0.1f);
            if (Input.GetKeyDown(KeyCode.F6)) SiguienteFase();
            if (Input.GetKeyDown(KeyCode.F7)) Aturdir();
            if (Input.GetKeyDown(KeyCode.F8)) CambiarVelocidad();

            if (modoDios && vidaRobot != null) vidaRobot.SetInvulnerable(0.25f);
            if (camaraLibre) MoverCamara();

            if (jefe != null && jefe.Vulnerable != vulnerableAntes)
            {
                vulnerableAntes = jefe.Vulnerable;
                Anotar(vulnerableAntes ? "Ventana de castigo ABIERTA (daño completo)" : "Ventana de castigo cerrada");
            }
        }

        // ---------------- Acciones ----------------

        void CamaraLibre(bool activar)
        {
            if (camara == null) camara = Camera.main;
            if (camara == null) return;
            if (seguir == null) seguir = camara.GetComponent<CameraFollow>();
            camaraLibre = activar;
            if (seguir != null) seguir.enabled = !activar;

            // El robot se congela: sus teclas (WASD, espacio) no lo mueven mientras vuela la cámara.
            if (controlRobot != null) controlRobot.enabled = !activar;
            if (rbRobot != null)
            {
                if (activar) { eraKinematic = rbRobot.isKinematic; rbRobot.linearVelocity = Vector3.zero; rbRobot.angularVelocity = Vector3.zero; rbRobot.isKinematic = true; }
                else rbRobot.isKinematic = eraKinematic;
            }
            if (activar)
            {
                Vector3 e = camara.transform.eulerAngles;
                yaw = e.y; pitch = e.x > 180f ? e.x - 360f : e.x;
            }
            Anotar(activar ? "Cámara libre ON (el robot queda congelado)" : "Cámara libre OFF");
        }

        void MoverCamara()
        {
            var t = camara.transform;
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * 3f;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3f, -89f, 89f);
            }
            t.rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 dir = Vector3.zero;
            if (Input.GetKey(KeyCode.W)) dir += t.forward;
            if (Input.GetKey(KeyCode.S)) dir -= t.forward;
            if (Input.GetKey(KeyCode.D)) dir += t.right;
            if (Input.GetKey(KeyCode.A)) dir -= t.right;
            if (Input.GetKey(KeyCode.Space)) dir += Vector3.up;
            if (Input.GetKey(KeyCode.LeftControl)) dir -= Vector3.up;
            float v = Input.GetKey(KeyCode.LeftShift) ? 40f : 12f;
            t.position += dir * v * Time.unscaledDeltaTime;
        }

        void MirarAlJefe()
        {
            if (jefe == null) return;
            if (!camaraLibre) CamaraLibre(true);
            Vector3 c = jefe.transform.position + Vector3.up * 2f;
            camara.transform.position = c + new Vector3(-14f, 7f, -12f);
            camara.transform.LookAt(c);
            Vector3 e = camara.transform.eulerAngles;
            yaw = e.y; pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        // El jefe empieza cuando el robot entra en la arena (x entre arenaInicioX y arenaFinX).
        void RobotALaArena()
        {
            if (jefe == null || robot == null) return;
            // apoyado en el suelo de la arena (no flotando): así se ve cómo se le acerca el jefe
            float xr = Mathf.Clamp(jefe.transform.position.x - 8f, jefe.arenaInicioX + 2f, jefe.arenaFinX - 2f);
            Vector3 destino = new Vector3(xr, jefe.transform.position.y + 1f, 0f);
            if (Physics.Raycast(new Vector3(destino.x, jefe.transform.position.y + 3f, 0f), Vector3.down, out RaycastHit hit, 20f,
                                LayerMask.GetMask("Entorno"), QueryTriggerInteraction.Ignore)) destino.y = hit.point.y + 1f;
            if (rbRobot != null)
            {
                rbRobot.linearVelocity = Vector3.zero;
                rbRobot.angularVelocity = Vector3.zero;
                rbRobot.position = destino;
            }
            robot.SetPositionAndRotation(destino, Quaternion.Euler(0f, 90f, 0f));
            Anotar("Robot en la arena: el jefe empieza a atacar");
        }

        void QuitarVida(float fraccion)
        {
            if (!ListoParaDano()) return;
            jefe.DanoDirecto(jefe.vidaMaxima * fraccion);
        }

        void SiguienteFase()
        {
            if (!ListoParaDano()) return;
            // Umbrales: fase 2 por debajo de 2/3 de la vida, fase 3 por debajo de 1/3; en la fase 3, lo que queda.
            float objetivo = jefe.Fase == 1 ? jefe.vidaMaxima * 2f / 3f : jefe.Fase == 2 ? jefe.vidaMaxima / 3f : 0f;
            jefe.DanoDirecto(jefe.Vida - objetivo + 0.01f);
        }

        void Aturdir()
        {
            if (!ListoParaDano()) return;
            jefe.Stun(3f);
        }

        void ReiniciarJefe()
        {
            GameEvents.RaisePlayerRespawned();
            Anotar("Jefe reiniciado (fase 1, vida llena). Si el robot sigue en la arena vuelve a empezar solo.");
        }

        bool ListoParaDano()
        {
            if (jefe == null) return false;
            if (jefe.Derrotado) { Anotar("El jefe ya está derrotado"); return false; }
            if (!jefe.Activo) { Anotar("El jefe aún no empieza: mete el robot en la arena (F3)"); return false; }
            return true;
        }

        void CambiarVelocidad()
        {
            if (Time.timeScale == 0f) return;   // pausa o carpeta de chips abierta
            velocidad = (velocidad + 1) % Velocidades.Length;
            Time.timeScale = Velocidades[velocidad];
            Anotar("Velocidad del juego x" + Velocidades[velocidad]);
        }

        void Anotar(string texto)
        {
            registro.Insert(0, $"[{Time.timeSinceLevelLoad,5:0.0}s] {texto}");
            if (registro.Count > 10) registro.RemoveAt(registro.Count - 1);
        }

        // ---------------- Panel ----------------

        GUIStyle titulo, normal;

        void OnGUI()
        {
            float s = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            if (titulo == null)
            {
                titulo = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 15 };
                normal = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true };
            }

            float x = Screen.width / s - 330f;
            if (!panel)
            {
                if (GUI.Button(new Rect(x + 170f, 10f, 150f, 26f), "Revisión (F1)")) panel = true;
                return;
            }

            GUILayout.BeginArea(new Rect(x, 10f, 320f, 640f), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Revisión del nivel", titulo);
            if (GUILayout.Button("X", GUILayout.Width(26f))) panel = false;
            GUILayout.EndHorizontal();

            if (jefe != null)
            {
                string nombre = jefe.GetType().Name.Replace("Jefe", "");
                GUILayout.Label($"<b>{nombre}</b>   Fase <b><size=18>{jefe.Fase}</size></b> / 3", normal);
                Rect barra = GUILayoutUtility.GetRect(300f, 16f);
                GUI.Box(barra, GUIContent.none);
                float f = jefe.vidaMaxima > 0f ? jefe.Vida / jefe.vidaMaxima : 0f;
                var antes = GUI.color;
                GUI.color = jefe.Fase == 1 ? new Color(0.3f, 0.9f, 0.4f) : jefe.Fase == 2 ? new Color(1f, 0.8f, 0.2f) : new Color(1f, 0.3f, 0.25f);
                GUI.DrawTexture(new Rect(barra.x + 2f, barra.y + 2f, (barra.width - 4f) * f, barra.height - 4f), Texture2D.whiteTexture);
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(barra.x + barra.width * 2f / 3f, barra.y, 2f, barra.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(barra.x + barra.width / 3f, barra.y, 2f, barra.height), Texture2D.whiteTexture);
                GUI.color = antes;
                string estado = jefe.Derrotado ? "<color=#ff6666>derrotado</color>"
                              : !jefe.Activo ? "<color=#aaaaaa>esperando al robot</color>"
                              : jefe.Vulnerable ? "<color=#ffdd55>VULNERABLE (ventana de castigo)</color>"
                              : "<color=#88ddff>atacando</color>";
                GUILayout.Label($"Vida {jefe.Vida:0.0} / {jefe.vidaMaxima:0}   ·   {estado}", normal);
            }
            else GUILayout.Label("No hay jefe en esta escena", normal);

            GUILayout.Space(6f);
            GUILayout.Label("Cámara y robot", titulo);
            if (GUILayout.Button(camaraLibre ? "Cámara libre: ON  (F2)" : "Cámara libre: OFF  (F2)")) CamaraLibre(!camaraLibre);
            if (GUILayout.Button("Mirar al jefe")) MirarAlJefe();
            if (GUILayout.Button("Robot a la arena  (F3)")) RobotALaArena();
            if (GUILayout.Button(modoDios ? "Modo dios: ON  (F4)" : "Modo dios: OFF  (F4)")) modoDios = !modoDios;

            GUILayout.Space(6f);
            GUILayout.Label("Jefe", titulo);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-10 % vida (F5)")) QuitarVida(0.1f);
            if (GUILayout.Button("Siguiente fase (F6)")) SiguienteFase();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Aturdir 3 s (F7)")) Aturdir();
            if (GUILayout.Button("Reiniciar jefe")) ReiniciarJefe();
            GUILayout.EndHorizontal();
            if (GUILayout.Button($"Velocidad x{Velocidades[velocidad]}  (F8)")) CambiarVelocidad();

            GUILayout.Space(6f);
            GUILayout.Label("Registro", titulo);
            foreach (var r in registro) GUILayout.Label(r, normal);
            if (camaraLibre) GUILayout.Label("<i>WASD mover · Espacio/Ctrl subir/bajar · Shift rápido · botón derecho mirar</i>", normal);
            GUILayout.EndArea();
        }
    }
}
#endif
