using TMPro;
using Unit404.Integrante4.Core;
using UnityEngine;

// Pulsing "Mensaje de Ada" card floating above a checkpoint (ODD S61, T60).
// Entering the checkpoint shows it once, only announcing Ada ("Ada te quiere decir algo", "Presiona T");
// T hides it and the HUD's Ada panel shows the hint for the next stretch (ODD S67, S68).
// E stays Integrante 1's key (activate the terminal and open the chip folder).
public class AdaCheckpointMessage : MonoBehaviour
{
    public int level = 1;
    public int index = 1;
    public GameObject card;
    public TMP_Text lineText;
    public LevelNarrator narrator;
    public KeyCode dismissKey = KeyCode.T;

    readonly AdaCard state = new AdaCard();
    Vector3 baseScale = Vector3.one;

    void Awake()
    {
        if (card != null)
        {
            baseScale = card.transform.localScale;
            card.SetActive(false);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) Show();
    }

    void Update()
    {
        if (!state.Visible) return;
        if (Time.timeScale > 0f && Input.GetKeyDown(dismissKey)) { Hide(); return; }
        if (card != null) card.transform.localScale = baseScale * AdaCard.Pulse(Time.unscaledTime);
    }

    void LateUpdate()
    {
        // Billboard: the card always faces the camera (side view in 2.5D, chase camera in 3D).
        Camera cam = Camera.main;
        if (state.Visible && card != null && cam != null) card.transform.rotation = cam.transform.rotation;
    }

    public void Show()
    {
        if (!state.Enter()) return;
        if (lineText != null) lineText.text = AdaCard.Announcement;
        if (card != null) card.SetActive(true);
    }

    public void Hide()
    {
        if (!state.Visible) return;
        state.Dismiss();
        if (card != null) card.SetActive(false);
        if (narrator != null) narrator.OnCheckpointHint(index);
    }
}
