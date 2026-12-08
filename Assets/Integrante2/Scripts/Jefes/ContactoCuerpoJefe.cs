using UnityEngine;

// Golpes por contacto con el cuerpo del modelo (la cola de Tiamat, los anillos de Apofis, las patas
// de Cronos). Va en el objeto del jefe, junto a su Rigidbody.
//
// El cuerpo lleva colliders en sus huesos (CollidersCuerpo, al crear el prefab) que NO tienen el tag
// Jefe: debe haber un solo objeto con ese tag por nivel y el fijado de objetivo los tomaria como jefes
// aparte. Como el jugador decide el golpe por el tag del collider que toca, aqui se hace lo mismo que
// hace con el tag Jefe (PlayerCollisions.HitByEnemy): con la Embestida el jefe recibe el dano y el
// jugador no; si no, el jugador pierde una vida. Los choques con la capsula del jefe (tag Jefe) los
// sigue resolviendo el jugador, asi que no hay golpes dobles.
public class ContactoCuerpoJefe : MonoBehaviour
{
    void OnCollisionEnter(Collision choque)
    {
        if (choque.contactCount == 0) return;
        Resolver(choque.GetContact(0).thisCollider, choque.collider);
    }

    // Devuelve true si el contacto se resolvio aqui (golpe al jugador o Embestida al jefe).
    public static bool Resolver(Collider propio, Collider otro)
    {
        if (propio == null || propio.CompareTag(Tags.Jefe)) return false;   // la capsula: la maneja el jugador
        if (!DanoJugador.EsJugador(otro)) return false;

        ChipAbilities chips = otro.GetComponentInParent<ChipAbilities>();
        if (chips != null && chips.IsRamming)
            chips.RamHit(propio);          // busca IDamageable en el padre: el jefe
        else
            DanoJugador.Golpear(otro);
        return true;
    }
}
