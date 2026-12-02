using System.Collections.Generic;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Murciélago de los enjambres de Camazotz (fase 3). Sale de una grieta de la caverna, revolotea delante de ella un
    /// momento (el robot lo ve venir: ojos encendidos en la oscuridad) y se lanza contra el robot en línea casi recta: corrige
    /// poco la dirección, así que se puede esquivar. Tras golpear o pasar de largo se aleja y desaparece.
    /// Tag Enemigo con trigger: el golpe lo cobra el contrato del Integrante 1 (PlayerCollisions); IDamageable (Embestida,
    /// disparos) e IStunnable (Onda de eco).
    /// </summary>
    public class MurcielagoCamazotz : MonoBehaviour, IDamageable, IStunnable
    {
        public float velocidadVuelo = 5f;
        [Tooltip("Velocidad al lanzarse contra el robot.")]
        public float velocidadAtaque = 8f;
        [Tooltip("Grados por segundo que corrige la dirección al lanzarse (poco: se puede esquivar).")]
        public float giro = 70f;
        public float vida = 1f;
        public float vidaUtil = 14f;

        /// <summary>Murciélagos vivos (Camazotz limita cuántos hay a la vez y los quita al reiniciar).</summary>
        public static readonly List<MurcielagoCamazotz> Vivos = new List<MurcielagoCamazotz>();

        public enum Estado { Salir, Revolotear, Lanzarse, Alejarse }
        public Estado Actual { get; private set; }

        Vector3 punto, direccion;
        float espera, t, edad, aturdido, ritmo, angulo;
        Transform jugador;
        Collider col;
        Animator anim;

        void Awake()
        {
            col = GetComponent<Collider>();
            anim = GetComponentInChildren<Animator>();
            ritmo = Random.Range(0.9f, 1.25f);
            angulo = Random.Range(0f, Mathf.PI * 2f);
        }

        void OnEnable() => Vivos.Add(this);
        void OnDisable() => Vivos.Remove(this);

        /// <summary>Sale por la grieta `salida` hacia `normal` (dentro de la arena) y espera `espera` s antes de lanzarse.</summary>
        public void Salir(Vector3 salida, Vector3 normal, float espera)
        {
            transform.position = salida;
            Vector3 lado = Vector3.Cross(Vector3.up, normal).normalized;
            punto = salida + normal * Random.Range(2.5f, 3.5f) + lado * Random.Range(-1.5f, 1.5f) + Vector3.up * Random.Range(-0.8f, 0.6f);
            transform.rotation = Quaternion.LookRotation(normal);
            this.espera = espera;
            Actual = Estado.Salir;
            t = 0f;
        }

        void Update()
        {
            float dt = LocalTime.Delta(transform.position);
            if (anim != null) anim.speed = LocalTime.Scale(transform.position) * ritmo * (aturdido > 0f ? 0.3f : 1f);
            edad += dt;
            if (edad > vidaUtil) { Destroy(gameObject); return; }
            if (aturdido > 0f) { aturdido -= dt; transform.position += Vector3.down * 0.8f * dt; return; }
            if (jugador == null) { var j = GameObject.FindWithTag("Player"); if (j != null) jugador = j.transform; }
            Vector3 antes = transform.position;
            t += dt;
            switch (Actual)
            {
                case Estado.Salir:
                    transform.position = Vector3.MoveTowards(antes, punto, velocidadVuelo * dt);
                    if ((transform.position - punto).sqrMagnitude < 0.04f) { Actual = Estado.Revolotear; t = 0f; }
                    break;
                case Estado.Revolotear:   // vueltas cortas delante de la grieta: el aviso antes del ataque
                    angulo += 4f * dt;
                    Vector3 orbita = punto + new Vector3(Mathf.Cos(angulo) * 0.8f, Mathf.Sin(angulo * 2f) * 0.25f, Mathf.Sin(angulo) * 0.8f);
                    transform.position = Vector3.MoveTowards(antes, orbita, velocidadVuelo * dt);
                    if (t >= espera && jugador != null)
                    {
                        direccion = (Objetivo() - transform.position).normalized;
                        Actual = Estado.Lanzarse; t = 0f;
                    }
                    break;
                case Estado.Lanzarse:
                    Vector3 hacia = Objetivo() - transform.position;
                    if (Vector3.Dot(hacia, direccion) < 0f || t > 3.5f) { Alejarse(); break; }   // pasó de largo
                    direccion = Vector3.RotateTowards(direccion, hacia.normalized, giro * Mathf.Deg2Rad * dt, 0f);
                    transform.position += direccion * velocidadAtaque * dt;
                    break;
                case Estado.Alejarse:
                    direccion = Vector3.RotateTowards(direccion, (direccion + Vector3.up * 1.5f).normalized, 2f * dt, 0f);
                    transform.position += direccion * velocidadVuelo * dt;
                    if (t > 1.5f) Destroy(gameObject);
                    break;
            }
            Vector3 mov = transform.position - antes;
            if (mov.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mov), 10f * dt);
        }

        Vector3 Objetivo() => jugador.position + Vector3.up * 0.4f;

        void Alejarse()
        {
            Actual = Estado.Alejarse;
            t = 0f;
            if (direccion == Vector3.zero) direccion = transform.forward;
            if (col != null) col.enabled = false;
        }

        void OnTriggerEnter(Collider otro)
        {
            if (otro.CompareTag("Player")) Alejarse();   // golpea una vez (el daño lo pone PlayerCollisions) y se va
        }

        public void TakeDamage(float cantidad) { vida -= cantidad; if (vida <= 0f) Destroy(gameObject); }
        public void Stun(float segundos) => aturdido = segundos;
    }
}
