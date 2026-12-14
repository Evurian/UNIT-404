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
        [Range(0f, 1f)] public float danoFueraDeVentana = 0.45f;
        [Tooltip("Segundos de respiro entre un ciclo de ataques y el siguiente.")]
        public float descansoEntreTurnos = 1.3f;

        [Header("Arena")]
        public float arenaInicioX = 120f;
        public float arenaFinX = 160f;
        [Tooltip("Mitad del ancho de la arena en Z.")]
        public float arenaMedioZ = 4f;

        [Header("Movimiento")]
        [Tooltip("Radio del cuerpo: al tocar al robot a esta distancia el jefe se para y lo empuja en vez de atravesarlo.")]
        public float radio = 1.2f;
        [Tooltip("Escalón máximo que sube o baja andando; más alto es un muro o un borde y se para.")]
        public float pasoMaximo = 0.7f;

        [Header("Referencias")]
        public Animator animator;
        [Tooltip("Material de los anillos de aviso y de la onda de los empujes (OndaEmpuje); lo pone el constructor de niveles.")]
        public Material materialOnda;
        public Color colorOnda = new Color(0.75f, 0.92f, 1f, 0.9f);

        /// <summary>Escala del cuerpo (la de la raíz del jefe: el constructor los agranda, Supay crece en la fase 3). Las
        /// distancias del cuerpo (radio, a qué altura dispara, hasta dónde llega un golpe) crecen con ella.</summary>
        public float Escala => Mathf.Max(0.01f, transform.lossyScale.y);
        /// <summary>Alcance de un ataque pensado para el jefe a escala 1: crece lo que crece su cuerpo.</summary>
        protected float Alcance(float base1) => base1 + radio * (Escala - 1f);

        public float Vida { get; protected set; }
        public int Fase { get; private set; } = 1;
        public bool Vulnerable { get; protected set; }
        public bool Activo { get; private set; }
        public bool Derrotado { get; private set; }

        /// <summary>vida actual y vida máxima (para una barra de vida del HUD).</summary>
        public event Action<float, float> OnVidaCambiada;
        public event Action<int> OnFaseCambiada;

        /// <summary>Aviso de lo que hace un jefe, para sus sonidos y su música (Integrante 2, SonidosJefes58): la acción
        /// (el estado de Animar, o "_inicio", "_dano", "_fase2", "_proyectil", "_peligro", "_empuje"...), dónde ocurre y,
        /// en los avisos, cuántos segundos faltan para el golpe. No cambia nada del combate.</summary>
        public static event Action<JefeBase, string, Vector3, float> OnAccion;
        protected void Avisar(string accion, Vector3? donde = null, float espera = 0f)
            => OnAccion?.Invoke(this, accion, donde ?? transform.position, espera);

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
        /// <summary>Los jefes que vuelan (Camazotz) no se pegan al suelo: se mueven siempre por el aire.</summary>
        protected virtual bool Vuela => false;

        int capaSuelo;
        int ultimoFotogramaAereo = -10;     // mientras dura una CargaAerea no se le pega al suelo

        protected virtual void Awake()
        {
            Vida = vidaMaxima;
            posicionInicial = transform.position;
            rotacionInicial = transform.rotation;
            suelo = transform.position.y;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            capaSuelo = LayerMask.GetMask("Entorno");
            if (capaSuelo == 0) capaSuelo = ~0;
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
            // Un jefe que no vuela vuelve al suelo si se ha quedado en el aire (p. ej. aturdido a mitad de un salto).
            if (!Vuela && Time.frameCount - ultimoFotogramaAereo > 2)
            {
                float y = SueloEn(transform.position, 1.5f);   // también si se ha quedado por debajo de una superficie curva (las páginas del Libro)
                if (!float.IsNaN(y) && Mathf.Abs(transform.position.y - y) > 0.01f)
                {
                    var p = transform.position;
                    p.y = transform.position.y > y ? Mathf.MoveTowards(p.y, y, 12f * LocalTime.Delta(p)) : y;
                    transform.position = p;
                }
            }
        }

        /// <summary>Altura del suelo (capa Entorno) bajo p, buscando desde `encima` metros por arriba; NaN si no hay.</summary>
        protected float SueloEn(Vector3 p, float encima = 1.5f)
        {
            var o = new Vector3(p.x, p.y + encima, p.z);
            float mejor = float.NaN, dist = float.MaxValue;
            foreach (var h in Physics.RaycastAll(o, Vector3.down, encima + 40f, capaSuelo, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.distance < dist) { dist = h.distance; mejor = h.point.y; }
            }
            return mejor;
        }

        /// <summary>¿El robot está pegado al jefe (a menos de radio + 0.6 en planta, a escala, y a su altura)?</summary>
        protected bool TocaAlJugador(Vector3 p)
        {
            if (jugador == null) return false;
            Vector3 d = jugador.position - p;
            float alto = d.y;
            d.y = 0f;
            return d.magnitude < radio * Escala + 0.6f && alto > -1f && alto < 3f * Escala;
        }

        public bool EnArena(Vector3 p) => p.x >= arenaInicioX && p.x <= arenaFinX;

        IEnumerator Combate()
        {
            Avisar("_inicio");
            yield return AlEmpezar();
            while (!Derrotado)
            {
                yield return Turno(Fase);
                yield return null;
                yield return Descanso(descansoEntreTurnos);
            }
        }

        // ---------------- Contrato del Integrante 1 ----------------

        public virtual void TakeDamage(float cantidad) => Danar(Vulnerable ? cantidad : cantidad * danoFueraDeVentana);

        /// <summary>Daño que no depende de la ventana de castigo (p. ej. romper los espejos de Tezcatlipoca).</summary>
        public void DanoDirecto(float cantidad)
        {
            if (!Derrotado && Activo) Avisar("_dano_directo");
            Danar(cantidad);
        }

        void Danar(float cantidad)
        {
            if (Derrotado || !Activo) return;
            Vida = Mathf.Max(0f, Vida - cantidad);
            OnVidaCambiada?.Invoke(Vida, vidaMaxima);
            if (Vida > 0f) Avisar("_dano");
            if (Vida <= 0f) { StartCoroutine(Morir()); return; }
            int nueva = FaseSegunVida(Vida, vidaMaxima);
            if (nueva > Fase)
            {
                Fase = nueva;
                OnFaseCambiada?.Invoke(Fase);
                Avisar("_fase" + Fase);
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
            Avisar("_reinicio");
            transform.SetPositionAndRotation(posicionInicial, rotacionInicial);
            OnVidaCambiada?.Invoke(Vida, vidaMaxima);
            AlReiniciar();
            Animar(EstadoReposo);
        }

        // ---------------- Utilidades de los turnos ----------------

        /// <summary>Cruza a un clip del FBX por su nombre sin prefijo ("Picada" -> "CMZ_Picada").</summary>
        protected void Animar(string estado, float mezcla = 0.15f)
        {
            Avisar(estado);
            if (animator == null || animator.runtimeAnimatorController == null) return;
            string nombre = Prefijo + estado;
            if (animator.HasState(0, Animator.StringToHash(nombre))) animator.CrossFadeInFixedTime(nombre, mezcla);
        }

        /// <summary>Respiro entre rondas; el jefe que vuela lo pasa planeando.</summary>
        protected virtual IEnumerator Descanso(float segundos) => Esperar(segundos);

        protected IEnumerator Esperar(float segundos)
        {
            for (float t = 0f; t < segundos; t += LocalTime.Delta(transform.position)) yield return null;
        }

        /// <summary>El jefe queda expuesto: recibe el daño completo durante `segundos`.</summary>
        protected IEnumerator VentanaDeCastigo(float segundos, string estado = null)
        {
            if (estado != null) Animar(estado);
            Avisar("_castigo");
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

        protected virtual Vector3 DentroDeArena(Vector3 p, float margen = 2f)
        {
            p.x = Mathf.Clamp(p.x, arenaInicioX + margen, arenaFinX - margen);
            p.z = Mathf.Clamp(p.z, -arenaMedioZ + 0.5f, arenaMedioZ - 0.5f);
            return p;
        }

        protected Vector3 PuntoAlAzarEnArena(float altura = 0f)
            => new Vector3(UnityEngine.Random.Range(arenaInicioX + 3f, arenaFinX - 3f), suelo + altura, UnityEngine.Random.Range(-arenaMedioZ + 1f, arenaMedioZ - 1f));

        // ---------------- Biblioteca común de ataques ----------------

        /// <summary>Carga a pie: va hacia `destino` pegado al suelo; se para en los bordes, ante un escalón demasiado alto y
        /// al tocar al robot (lo empuja en vez de atravesarlo). Los jefes que vuelan hacen una CargaAerea. Al terminar avisa
        /// si tocó al jugador.</summary>
        protected IEnumerator Carga(Vector3 destino, float velocidad, Action<bool> alTerminar = null)
        {
            if (Vuela) { yield return CargaAerea(destino, velocidad, alTerminar); yield break; }
            bool toco = false;
            while (true)
            {
                Vector3 p = transform.position, plano = new Vector3(destino.x, p.y, destino.z);
                if ((plano - p).sqrMagnitude < 0.0025f) break;
                Vector3 paso = Vector3.MoveTowards(p, plano, velocidad * LocalTime.Delta(p));
                if (TocaAlJugador(paso)) { toco = true; EmpujarAlTocar(); break; }
                float y = SueloEn(paso);
                if (float.IsNaN(y) || Mathf.Abs(y - p.y) > pasoMaximo) break;   // borde o muro: no se sale del escenario
                paso.y = y;
                transform.position = paso;
                yield return null;
            }
            alTerminar?.Invoke(toco);
        }

        /// <summary>Carga por el aire (picadas, saltos): línea recta hacia `destino` sin bajar del suelo; se para al tocar al
        /// robot y lo empuja. Mientras dura no se le pega al suelo.</summary>
        protected IEnumerator CargaAerea(Vector3 destino, float velocidad, Action<bool> alTerminar = null)
        {
            bool toco = false;
            while ((transform.position - destino).sqrMagnitude > 0.0025f)
            {
                ultimoFotogramaAereo = Time.frameCount;
                Vector3 p = transform.position;
                Vector3 paso = Vector3.MoveTowards(p, destino, velocidad * LocalTime.Delta(p));
                if (TocaAlJugador(paso)) { toco = true; EmpujarAlTocar(); break; }
                float y = SueloEn(paso, 1f);
                bool posado = !float.IsNaN(y) && paso.y < y;
                if (posado) paso.y = y;
                transform.position = paso;
                // el destino quedaba bajo el suelo (p. ej. una página más alta): termina al llegar en planta
                if (posado && new Vector2(destino.x - paso.x, destino.z - paso.z).sqrMagnitude < 0.0025f) break;
                yield return null;
            }
            ultimoFotogramaAereo = Time.frameCount;
            alTerminar?.Invoke(toco);
        }

        protected void EmpujarAlTocar()
        {
            Golpear();
            Vector3 d = jugador.position - transform.position;
            d.y = 0f;
            Empujar(transform.position, radio * Escala + 1.5f, 7f, (d.sqrMagnitude > 0.01f ? d.normalized : -transform.forward) + Vector3.up * 0.4f);
        }

        /// <summary>Golpe cuerpo a cuerpo: como el jefe se para antes de atravesar al robot, sus colliders no llegan a chocar.
        /// Un instante aparece un trigger con tag Jefe sobre el robot y el contrato del Integrante 1 (PlayerCollisions) hace
        /// el resto: quita una vida, respeta la invulnerabilidad y, si el robot va en Embestida, el daño se lo lleva el jefe.</summary>
        protected void Golpear()
        {
            if (jugador == null) return;
            Avisar("_toque", jugador.position);
            var g = new GameObject("Golpe_Jefe");
            g.transform.SetParent(transform, true);
            g.transform.position = jugador.position;
            g.tag = "Jefe";
            var s = g.AddComponent<SphereCollider>();
            s.isTrigger = true;
            s.radius = 0.6f / Mathf.Max(0.01f, transform.lossyScale.x);
            Destroy(g, 0.15f);
        }

        /// <summary>Proyectil: capa Proyectil con tag Enemigo; el Escudo espejo lo puede devolver.</summary>
        protected ProyectilJefe Proyectil(Vector3 desde, Vector3 velocidad, float tamano, Color color, bool gravedad = false, float danoReflejado = 3f)
        {
            Avisar("_proyectil", desde);
            return ProyectilJefe.Crear(desde, velocidad, tamano, color, gravedad, danoReflejado);
        }

        /// <summary>Área: empuja al jugador si está a menos de `radio`.</summary>
        protected void Empujar(Vector3 centro, float radio, float fuerza, Vector3? direccion = null)
        {
            if (jugador == null) return;
            Avisar("_empuje", centro);
            OndaEmpuje.Onda(centro, radio, colorOnda, materialOnda);   // se ve de dónde sale y hasta dónde llega
            Vector3 d = jugador.position - centro;
            if (d.magnitude > radio) return;
            var rb = jugador.GetComponent<Rigidbody>();
            if (rb == null) return;
            Vector3 dir = (direccion ?? new Vector3(d.x, 0.3f, d.z)).normalized;
            rb.AddForce(dir * fuerza, ForceMode.VelocityChange);
            OndaEmpuje.Flecha(jugador, dir, colorOnda, materialOnda);   // y hacia dónde sale el robot
        }

        /// <summary>Aviso de un empuje: anillo en el suelo con el alcance que se llena durante `segundos` (la carga).</summary>
        protected void AvisoEmpuje(Vector3 centro, float radio, float segundos)
        {
            Avisar("_avisoempuje", centro, segundos);
            OndaEmpuje.Aviso(centro, radio, segundos / Mathf.Max(0.01f, LocalTime.Scale(centro)), colorOnda, materialOnda);
        }

        /// <summary>Peligro del escenario: marca la zona `aviso` segundos y luego la vuelve dañina `duracion` segundos.</summary>
        protected AreaPeligro Peligro(Vector3 centro, Vector3 tamano, float aviso, float duracion, Color color)
        {
            Avisar("_peligro", centro, aviso);
            return AreaPeligro.Crear(centro, tamano, aviso, duracion, color);
        }

        /// <summary>Invocación: criaturas que persiguen al jugador.</summary>
        protected EsbirroJefe Invocar(Vector3 pos, Color color, float velocidad = 3.5f, float vida = 2f)
        {
            Avisar("_invocar", pos);
            return EsbirroJefe.Crear(pos, color, velocidad, vida);
        }
    }
}
