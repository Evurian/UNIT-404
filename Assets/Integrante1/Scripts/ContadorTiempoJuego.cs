using UnityEngine;
using UnityEngine.SceneManagement;

// Tiempo de juego para la pantalla de cierre (GDD 11.8): cuenta los segundos dentro de los niveles con Time.deltaTime,
// asi que la pausa (timeScale 0), los menus y las cinematicas no cuentan. Lo guarda en SaveSystem cada 15 s, al
// cambiar de escena y al salir. Se crea solo al arrancar el juego.
public class ContadorTiempoJuego : MonoBehaviour
{
    public const float CadaCuanto = 15f;

    static ContadorTiempoJuego instancia;
    public static ContadorTiempoJuego Instancia => instancia;

    float pendiente, desdeGuardado;
    bool contando;

    public float Pendiente => pendiente;
    public bool Contando => contando;

    // Solo los niveles: "Nivel1_Mesopotamia"... "Nivel8_Archivo".
    public static bool Cuenta(string escena) => escena != null && escena.StartsWith("Nivel");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar() => Asegurar();

    public static ContadorTiempoJuego Asegurar()
    {
        if (instancia == null)
        {
            var go = new GameObject("ContadorTiempoJuego");
            DontDestroyOnLoad(go);
            instancia = go.AddComponent<ContadorTiempoJuego>();
        }
        return instancia;
    }

    void Awake()
    {
        if (instancia != null && instancia != this) { Destroy(gameObject); return; }
        instancia = this;
        contando = Cuenta(SceneManager.GetActiveScene().name);
        SceneManager.activeSceneChanged += AlCambiar;
    }

    void OnDestroy()
    {
        SceneManager.activeSceneChanged -= AlCambiar;
        Guardar();
        if (instancia == this) instancia = null;
    }

    void AlCambiar(Scene antes, Scene ahora)
    {
        Guardar();
        contando = Cuenta(ahora.name);
    }

    void Update()
    {
        if (!contando) return;
        pendiente += Time.deltaTime;
        desdeGuardado += Time.unscaledDeltaTime;
        if (desdeGuardado >= CadaCuanto) Guardar();
    }

    void OnApplicationQuit() => Guardar();

    public void Guardar()
    {
        desdeGuardado = 0f;
        if (pendiente <= 0f) return;
        SaveSystem.AddPlayTime(pendiente);
        pendiente = 0f;
        PlayerPrefs.Save();
    }
}
