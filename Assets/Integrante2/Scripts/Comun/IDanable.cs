// Todo lo que pueda recibir dano de los chips del jugador (jefes, enemigos,
// sacerdotes, criaturas) implementa esta interfaz.
// Los chips del Integrante 1 solo necesitan hacer:
//     var d = otro.GetComponentInParent<IDanable>();
//     if (d != null) d.RecibirDano(cantidad);
public interface IDanable
{
    void RecibirDano(float cantidad);
}
