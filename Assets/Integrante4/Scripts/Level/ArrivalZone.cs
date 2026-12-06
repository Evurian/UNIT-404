using UnityEngine;

// Arrival zone over the portal pad (ODD S62, T61): reaching the middle of the arrival temple completes the level,
// with no speed or tilt condition, so the summary always shows where the glowing circle says.
// Integrante 1's landing (PlayerCollisions) may raise the same event later; LevelNarrator ignores the repeat.
public class ArrivalZone : MonoBehaviour
{
    bool arrived;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) Arrive();
    }

    public void Arrive()
    {
        if (arrived) return;
        arrived = true;
        GameEvents.RaiseLevelCompleted();
    }
}
