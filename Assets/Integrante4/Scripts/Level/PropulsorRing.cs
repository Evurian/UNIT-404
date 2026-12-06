using Unit404.Integrante4.Core;
using UnityEngine;

// Integrante 1 pushes along the ring's transform.up, so it follows the player's travel direction (ODD S51).
// FixedUpdate runs before the physics step, so the direction is set before OnTriggerEnter fires.
// The trigger is a sphere (turning it changes only the push) and the hoop child keeps its facing (ODD S55).
// Softer push (ODD S59): the ring takes back part of PlayerCollisions.ringImpulse in its own trigger callback,
// so Integrante 1's script stays untouched and both impulses land in the same physics step.
public class PropulsorRing : MonoBehaviour
{
    public Transform visual;
    [Range(0f, 1f)] public float strength = 0.6f;

    Rigidbody player;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        var collisions = other.GetComponentInParent<PlayerCollisions>();
        Rigidbody body = other.attachedRigidbody;
        if (collisions == null || body == null) return;
        float counter = RingMath.CounterImpulse(collisions.ringImpulse, strength);
        body.AddForce(-transform.up * counter, ForceMode.Impulse);
    }

    void FixedUpdate()
    {
        if (player == null) player = FindPlayer();
        Aim(player != null ? player.linearVelocity : Vector3.zero);
    }

    public void Aim(Vector3 velocity)
    {
        Quaternion facing = visual != null ? visual.rotation : Quaternion.identity;
        RingMath.PushDirection(velocity.x, velocity.y, velocity.z, out float x, out float y, out float z);
        transform.up = new Vector3(x, y, z);
        if (visual != null) visual.rotation = facing;
    }

    static Rigidbody FindPlayer()
    {
        foreach (GameObject go in GameObject.FindGameObjectsWithTag("Player"))
            if (go.TryGetComponent(out Rigidbody body)) return body;
        return null;
    }
}
