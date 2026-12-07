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

    Vector3 velocity;
    Rigidbody targetBody;
    float lookAheadX;
    float lookAheadVel;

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
        }
        else
        {
            // Solo el giro en Y (guinada): la camara no se voltea cuando el robot se inclina.
            var pc = target.GetComponent<PlayerController>();
            float yawDeg = pc != null ? pc.Yaw3D : target.eulerAngles.y;
            Quaternion yaw = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 desired = target.position + yaw * (offset3D * distanceScale3D);
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
            transform.LookAt(target);
        }
    }
}
