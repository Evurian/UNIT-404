using System.Collections.Generic;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Amaru, serpiente del Uku Pacha con cabeza de llama, que invoca Supay (GDD §7.2 y §8.7). Emerge del suelo entre
    /// brasas, repta pegado al suelo hacia el robot girando poco a poco (se puede esquivar) y, al tenerlo cerca, se alza y
    /// muerde. Tras morder (o al acabar su tiempo) se hunde de nuevo en el suelo y desaparece.
    /// Tag Enemigo con trigger en la cabeza y la parte delantera: el golpe lo cobra el contrato del Integrante 1
    /// (PlayerCollisions); IDamageable (disparos, Embestida) e IStunnable (Onda de eco).
    /// Animaciones del modelo (Amaru.fbx): Reptar (bucle) y Ataque.
    /// </summary>
    public class AmaruSupay : MonoBehaviour, IDamageable, IStunnable
    {
        public float velocidad = 3f;
        [Tooltip("Grados por segundo que gira hacia el robot mientras repta.")]
        public float giro = 110f;
        public float vida = 2f;
        public float vidaUtil = 16f;
        [Tooltip("Distancia (a la cabeza) a la que se alza y muerde.")]
        public float alcanceMordisco = 2.2f;
        public float tiempoEmerger = 0.8f, tiempoHundirse = 0.7f;
        [Tooltip("Lo que queda bajo el suelo antes de emerger y al hundirse.")]
        public float profundidad = 1.4f;

        /// <summary>Amarus vivos (Supay los quita al reiniciar la pelea).</summary>
        public static readonly List<AmaruSupay> Vivos = new List<AmaruSupay>();

        public enum Estado { Emerger, Reptar, Morder, Hundirse }
        public Estado Actual { get; private set; }
        public int Mordiscos { get; private set; }

        float suelo, t, edad, aturdido;
        bool colocado;
        Transform jugador;
        Animator anim;

        void Awake() => anim = GetComponentInChildren<Animator>();
        void OnEnable() => Vivos.Add(this);
        void OnDisable() => Vivos.Remove(this);

        /// <summary>Emerge en `pos` (su Y es el suelo) mirando hacia `mirando`.</summary>
        public void Emerger(Vector3 pos, Vector3 mirando)
        {
            colocado = true;
            suelo = pos.y;
            mirando.y = 0f;
            transform.rotation = Quaternion.LookRotation(mirando.sqrMagnitude > 0.01f ? mirando : Vector3.forward);
            transform.position = pos + Vector3.down * profundidad;
            Cambiar(Estado.Emerger);
        }

        void Start()
        {
            if (!colocado) Emerger(transform.position, transform.forward);   // colocado a mano en la escena
        }

        void Cambiar(Estado e)
        {
            Actual = e; t = 0f;
            if (e == Estado.Hundirse) foreach (var c in GetComponents<Collider>()) c.enabled = false;   // ya no golpea
            if (anim == null) return;
            anim.CrossFade(e == Estado.Morder ? "Ataque" : "Reptar", 0.12f, 0, 0f);
        }

        void Update()
        {
            float dt = LocalTime.Delta(transform.position);
            if (anim != null) anim.speed = LocalTime.Scale(transform.position) * (aturdido > 0f ? 0.2f : Actual == Estado.Reptar ? velocidad / 3f : 1f);
            edad += dt; t += dt;
            if (aturdido > 0f) { aturdido -= dt; return; }
            if (jugador == null) { var j = GameObject.FindWithTag("Player"); if (j != null) jugador = j.transform; }
            if (edad > vidaUtil && Actual != Estado.Hundirse) Cambiar(Estado.Hundirse);

            switch (Actual)
            {
                case Estado.Emerger:                                       // sube del suelo, con la cabeza por delante
                {
                    float u = Mathf.Clamp01(t / tiempoEmerger);
                    Altura(Mathf.Lerp(-profundidad, 0f, 1f - (1f - u) * (1f - u)));
                    Avanzar(dt * 0.5f);
                    if (u >= 1f) Cambiar(Estado.Reptar);
                    break;
                }
                case Estado.Reptar:
                    Girar(dt);
                    Avanzar(dt);
                    Altura(0f);
                    if (jugador != null && Plano(jugador.position - Cabeza).magnitude < alcanceMordisco) Cambiar(Estado.Morder);
                    break;
                case Estado.Morder:                                        // se echa atrás y lanza la cabeza (clip Ataque, ~1 s)
                    if (t > 0.35f && t < 0.6f) Avanzar(dt * 1.6f);
                    if (t > 1.05f) { Mordiscos++; Cambiar(Estado.Reptar); }
                    break;
                case Estado.Hundirse:
                {
                    float u = Mathf.Clamp01(t / tiempoHundirse);
                    Altura(-profundidad * u * u);
                    Avanzar(dt * 0.4f);
                    if (u >= 1f) Destroy(gameObject);
                    break;
                }
            }
        }

        // La cabeza va por delante del pivote (el cuerpo queda detrás).
        Vector3 Cabeza => transform.position + transform.forward * 0.5f * transform.localScale.z;

        static Vector3 Plano(Vector3 v) { v.y = 0f; return v; }

        void Girar(float dt)
        {
            if (jugador == null) return;
            Vector3 hacia = Plano(jugador.position - transform.position);
            if (hacia.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(hacia), giro * dt);
        }

        void Avanzar(float dt) => transform.position += Plano(transform.forward).normalized * velocidad * dt;

        void Altura(float y)
        {
            var p = transform.position; p.y = suelo + y; transform.position = p;
        }

        public void TakeDamage(float cantidad)
        {
            vida -= cantidad;
            if (vida <= 0f && Actual != Estado.Hundirse) Cambiar(Estado.Hundirse);
        }

        public void Stun(float segundos) => aturdido = segundos;

        void OnTriggerEnter(Collider otro)
        {
            if (otro.CompareTag("Player") && Actual != Estado.Hundirse) Cambiar(Estado.Hundirse);   // golpea una vez y se hunde
        }
    }
}
