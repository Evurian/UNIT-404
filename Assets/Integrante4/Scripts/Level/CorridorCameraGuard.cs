using Unit404.Integrante4.Core;
using UnityEngine;

// Level 4 walled corridor (ODD arte-hud S17, T23): runs after whichever camera script moved the Main Camera this frame
// (Integrante 1's CameraFollow or the test ThirdPersonCamera) and keeps it between the hillside walls, so a wall never
// stands between the camera and the robot at the start or when the player turns. Outside the corridor it does nothing.
[DefaultExecutionOrder(1000)]
public class CorridorCameraGuard : MonoBehaviour
{
    public Transform target;
    [Tooltip("Corridor span along X, from the decorative entrance to the end of the hillside walls.")]
    public float xMin = -56f, xMax = 40f;
    [Tooltip("Largest |z| the camera may take: a little inside the walls' inner face.")]
    public float halfWidth = 3.9f;
    [Tooltip("Above this height the camera already looks over the walls and is left alone.")]
    public float wallTop = 13f;

    void LateUpdate()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player == null) return;
            target = player.transform;
        }
        Vector3 p = transform.position;
        float z = CorridorCameraMath.ConstrainZ(target.position.x, p.y, p.z, xMin, xMax, halfWidth, wallTop);
        if (Mathf.Approximately(z, p.z)) return;
        transform.position = new Vector3(p.x, p.y, z);
        transform.LookAt(target);
    }
}
