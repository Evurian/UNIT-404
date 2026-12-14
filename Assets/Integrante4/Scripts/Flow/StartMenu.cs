using TMPro;
using Unit404.Integrante4.Core;
using UnityEngine;

// Inicio: "Jugar" starts a new game and "Continuar" (only with saved progress) opens the next level,
// both through Integrante 1's SaveSystem (ODD integracion S5d).
public class StartMenu : MonoBehaviour
{
    public GameObject continueButton;

    void Start()
    {
        if (continueButton != null) continueButton.SetActive(SaveSystem.HasProgress);
        AnimarLogo();
    }

    // Efecto de error del logo (GDD 11.1) sobre el titulo que ya esta en la escena.
    void AnimarLogo()
    {
        foreach (TMP_Text texto in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            if (texto.name == "Titulo" && texto.GetComponent<LogoGlitch>() == null)
                texto.gameObject.AddComponent<LogoGlitch>();
    }

    public void Play()
    {
        SaveSystem.NewGame();
        SceneLoader.Go(SceneFlow.Next(SceneLoader.StartScene));
    }

    public void Continue() => SceneLoader.Go(SceneFlow.ContinueScene(SaveSystem.NextLevel));
    public void ShowCredits() => SceneLoader.Go("Creditos");

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
