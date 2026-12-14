using System.Collections;
using Unit404.Integrante4.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

// Loading scene: LoadSceneAsync with a progress bar, activating the target once ready.
public class LoadingScreen : MonoBehaviour
{
    public RectTransform barFill;
    public TMP_Text percentText;
    public TMP_Text titleText;
    public Image background;
    public Sprite[] cultureBackgrounds; // 0 = default, 1-4 = the culture of the scene being loaded (T35)
    public float minSeconds = 1.5f;

    LoadingTimelineView timeline;
    public LoadingTimelineView Timeline => timeline;

    IEnumerator Start()
    {
        string target = SceneLoader.Target;
        if (titleText != null) titleText.text = ScreenArt.LoadingTitle(target);
        int culture = ScreenArt.CultureOf(target);
        if (background != null && cultureBackgrounds != null && culture < cultureBackgrounds.Length && cultureBackgrounds[culture] != null)
            background.sprite = cultureBackgrounds[culture];
        BuildTimeline(target, culture);

        AsyncOperation op = SceneManager.LoadSceneAsync(target);
        op.allowSceneActivation = false;
        float elapsed = 0f;
        while (!LoadProgress.CanActivate(op.progress, elapsed, minSeconds))
        {
            elapsed += Time.unscaledDeltaTime;
            Show(op.progress);
            yield return null;
        }
        Show(LoadProgress.ReadyThreshold);
        op.allowSceneActivation = true;
    }

    // GDD 11.3: the bar becomes a timeline of the eight cultures (LoadingTimelineView); the title moves up to make room.
    void BuildTimeline(string target, int culture)
    {
        Transform canvas = titleText != null ? titleText.canvas.transform : barFill != null ? barFill.root : null;
        if (canvas == null) return;
        if (barFill != null && barFill.parent != null) barFill.parent.gameObject.SetActive(false);
        Move(canvas.Find("Etiqueta"), -160f);
        if (titleText != null) Move(titleText.transform, -228f);
        if (percentText != null)
        {
            var p = (RectTransform)percentText.transform;
            p.anchoredPosition = new Vector2(LoadingTimelineView.Width / 2f + 80f, -385f);
            p.sizeDelta = new Vector2(140f, 44f);
        }
        Color accent = culture > 0 && ColorUtility.TryParseHtmlString(CulturePalette.AccentHex(culture), out Color c)
            ? c : new Color32(0xFF, 0x9A, 0x2E, 0xFF);
        timeline = LoadingTimelineView.Create(canvas, target, SaveSystem.LastCompletedLevel, titleText != null ? titleText.font : null,
            percentText != null ? percentText.font : null, accent);
        // Right above the background, so the title and the label stay on top of its dark band.
        if (background != null && background.transform.parent == canvas)
            timeline.transform.SetSiblingIndex(background.transform.GetSiblingIndex() + 1);
    }

    static void Move(Transform t, float y)
    {
        if (t is RectTransform r) r.anchoredPosition = new Vector2(r.anchoredPosition.x, y);
    }

    void Show(float raw)
    {
        if (timeline != null) timeline.SetProgress(LoadProgress.Normalize(raw));
        if (percentText != null) percentText.text = LoadProgress.Format(raw);
        if (barFill != null)
        {
            Vector2 max = barFill.anchorMax;
            max.x = LoadProgress.Normalize(raw);
            barFill.anchorMax = max;
        }
    }
}
