using UnityEngine;

[DefaultExecutionOrder(-100)]
public class LevelSettings : MonoBehaviour
{
    public static LevelSettings Instance { get; private set; }

    public FlightMode mode = FlightMode.Mode2_5D;

    // 1 a 8. Con 0 se deduce del nombre de la escena ("Nivel3_Grecia" -> 3).
    public int levelNumber = 0;

    // true: el sobrante viene del guardado del nivel anterior. false: se usa fuelCarryOver (pruebas).
    public bool useSavedCarryOver = true;
    public float fuelCarryOver = 0f;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static FlightMode CurrentMode
    {
        get
        {
            if (Instance == null)
            {
                Debug.LogWarning("No hay LevelSettings en la escena: se usa el modo 3D por defecto.");
                return FlightMode.Mode3D;
            }
            return Instance.mode;
        }
    }

    public static int CurrentLevel
    {
        get
        {
            if (Instance != null && Instance.levelNumber > 0) return Instance.levelNumber;
            return LevelFromSceneName(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }

    public static int LevelFromSceneName(string sceneName)
    {
        for (int i = 1; i <= 8; i++)
            if (sceneName.StartsWith("Nivel" + i + "_")) return i;
        return 0;
    }

    // Solo el nivel 1 empieza sin sobrante; en los demas, lo que sobro al terminar el nivel anterior (tope en FuelSystem).
    public static float CarryOver
    {
        get
        {
            if (Instance != null && !Instance.useSavedCarryOver) return Instance.fuelCarryOver;
            return SaveSystem.FuelCarryInto(CurrentLevel);
        }
    }
}
