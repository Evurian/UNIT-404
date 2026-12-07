using UnityEngine;

// Decorative sky and air life (ODD integrante-4-arte-hud, T5/T6): clouds, birds, sun and drifting motes ride with the
// camera so they stay in view, move slowly on their own and wrap around instead of leaving. Never touches gameplay.
public class AmbientDrift : MonoBehaviour
{
    [Tooltip("Share of the camera's X movement this object copies (1 = glued to the screen, 0 = fixed in the world).")]
    public float followFactor = 0.9f;
    [Tooltip("Own drift in metres per second along X (negative = towards the start of the level).")]
    public float drift;
    [Tooltip("Half width of the band the object wraps around, in metres; 0 = no wrapping.")]
    public float wrapHalfWidth = 90f;
    [Tooltip("Wing-beat amplitude (scale) and speed for birds; 0 = none.")]
    public float flapAmount;
    public float flapSpeed = 9f;
    [Tooltip("Turn the sprite round the vertical axis so its face always looks at the camera (3D levels).")]
    public bool faceCamera;

    Vector3 home, baseScale;
    float cameraStartX, travelled, phase;

    void Start()
    {
        home = transform.position;
        baseScale = transform.localScale;
        phase = Random.value * 10f;
        var cam = Camera.main;
        cameraStartX = cam != null ? cam.transform.position.x : 0f;
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        travelled += drift * Time.deltaTime;
        float follow = (cam.transform.position.x - cameraStartX) * followFactor;
        float offset = travelled;
        if (wrapHalfWidth > 0f)
        {
            float span = wrapHalfWidth * 2f;
            offset = Mathf.Repeat(travelled + wrapHalfWidth, span) - wrapHalfWidth;
        }
        Vector3 p = home;
        p.x += follow + offset;
        if (flapAmount > 0f) p.y += Mathf.Sin(Time.time * 1.7f + phase) * 0.6f;
        transform.position = p;
        if (faceCamera)
        {
            Vector3 away = p - cam.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(away);
        }
        if (flapAmount > 0f)
        {
            var s = baseScale;
            s.y *= 1f + Mathf.Sin(Time.time * flapSpeed + phase) * flapAmount;
            transform.localScale = s;
        }
    }
}
