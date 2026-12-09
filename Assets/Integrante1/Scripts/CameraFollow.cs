using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset2D = new Vector3(0f, 2f, -15f);
    public Vector3 offset3D = new Vector3(0f, 4f, -10f);
    public float smoothTime = 0.25f;

    // Acercan la camara para aprovechar el espacio. Son campos nuevos: las escenas ya guardadas
    // toman estos valores sin tocar sus offsets.
    [Range(0.4f, 1f)] public float distanceScale2D = 0.65f;
    [Range(0.4f, 1f)] public float distanceScale3D = 0.8f;
    // 2.5D: la camara se adelanta hacia donde se mueve el robot (mas espacio util al frente).
    public float lookAhead2D = 0.5f;
    public float maxLookAhead2D = 3f;

    // 3D: colision de camara. Si un muro (pasillos de China, cajas de los jefes...) queda entre el robot
    // y la camara, esta se acerca al instante hasta quedar delante del muro y vuelve despacio al soltarlo.
    [Header("3D: colision con muros")]
    public bool avoidWalls3D = true;
    [Tooltip("Radio de la esfera que se lanza: deja margen para que el plano cercano no atraviese el muro.")]
    public float collisionRadius = 0.35f;
    [Tooltip("Distancia extra que se separa la camara de la superficie golpeada.")]
    public float wallPadding = 0.2f;
    [Tooltip("Altura sobre el robot desde la que se comprueba la linea de vision.")]
    public float pivotHeight = 1f;
    [Tooltip("Distancia minima al pivote: mas cerca la camara se meteria dentro del robot.")]
    public float minDistance = 1.2f;
    [Tooltip("Segundos que tarda en volver a la distancia normal cuando el muro deja de estorbar.")]
    public float recoverTime = 0.35f;
    [Tooltip("Capas que bloquean la camara. Por defecto todo menos jugador, enemigos, jefes, proyectiles y coleccionables.")]
    public LayerMask obstacleLayers = DefaultObstacleMask();

    Vector3 velocity;
    Rigidbody targetBody;
    float lookAheadX;
    float lookAheadVel;

    // Posicion ideal suavizada (sin colision) y distancia permitida actual al pivote.
    Vector3 idealPos;
    bool idealReady;
    float allowedDist = float.MaxValue;
    float allowedDistVel;
    readonly RaycastHit[] hits = new RaycastHit[16];

    // Capas del TagManager: 2 Ignore Raycast, 5 UI, 6 Player, 7 Enemigo, 8 Jefe, 9 Proyectil, 11 Coleccionable.
    // Fijas porque LayerMask.NameToLayer no puede llamarse al construir un MonoBehaviour.
    static LayerMask DefaultObstacleMask()
        => ~((1 << 2) | (1 << 5) | (1 << 6) | (1 << 7) | (1 << 8) | (1 << 9) | (1 << 11));

    void OnEnable() { idealReady = false; }

    void LateUpdate()
    {
        if (target == null) return;

        if (LevelSettings.Instance != null && LevelSettings.Instance.mode == FlightMode.Mode2_5D)
        {
            if (targetBody == null) targetBody = target.GetComponent<Rigidbody>();
            float wantedAhead = targetBody != null
                ? Mathf.Clamp(targetBody.linearVelocity.x * lookAhead2D, -maxLookAhead2D, maxLookAhead2D)
                : 0f;
            lookAheadX = Mathf.SmoothDamp(lookAheadX, wantedAhead, ref lookAheadVel, 0.6f);
            Vector3 desired = new Vector3(
                target.position.x + offset2D.x + lookAheadX,
                target.position.y + offset2D.y * distanceScale2D,
                offset2D.z * distanceScale2D);
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
            transform.rotation = Quaternion.identity;
            idealReady = false;
        }
        else
        {
            // Solo el giro en Y (guinada): la camara no se voltea cuando el robot se inclina.
            var pc = target.GetComponent<PlayerController>();
            float yawDeg = pc != null ? pc.Yaw3D : target.eulerAngles.y;
            Quaternion yaw = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 desired = target.position + yaw * (offset3D * distanceScale3D);

            // El suavizado trabaja sobre la posicion ideal; la colision se aplica despues, sin retraso,
            // para que la camara nunca se quede atrapada detras de un muro mientras alcanza al robot.
            if (!idealReady) { idealPos = transform.position; idealReady = true; }
            idealPos = Vector3.SmoothDamp(idealPos, desired, ref velocity, smoothTime);

            transform.position = avoidWalls3D ? ResolveWalls(idealPos) : idealPos;
            transform.LookAt(target);
        }
    }

    Vector3 ResolveWalls(Vector3 wanted)
    {
        Vector3 pivot = target.position + Vector3.up * pivotHeight;
        Vector3 toCam = wanted - pivot;
        float wantedDist = toCam.magnitude;
        if (wantedDist < 0.001f) return wanted;
        Vector3 dir = toCam / wantedDist;

        float freeDist = wantedDist;
        int count = Physics.SphereCastNonAlloc(pivot, collisionRadius, dir, hits, wantedDist,
            obstacleLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit h = hits[i];
            if (IgnoreCollider(h.collider)) continue;
            // distance 0 = la esfera ya empieza solapada (pivote pegado al muro): se acerca al minimo.
            float d = h.distance <= 0f ? 0f : h.distance - wallPadding;
            if (d < freeDist) freeDist = d;
        }
        freeDist = Mathf.Clamp(freeDist, Mathf.Min(minDistance, wantedDist), wantedDist);

        // Se acerca al instante; se aleja suavemente para no dar tirones al dejar atras un pilar.
        if (freeDist < allowedDist) { allowedDist = freeDist; allowedDistVel = 0f; }
        else allowedDist = Mathf.SmoothDamp(allowedDist, freeDist, ref allowedDistVel, recoverTime);
        allowedDist = Mathf.Min(allowedDist, wantedDist);

        return pivot + dir * allowedDist;
    }

    bool IgnoreCollider(Collider c)
    {
        if (c == null) return true;
        Transform t = c.transform;
        if (t == target || t.IsChildOf(target)) return true;
        if (c.CompareTag("Player") || c.CompareTag("Enemigo") || c.CompareTag("Jefe")) return true;
        // Cuerpos dinamicos (enemigos, cajas que caen, jefes con fisica) no deben empujar la camara.
        Rigidbody rb = c.attachedRigidbody;
        if (rb != null && !rb.isKinematic) return true;
        return false;
    }
}
