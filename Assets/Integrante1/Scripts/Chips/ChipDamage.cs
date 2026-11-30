using System.Collections.Generic;
using UnityEngine;

// Busca IDamageable / IStunnable / IRevealable / IRitual en el collider o en sus padres.
public static class ChipDamage
{
    public static bool Apply(Collider c, float amount, HashSet<object> alreadyHit = null)
    {
        if (c == null) return false;
        var target = c.GetComponentInParent<IDamageable>();
        if (target == null) return false;
        if (alreadyHit != null && !alreadyHit.Add(target)) return false;
        target.TakeDamage(amount);
        return true;
    }

    // Dano en arco: todos los objetivos dentro de un radio y de un angulo alrededor de 'forward'.
    public static int Arc(Vector3 origin, Vector3 forward, float radius, float halfAngle, float amount, Transform ignore)
    {
        var done = new HashSet<object>();
        int count = 0;
        foreach (var c in Physics.OverlapSphere(origin, radius, ~0, QueryTriggerInteraction.Collide))
        {
            if (ignore != null && c.transform.IsChildOf(ignore)) continue;
            Vector3 to = c.bounds.center - origin;
            if (to.sqrMagnitude > 0.0001f && Vector3.Angle(forward, to) > halfAngle) continue;
            if (Apply(c, amount, done)) count++;
        }
        return count;
    }

    public static IEnumerable<T> InRadius<T>(Vector3 origin, float radius, Transform ignore) where T : class
    {
        var done = new HashSet<T>();
        foreach (var c in Physics.OverlapSphere(origin, radius, ~0, QueryTriggerInteraction.Collide))
        {
            if (ignore != null && c.transform.IsChildOf(ignore)) continue;
            var t = c.GetComponentInParent<T>();
            if (t != null && done.Add(t)) yield return t;
        }
    }
}
