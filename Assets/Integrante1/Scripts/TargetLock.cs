using UnityEngine;

// Q: fija al Enemigo o Jefe mas cercano dentro de un cono frontal (solo en 3D, GDD 5.1).
// Con objetivo fijado, el Pulso y los chips de disparo apuntan hacia el aunque el robot no lo mire.
public class TargetLock : MonoBehaviour
{
    public KeyCode lockKey = KeyCode.Q;
    public float range = 35f;
    public float coneHalfAngle = 40f;
    public float loseRange = 50f;

    PlayerController controller;

    public Transform Target { get; private set; }

    void Start()
    {
        controller = GetComponent<PlayerController>();
    }

    void Update()
    {
        bool planar = controller != null && controller.Mode == FlightMode.Mode2_5D;
        if (planar)
        {
            if (Target != null) Release();
            return;
        }

        if (Target != null && (!Target.gameObject.activeInHierarchy ||
            (CenterOf(Target) - transform.position).sqrMagnitude > loseRange * loseRange))
            Release();

        if (Time.timeScale > 0f && Input.GetKeyDown(lockKey))
        {
            if (Target != null) Release();
            else Acquire();
        }
    }

    // Unity devuelve "null" para objetos destruidos: Target se limpia en Update.
    public void Release()
    {
        bool had = Target != null;
        Target = null;
        if (had) GameEvents.RaiseLockOnChanged(false);
    }

    public bool Acquire()
    {
        Vector3 forward = controller != null ? controller.AimForward : transform.forward;
        Transform best = null;
        float bestDist = float.MaxValue;

        foreach (string tag in new[] { Tags.Enemigo, Tags.Jefe })
        {
            foreach (var go in GameObject.FindGameObjectsWithTag(tag))
            {
                Vector3 to = CenterOf(go.transform) - transform.position;
                float dist = to.magnitude;
                if (dist > range || Vector3.Angle(forward, to) > coneHalfAngle) continue;
                if (dist < bestDist) { bestDist = dist; best = go.transform; }
            }
        }

        if (best == null) return false;
        Target = best;
        GameEvents.RaiseLockOnChanged(true);
        return true;
    }

    public static Vector3 CenterOf(Transform t)
    {
        var col = t.GetComponentInChildren<Collider>();
        return col != null ? col.bounds.center : t.position;
    }
}
