using System.Collections;
using TMPro;
using UnityEngine;

// Skippable text sequence (intro, epilogue, credits, farewell). Space/Enter/Esc skips.
public class StoryScene : MonoBehaviour
{
    public enum Script { Intro, Epilogue, Credits, Farewell }

    public Script script;
    public TMP_Text text;
    public float fadeSeconds = 0.6f;
    public float secondsPerLine = 3.5f;
    public string nextScene = SceneLoader.StartScene;

    public float statsSeconds = 30f;              // Cierre: how long the statistics stay before going back to Inicio

    public ClosingStatsView Stats { get; private set; }
    public EpilogueBook Book { get; private set; }
    bool Farewell => script == Script.Farewell;

    IEnumerator Start()
    {
        // GDD 11.8: the epilogue is the illustrated Book of Humanity, when its pages are in Resources/Epilogo.
        if (script == Script.Epilogue && text != null && EpilogueBook.Available)
        {
            text.text = "";
            Book = EpilogueBook.Create(text.canvas.transform, text.font);
            yield return Book.Play(SkipPressed);
            Finish();
            yield break;
        }
        string[] lines = Lines();
        for (int i = 0; i < lines.Length; i++)
        {
            if (text != null) text.text = lines[i];
            bool keep = Farewell && i == lines.Length - 1;          // Ada's goodbye stays above the statistics
            float t = 0f;
            while (t < secondsPerLine)
            {
                if (SkipPressed()) { if (Farewell) break; Finish(); yield break; }
                t += Time.unscaledDeltaTime;
                // each line fades in and out instead of cutting
                float fade = keep ? t : Mathf.Min(t, secondsPerLine - t);
                if (text != null) text.alpha = Mathf.Clamp01(fade / fadeSeconds);
                yield return null;
            }
            if (Farewell && t < secondsPerLine) break;
        }
        if (Farewell) yield return ShowStats();
        Finish();
    }

    // GDD 11.8: after "Gracias por recordar", the statistics of the game; a key (or statsSeconds) goes back to Inicio.
    IEnumerator ShowStats()
    {
        if (text == null) yield break;
        string[] lines = Lines();
        text.text = lines[lines.Length - 1];
        text.alpha = 1f;
        var r = text.rectTransform;
        r.anchoredPosition = new Vector2(r.anchoredPosition.x, 345f);
        r.sizeDelta = new Vector2(r.sizeDelta.x, 110f);
        var help = text.canvas.transform.Find("Ayuda");
        TMP_Text body = help != null ? help.GetComponent<TMP_Text>() : null;
        if (body != null)
        {
            body.text = "Espacio para volver al inicio";
            var h = body.rectTransform;
            h.anchoredPosition = new Vector2(h.anchoredPosition.x - 120f, h.anchoredPosition.y);
            h.sizeDelta = new Vector2(h.sizeDelta.x + 240f, h.sizeDelta.y);
        }
        Stats = ClosingStatsView.Create(text.canvas.transform, ClosingStatsView.FromSave(), text.font, body != null ? body.font : text.font);
        float t = 0f;
        yield return null;                                         // the key that skipped the line does not skip this too
        while (t < statsSeconds)
        {
            if (SkipPressed())
            {
                if (!Stats.Done) Stats.Finish();
                else yield break;
            }
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    string[] Lines()
    {
        switch (script)
        {
            case Script.Intro: return Unit404.Integrante4.Core.StoryScripts.Intro;
            case Script.Epilogue: return Unit404.Integrante4.Core.StoryScripts.Epilogue;
            case Script.Credits: return Unit404.Integrante4.Core.StoryScripts.Credits;
            default: return Unit404.Integrante4.Core.StoryScripts.Farewell;
        }
    }

    static bool SkipPressed() => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape);

    void Finish() => SceneLoader.Go(nextScene);
}
