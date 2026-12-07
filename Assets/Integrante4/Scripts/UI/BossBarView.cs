using TMPro;
using Unit404.Integrante3.Jefes;
using BossBase = Unit404.Integrante3.Jefes.JefeBase;   // Integrante 2 has a global JefeBase too
using UnityEngine;
using UnityEngine.UI;

// Boss life bar of levels 5-8 (ODD integracion S6, T11). Reads Integrante 3's boss events (OnVidaCambiada,
// OnFaseCambiada) and fades the rest of the HUD while El Olvido erases the interface (OnBorrarInterfaz).
public class BossBarView : MonoBehaviour
{
    public GameObject root;
    public Image fill;
    public TMP_Text title;
    public TMP_Text phase;
    public CanvasGroup interfaceGroup;   // the HUD that El Olvido erases

    BossBase boss;

    // 0..1 share of life left; a dead or unset boss reads as empty.
    public static float Share(float life, float max) => max <= 0f ? 0f : Mathf.Clamp01(life / max);

    public static string BossName(BossBase boss) => boss is JefeOlvido ? "El Olvido" : boss.GetType().Name.Replace("Jefe", "");

    void OnEnable()
    {
        JefeOlvido.OnBorrarInterfaz += Erase;
        boss = FindFirstObjectByType<BossBase>();
        if (boss == null) { if (root != null) root.SetActive(false); return; }
        boss.OnVidaCambiada += ShowLife;
        boss.OnFaseCambiada += ShowPhase;
        if (title != null) title.text = BossName(boss);
        ShowLife(boss.Vida, boss.vidaMaxima);
        ShowPhase(boss.Fase);
    }

    void OnDisable()
    {
        JefeOlvido.OnBorrarInterfaz -= Erase;
        if (boss == null) return;
        boss.OnVidaCambiada -= ShowLife;
        boss.OnFaseCambiada -= ShowPhase;
        boss = null;
    }

    // The bar shows while the fight is on: from the first activation until the boss falls. Life is re-read every
    // frame too: the boss may run Awake after this OnEnable, and then its first life value would be missed.
    void Update()
    {
        if (boss == null) return;
        if (root != null) root.SetActive(boss.Activo && !boss.Derrotado);
        ShowLife(boss.Vida, boss.vidaMaxima);
    }

    void ShowLife(float life, float max)
    {
        if (fill != null) fill.fillAmount = Share(life, max);
    }

    void ShowPhase(int value)
    {
        if (phase != null) phase.text = "Fase " + value;
    }

    void Erase(float erased)
    {
        if (interfaceGroup != null) interfaceGroup.alpha = Mathf.Lerp(1f, 0.1f, Mathf.Clamp01(erased));
    }
}
