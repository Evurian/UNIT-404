using UnityEngine;

// Contrato entre los chips del jugador (Integrante 1) y los enemigos y jefes (Integrantes 2 y 3).
// Cada enemigo implementa solo las interfaces que le apliquen, en el mismo objeto o en un padre del collider.

// Recibe dano de Pulso, Embestida, Cronoespada, Llamarada y proyectiles reflejados.
public interface IDamageable
{
    void TakeDamage(float amount);
}

// Onda de eco: aturde N segundos.
public interface IStunnable
{
    void Stun(float seconds);
}

// Onda de eco: revela enemigos ocultos (por ejemplo Camazotz a oscuras) N segundos.
public interface IRevealable
{
    void Reveal(float seconds);
}

// Sacerdote del ritual: Onda de eco lo cancela a distancia.
public interface IRitual
{
    bool IsChanting { get; }
    void Interrupt();
}

// Proyectil enemigo: Escudo espejo lo devuelve en la direccion indicada.
// Al reflejarse debe danar a enemigos (IDamageable) y dejar de danar al jugador.
public interface IReflectable
{
    void Reflect(Vector3 newDirection);
}
