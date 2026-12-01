using System;
using System.Collections;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Base común de los jefes 5 a 8 (GDD §8): máquina de estados por turnos con 3 fases, ventana de castigo,
    /// reinicio a la fase 1 cuando el jugador reaparece y biblioteca de ataques (carga, proyectil, área, invocación y
    /// peligro del escenario). Cumple el contrato de combate del Integrante 1 (IDamageable, IStunnable).
    /// Todo lo que se mueve usa LocalTime para respetar el chip Ralentí cronal.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public abstract class JefeBase : MonoBehaviour, IDamageable, IStunnable
    {
        [Header("Vida")]
        public float vidaMaxima = 60f;
        [Tooltip("Fracción del daño que entra fuera de la ventana de castigo.")]
        [Range(0f, 1f)] public float danoFueraDeVentana = 0.3f;

        [Header("Arena")]
        public float arenaInicioX = 120f;
        public float arenaFinX = 160f;
        [Tooltip("Mitad del ancho de la arena en Z.")]
        public float arenaMedioZ = 4f;

        [Header("Referencias")]
        public Animator animator;

        public float Vida { get; protected set; }
        public int Fase { get; private set; } = 1;
        public bool Vulnerable { get; protected set; }
        public bool Activo { get; private set; }
        public bool Derrotado { get; private set; }

        /// <summary>vida actual y vida máxima (para una barra de vida del HUD).</summary>
        public event Action<float, float> OnVidaCambiada;
        public event Action<int> OnFaseCambiada;

        protected Transform jugador;
        protected Vector3 posicionInicial;
        protected Quaternion rotacionInicial;
        protected float suelo;
        Coroutine combate;

        protected abstract string Prefijo { get; }                  // prefijo de los clips: "CMZ_", "SPY_", ...
        protected abstract IEnumerator Turno(int fase);              // un ciclo de ataques de la fase
        protected virtual IEnumerator AlEmpezar() { yield break; }
        protected virtual void AlCambiarFase(int fase) { }
        protected virtual void AlReiniciar() { }
        protected virtual string EstadoReposo => "Reposo";

        protected virtual void Awake()
        {
            Vida = vidaMaxima;
            posicionInicial = transform.position;
            rotacionInicial = transform.rotation;
            suelo = transform.position.y;
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        // Al reaparecer el jugador (Integrante 1) el jefe vuelve a la fase 1 con toda la vida (GDD §8).
        protected virtual void OnEnable() => GameEvents.OnPlayerRespawned += Reiniciar;
        protected virtual void OnDisable() => GameEvents.OnPlayerRespawned -= Reiniciar;

        protected virtual void Update()
        {
            if (animator != null) animator.speed = LocalTime.Scale(transform.position);
            if (Derrotado) return;
            if (jugador == null)
            {
                var j = GameObject.FindWithTag("Player");
                if (j == null) return;
                jugador = j.transform;
            }
            if (!Activo && EnArena(jugador.position))
            {
                Activo = true;
                combate = StartCoroutine(Combate());
            }
        }

        public bool EnArena(Vector3 p) => p.x >= arenaInicioX && p.x <= arenaFinX;

        IEnumerator Combate()
        {
            yield return AlEmpezar();
            while (!Derrotado)
            {
                yield return Turno(Fase);
                yield return null;
            }
        }

        // ---------------- Contrato del Integrante 1 ----------------

        public virtual void TakeDamage(float cantidad) => Danar(Vulnerable ? cantidad : cantidad * danoFueraDeVentana);

        /// <summary>Daño que no depende de la ventana de castigo (p. ej. romper los espejos de Tezcatlipoca).</summary>
        public void DanoDirecto(float cantidad) => Danar(cantidad);

        void Danar(float cantidad)
        {
            if (Derrotado || !Activo) return;
            Vida = Mathf.Max(0f, Vida - cantidad);
            OnVidaCambiada?.Invoke(Vida, vidaMaxima);
            if (Vida <= 0f) { StartCoroutine(Morir()); return; }
            int nueva = FaseSegunVida(Vida, vidaMaxima);
            if (nueva > Fase)
            {
                Fase = nueva;
                OnFaseCambiada?.Invoke(Fase);
                AlCambiarFase(Fase);
            }
        }

        /// <summary>Onda de eco: interrumpe el ataque y abre la ventana de castigo mientras dure.</summary>
        public virtual void Stun(float segundos)
        {
            if (Derrotado || !Activo) return;
            if (combate != null) StopCoroutine(combate);
            combate = StartCoroutine(AturdidoYSeguir(segundos));
        }

        public static int FaseSegunVida(float vida, float maxima) => vida > maxima * 2f / 3f ? 1 : vida > maxima / 3f ? 2 : 3;

        IEnumerator AturdidoYSeguir(float segundos)
        {
            yield return VentanaDeCastigo(segundos, "Aturdido");
            combate = StartCoroutine(Combate());
        }

        IEnumerator Morir()
        {
            Derrotado = true;
            Vulnerable = false;
            if (combate != null) StopCoroutine(combate);
            AlMorir();
            Animar("Muerte");
            GameEvents.RaiseBossDefeated();
            yield return Esperar(3f);
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        }

        protected virtual void AlMorir() { }

        void Reiniciar()
        {
            if (Derrotado) return;
            StopAllCoroutines();
            Vida = vidaMaxima;
            Fase = 1;
            Activo = false;
            Vulnerable = false;
            transform.SetPositionAndRotation(posicionInicial, rotacionInicial);
            OnVidaCambiada?.Invoke(Vida, vidaMaxima);
            AlReiniciar();
            Animar(EstadoReposo);
        }

        // ---------------- Utilidades de los turnos ----------------

        /// <summary>Cruza a un clip del FBX por su nombre sin prefijo ("Picada" -> "CMZ_Picada").</summary>
        protected void Animar(string estado, float mezcla = 0.15f)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            string nombre = Prefijo + estado;
            if (animator.HasState(0, Animator.StringToHash(nombre))) animator.CrossFadeInFixedTime(nombre, mezcla);
        }

        protected IEnumerator Esperar(float segundos)
        {
            for (float t = 0f; t < segundos; t += LocalTime.Delta(transform.position)) yield return null;
        }

        /// <summary>El jefe queda expuesto: recibe el daño completo durante `segundos`.</summary>
        protected IEnumerator VentanaDeCastigo(float segundos, string estado = null)
        {
            if (estado != null) Animar(estado);
            Vulnerable = true;
            yield return Esperar(segundos);
            Vulnerable = false;
            Animar(EstadoReposo);
        }

        protected Vector3 PosJugador => jugador != null ? jugador.position : transform.position + transform.forward * 5f;

        protected void MirarJugador()
        {
            Vector3 d = PosJugador - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
        }

        protected Vector3 DentroDeArena(Vector3 p, float margen = 2f)
        {
            p.x = Mathf.Clamp(p.x, arenaInicioX + margen, arenaFinX - margen);
            p.z = Mathf.Clamp(p.z, -arenaMedioZ + 0.5f, arenaMedioZ - 0.5f);
            return p;
        }

        protected Vector3 PuntoAlAzarEnArena(float altura = 0f)
            => new Vector3(UnityEngine.Random.Range(arenaInicioX + 3f, arenaFinX - 3f), suelo + altura, UnityEngine.Random.Range(-arenaMedioZ + 1f, arenaMedioZ - 1f));

        // ---------------- Biblioteca común de ataques ----------------

        /// <summary>Carga: se lanza hacia `destino`. Al terminar avisa si tocó al jugador por el camino.</summary>
        protected IEnumerator Carga(Vector3 destino, float velocidad, Action<bool> alTerminar = null)
        {
            bool toco = false;
            while ((transform.position - destino).sqrMagnitude > 0.04f)
            {
                transform.position = Vector3.MoveTowards(transform.position, destino, velocidad * LocalTime.Delta(transform.position));
                if (jugador != null && (jugador.position - transform.position).sqrMagnitude < 2.5f * 2.5f) toco = true;
                yield return null;
            }
            alTerminar?.Invoke(toco);
        }

        /// <summary>Proyectil: capa Proyectil con tag Enemigo; el Escudo espejo lo puede devolver.</summary>
        protected ProyectilJefe Proyectil(Vector3 desde, Vector3 velocidad, float tamano, Color color, bool gravedad = false, float danoReflejado = 3f)
            => ProyectilJefe.Crear(desde, velocidad, tamano, color, gravedad, danoReflejado);

        /// <summary>Área: empuja al jugador si está a menos de `radio`.</summary>
        protected void Empujar(Vector3 centro, float radio, float fuerza, Vector3? direccion = null)
        {
            if (jugador == null) return;
            Vector3 d = jugador.position - centro;
            if (d.magnitude > radio) return;
            var rb = jugador.GetComponent<Rigidbody>();
            if (rb == null) return;
            Vector3 dir = (direccion ?? new Vector3(d.x, 0.3f, d.z)).normalized;
            rb.AddForce(dir * fuerza, ForceMode.VelocityChange);
        }

        /// <summary>Peligro del escenario: marca la zona `aviso` segundos y luego la vuelve dañina `duracion` segundos.</summary>
        protected AreaPeligro Peligro(Vector3 centro, Vector3 tamano, float aviso, float duracion, Color color)
            => AreaPeligro.Crear(centro, tamano, aviso, duracion, color);

        /// <summary>Invocación: criaturas que persiguen al jugador.</summary>
        protected EsbirroJefe Invocar(Vector3 pos, Color color, float velocidad = 3.5f, float vida = 2f)
            => EsbirroJefe.Crear(pos, color, velocidad, vida);
    }
}
