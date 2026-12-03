using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset2D = new Vector3(0f, 2f, -15f);
    public Vector3 offset3D = new Vector3(0f, 4f, -10f);
    public float smoothTime = 0.25f;

    public float yawSmoothTime = 0.15f;

    Vector3 velocity;
    float yawActual, yawVelocidad;
    bool yawIniciado;

    void LateUpdate()
    {
        if (target == null) return;

        if (LevelSettings.Instance != null && LevelSettings.Instance.mode == FlightMode.Mode2_5D)
        {
            Vector3 desired = new Vector3(target.position.x + offset2D.x, target.position.y + offset2D.y, offset2D.z);
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
            transform.rotation = Quaternion.identity;
        }
        else
        {
            // Solo el giro en Y (guinada): la camara no se voltea cuando el robot se inclina.
            // El rumbo sale del frente proyectado (eulerAngles.y salta 180 grados si el robot pasa de
            // 90 grados de inclinacion) y se suaviza.
            var pc = target.GetComponent<PlayerController>();
            float rumbo = pc != null ? pc.Heading : target.eulerAngles.y;
            if (!yawIniciado) { yawActual = rumbo; yawIniciado = true; }
            yawActual = Mathf.SmoothDampAngle(yawActual, rumbo, ref yawVelocidad, yawSmoothTime);
            Quaternion yaw = Quaternion.Euler(0f, yawActual, 0f);
            Vector3 desired = target.position + yaw * offset3D;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
            transform.LookAt(target);
        }
    }
}
