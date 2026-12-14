using System.Collections;
using System.Linq;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Camazotz (jefe 5, GDD §8.5), en la Casa de los Murciélagos.
    /// Vuelo: entre ataques planea en círculo alrededor del robot subiendo y bajando; las picadas salen de un lado al azar
    /// y a una altura distinta cada vez, en curva (Bézier) que baja en diagonal, pasa rasante por el robot y remonta.
    /// Fase 1: picadas y chillido que empuja. Fase 2: la caverna se apaga y Camazotz se funde con la oscuridad: queda una
    /// silueta tenue con los ojos encendidos, y se ve entero al chillar o si la Onda de eco lo revela (IRevealable).
    /// Fase 3: chilla y de las grietas de la caverna (lejos del robot, para que los vea venir) salen enjambres de
    /// murciélagos (MurcielagoCamazotz); sigue atacando en picada.
    /// Ventana de castigo: si falla la picada choca contra el suelo y queda aturdido.
    /// </summary>
    public class JefeCamazotz : JefeBase, IRevealable
    {
        [Header("Camazotz")]
        public float alturaVuelo = 6f;
        [Tooltip("Alturas (sobre el suelo, a los pies) entre las que elige cada picada y por las que planea.")]
        public float alturaMinima = 3.5f, alturaMaxima = 7f;
        [Tooltip("Distancia al robot desde la que empieza la picada y a la que lo rodea al planear.")]
        public float distanciaPicada = 7.5f;
        public float velocidadVuelo = 5.5f;
        public float velocidadPicada = 10f;
        [Tooltip("Segundos que anuncia la picada (se pliega y aparece la marca bajo el robot) antes de lanzarse.")]
        public float anuncioPicada = 0.75f;
        public Color colorMarca = new Color(1f, 0.25f, 0.15f, 0.95f);
        public float aturdidoTrasFallo = 3f;
        public Light luzArena;
        [Tooltip("Opacidad de la silueta en la fase 2 cuando no chilla ni está revelado.")]
        [Range(0f, 1f)] public float alfaOculto = 0.12f;
        [Tooltip("Segundos que tarda en aparecer o fundirse con la oscuridad.")]
        public float fundido = 0.35f;
        public Color colorOjos = new Color(1f, 0.3f, 0.08f);
        [Tooltip("Material de los ojos encendidos en la fase 2 (URP Unlit HDR); lo pone el constructor de niveles.")]
        public Material materialOjos;
        [Tooltip("Brillo delante de cada ojo (los del modelo son pequeños y hundidos); lo pone el constructor de niveles.")]
        public ParticleSystem[] brillosOjos = new ParticleSystem[0];
        public float brilloOjosCalma = 0.14f;
        public float brilloOjosOscuridad = 0.32f;

        [Header("Fase 3: enjambres")]
        [Tooltip("Prefab del murciélago (CMZ_Murcielago.fbx con MurcielagoCamazotz); lo pone el constructor de niveles.")]
        public GameObject prefabMurcielago;
        [Tooltip("Grietas de las paredes de la caverna por las que salen (su eje Z apunta hacia la arena).")]
        public Transform[] grietas = new Transform[0];
        public int murcielagosPorGrieta = 3;
        [Tooltip("Solo salen por grietas a esta distancia del robot o más: le da tiempo a verlos.")]
        public float distanciaMinima = 9f;
        public int maximoMurcielagos = 7;
        public Color brilloGrieta = new Color(1f, 0.3f, 0.08f);

        /// <summary>Dónde empezó la última picada y cuántas lleva (para los tests y el panel de revisión).</summary>
        public Vector3 InicioUltimaPicada { get; private set; }
        public int PicadasHechas { get; private set; }

        protected override string Prefijo => "CMZ_";
        protected override bool Vuela => true;

        Renderer[] cuerpo;
        Material[][] originales, translucidos;
        float alfa = 1f;
        Renderer[] brillos;             // el brillo de cada grieta y su material apagado
        Material[] brillosApagados;
        Renderer ojos;                  // la malla CMZ_Ojos del modelo: va pegada a la cabeza en todas las animaciones
        Material[] ojosOriginales;
        bool oscuro, chillando;
        float ritmoAlas = 1f;           // < 1 al planear: bate las alas más despacio
        float anguloRodeo;
        float reveladoHasta;
        float luzOriginal;
        Color ambienteOriginal;

        protected override void Awake()
        {
            base.Awake();
            cuerpo = System.Array.FindAll(GetComponentsInChildren<Renderer>(), r => !(r is ParticleSystemRenderer));
            ojos = System.Array.Find(cuerpo, r => r.name.Contains("Ojos"));
            if (ojos != null)
            {
                ojosOriginales = ojos.sharedMaterials;
                cuerpo = System.Array.FindAll(cuerpo, r => r != ojos);   // los ojos no se funden: brillan
            }
            brillos = System.Array.ConvertAll(grietas, g => g == null ? null : g.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.Contains("Brillo")));
            brillosApagados = System.Array.ConvertAll(brillos, b => b != null ? b.sharedMaterial : null);
            if (luzArena == null) luzArena = FindFirstObjectByType<Light>();
            if (luzArena != null) luzOriginal = luzArena.intensity;
            ambienteOriginal = RenderSettings.ambientLight;
        }

        protected override void Update()
        {
            base.Update();
            if (animator != null) animator.speed *= ritmoAlas;
            if (!oscuro) return;
            float objetivo = chillando || Time.time < reveladoHasta ? 1f : alfaOculto;
            alfa = Mathf.MoveTowards(alfa, objetivo, Time.deltaTime / Mathf.Max(0.01f, fundido));
            Opacidad(alfa);
        }

        // Fase 2: los ojos del modelo pasan a un material Unlit con color HDR (el bloom de la noche los hace brillar).
        void OjosEncendidos(bool si)
        {
            foreach (var b in brillosOjos)                     // en la oscuridad, dos puntos rojos grandes
            {
                if (b == null) continue;
                var main = b.main;
                main.startSize = si ? brilloOjosOscuridad : brilloOjosCalma;
                main.startColor = colorOjos * (si ? 1.8f : 1.4f);
                b.Clear(); b.Emit(1);
            }
            if (ojos == null) return;
            if (!si) { ojos.sharedMaterials = ojosOriginales; return; }
            if (materialOjos == null) { materialOjos = new Material(Shader.Find("Universal Render Pipeline/Unlit")); materialOjos.color = colorOjos * 4f; }
            ojos.sharedMaterials = System.Array.ConvertAll(ojosOriginales, _ => materialOjos);
        }

        public void Reveal(float segundos) => reveladoHasta = Time.time + segundos;

        protected override IEnumerator AlEmpezar()
        {
            Animar("Vuelo_Idle");
            Sonar("camazotz_aleteo");
            yield return Volar(transform.position + Vector3.up * alturaVuelo, 5f);
        }

        protected override IEnumerator Turno(int fase)
        {
            if (fase == 3) yield return Enjambre();

            yield return Picada();
            yield return Planear(fase == 1 ? 1.6f : 1.1f);
            yield return Chillido();
            yield return Planear(1.2f);
            if (fase >= 2) yield return Picada();
        }

        // ---------------- Vuelo ----------------

        /// <summary>Recorre la curva `punto(t)` (t de 0 a 1, `largo` metros) a `velocidad`, orientado hacia donde va y
        /// sin bajar del suelo. Con `golpea`, se para al tocar al robot, lo golpea y avisa con true.</summary>
        IEnumerator Recorrer(System.Func<float, Vector3> punto, float largo, float velocidad, bool golpea = false, System.Action<bool> alTerminar = null)
        {
            bool toco = false;
            for (float t = 0f; t < 1f;)
            {
                float dt = LocalTime.Delta(transform.position);
                t = Mathf.Min(1f, t + velocidad * dt / Mathf.Max(0.1f, largo));
                Vector3 antes = transform.position, p = DentroDeArena(punto(t), 1f);
                if (golpea && TocaAlJugador(p)) { toco = true; EmpujarAlTocar(); break; }
                float y = SueloEn(p, 1f);
                if (!float.IsNaN(y) && p.y < y) p.y = y;
                transform.position = p;
                Orientar(p - antes, dt);
                yield return null;
            }
            alTerminar?.Invoke(toco);
        }

        /// <summary>Vuela hasta `destino` en un arco suave (sube un poco a mitad de camino).</summary>
        IEnumerator Volar(Vector3 destino, float velocidad)
        {
            Vector3 a = transform.position, b = DentroDeArena(destino), c = (a + b) / 2f + Vector3.up * Mathf.Min(1.5f, Vector3.Distance(a, b) * 0.15f);
            yield return Recorrer(t => Bezier(a, c, b, t), LargoBezier(a, c, b), velocidad);
        }

        /// <summary>Planea `segundos` en círculo alrededor del robot, a su distancia de picada, subiendo y bajando.</summary>
        IEnumerator Planear(float segundos)
        {
            float sentido = Random.value < 0.5f ? -1f : 1f, alto = Random.Range(alturaMinima + 0.5f, alturaMaxima - 0.5f);
            // planea con las alas abiertas y es el cuerpo entero el que se ladea hacia dentro de la curva (Orientar): los
            // clips de giro quebraban las alas hacia un lado con el cuerpo recto. Sin Planeo, el aleteo normal más lento.
            if (TieneEstado("Planeo")) Animar("Planeo", 0.4f);
            else { ritmoAlas = 0.55f; Animar("Vuelo_Idle"); }
            Vector3 d = transform.position - PosJugador; d.y = 0f;
            anguloRodeo = Mathf.Atan2(d.z, d.x);
            for (float t = 0f; t < segundos;)
            {
                float dt = LocalTime.Delta(transform.position);
                t += dt;
                anguloRodeo += sentido * velocidadVuelo / distanciaPicada * 0.6f * dt;
                Vector3 meta = DentroDeArena(PosJugador + new Vector3(Mathf.Cos(anguloRodeo), 0f, Mathf.Sin(anguloRodeo)) * distanciaPicada);
                meta.y = suelo + alto + Mathf.Sin(t * 1.7f) * 0.6f;
                Vector3 antes = transform.position;
                transform.position = Vector3.MoveTowards(antes, meta, velocidadVuelo * dt);
                Orientar(transform.position - antes, dt);
                yield return null;
            }
            ritmoAlas = 1f;
        }

        bool TieneEstado(string estado) =>
            animator != null && animator.runtimeAnimatorController != null && animator.HasState(0, Animator.StringToHash(Prefijo + estado));

        /// <summary>Se sostiene en el aire `segundos` sin quedarse clavado: sube y baja un poco con cada aletazo.</summary>
        IEnumerator Flotar(float segundos)
        {
            Vector3 centro = transform.position;
            for (float t = 0f; t < segundos;)
            {
                t += LocalTime.Delta(transform.position);
                Vector3 p = centro + Vector3.up * (Mathf.Sin(t * 5f) * 0.18f * Escala);
                float y = SueloEn(p, 1f);
                if (!float.IsNaN(y) && p.y < y) p.y = y;
                transform.position = p;
                yield return null;
            }
        }

        // Mira hacia donde vuela, cabecea al bajar (hasta 50°) y se inclina en las curvas (alabeo).
        // El rumbo sale de la velocidad suavizada, no del paso de un solo fotograma: al alcanzar su punto de rodeo o pegado a
        // una pared el paso es diminuto y su dirección salta de un fotograma a otro, y el giro y el alabeo vibraban. Por
        // debajo de `velocidadRumbo` m/s en planta mantiene el rumbo que llevaba.
        Vector3 ultimaDireccion, velocidadSuave;
        float giroSuave;
        const float velocidadRumbo = 0.8f;
        void Orientar(Vector3 movimiento, float dt)
        {
            if (dt <= 0f) return;
            velocidadSuave = Vector3.Lerp(velocidadSuave, movimiento / dt, 1f - Mathf.Exp(-8f * dt));
            Vector3 plano = new Vector3(velocidadSuave.x, 0f, velocidadSuave.z);
            float rapidez = plano.magnitude;
            if (rapidez < velocidadRumbo)
            {
                plano = transform.forward; plano.y = 0f;
                if (plano.sqrMagnitude < 1e-6f) return;
            }
            float cabeceo = Mathf.Clamp(-Mathf.Atan2(velocidadSuave.y, Mathf.Max(rapidez, velocidadRumbo)) * Mathf.Rad2Deg, -25f, 50f);
            float giro = ultimaDireccion == Vector3.zero ? 0f : Vector3.SignedAngle(ultimaDireccion, plano, Vector3.up) / dt;
            ultimaDireccion = plano;
            giroSuave = Mathf.Lerp(giroSuave, giro, 1f - Mathf.Exp(-4f * dt));
            var objetivo = Quaternion.LookRotation(plano) * Quaternion.Euler(cabeceo, 0f, Mathf.Clamp(-giroSuave * 0.7f, -30f, 30f));   // al rodear al robot se ladea unos 18°
            transform.rotation = Quaternion.Slerp(transform.rotation, objetivo, 6f * dt);
        }

        void Enderezar()
        {
            Vector3 f = transform.forward; f.y = 0f;
            if (f.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(f);
            ultimaDireccion = Vector3.zero;
            velocidadSuave = Vector3.zero;
            giroSuave = 0f;
        }

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t) => (1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c;
        static float LargoBezier(Vector3 a, Vector3 b, Vector3 c)
        {
            float l = 0f; Vector3 p = a;
            for (int i = 1; i <= 8; i++) { Vector3 q = Bezier(a, b, c, i / 8f); l += Vector3.Distance(p, q); p = q; }
            return l;
        }

        // ---------------- Picada ----------------

        IEnumerator Picada()
        {
            // 1. se coloca a un lado del robot elegido al azar (delante, detrás o a los costados) y a una altura distinta
            Animar("Vuelo_Idle");
            Vector3 inicio = Vector3.zero;
            for (int i = 0; i < 8; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                inicio = DentroDeArena(PosJugador + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(distanciaPicada - 1.5f, distanciaPicada + 1.5f));
                Vector3 d = inicio - PosJugador; d.y = 0f;
                if (d.magnitude >= Alcance(4.5f)) break;   // pegado a una pared el lado elegido puede quedar demasiado cerca: otro
            }
            inicio.y = suelo + Random.Range(alturaMinima, alturaMaxima);
            yield return Volar(inicio, velocidadVuelo * 1.3f);
            InicioUltimaPicada = transform.position;
            PicadasHechas++;

            // 2. anuncio: se gira hacia el robot y se pliega
            Enderezar();
            MirarJugador();
            Animar("Picada");
            if (jugador != null) OndaEmpuje.Marca(jugador, transform, anuncioPicada / Mathf.Max(0.01f, LocalTime.Scale(transform.position)), colorMarca, materialOnda);
            yield return Flotar(anuncioPicada);

            // 3. baja en curva: en diagonal, rasante por donde está el robot y sigue hasta el suelo un poco más allá
            Vector3 p0 = transform.position, objetivo = PosJugador;
            objetivo.y = Mathf.Max(suelo + 0.3f, objetivo.y - 0.3f);
            Vector3 dir = objetivo - p0; dir.y = 0f;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;
            Vector3 p1 = objetivo - dir * 1.5f; p1.y = objetivo.y + 0.3f;
            Vector3 p2 = DentroDeArena(objetivo + dir * Alcance(3f), 1f); p2.y = suelo;
            bool acerto = false;
            Sonar("camazotz_picada");
            yield return Recorrer(t => Bezier(p0, p1, p2, t), LargoBezier(p0, p1, p2), velocidadPicada, true, t => acerto = t);

            if (acerto)
            {
                // 4a. le dio: remonta en curva hacia delante, planeando con el impulso
                Animar(TieneEstado("Planeo") ? "Planeo" : "Vuelo_Idle", 0.3f);
                Sonar("camazotz_aleteo", 0.8f);
                // sube enseguida (r1 ya a la altura final): pasa por encima del robot, no a través de él
                Vector3 r0 = transform.position, r1 = r0 + dir * 3f * Escala, r2 = DentroDeArena(r0 + dir * 5f * Escala, 1f);
                r2.y = r1.y = suelo + Random.Range(alturaMinima, alturaMaxima);
                yield return Recorrer(t => Bezier(r0, r1, r2, t), LargoBezier(r0, r1, r2), velocidadVuelo * 1.4f);
            }
            else
            {
                // 4b. falló: se estrella contra el suelo y queda aturdido (ventana de castigo), luego vuelve a despegar
                Enderezar();
                Sonar("camazotz_dolor");                            // se estrella contra el suelo: grito de dolor
                yield return VentanaDeCastigo(aturdidoTrasFallo, "Aturdido");
                Animar("Vuelo_Idle");
                yield return Volar(transform.position + Vector3.up * Random.Range(alturaMinima, alturaMaxima), velocidadVuelo);
            }
        }

        IEnumerator Chillido()
        {
            MirarJugador();
            Animar("Chillido");
            chillando = true;
            Sonar("camazotz_chillido");
            float alcance = Alcance(10f);
            AvisoEmpuje(transform.position, alcance, 0.5f);
            yield return Flotar(0.5f);
            Empujar(transform.position, alcance, 14f);
            yield return Flotar(0.9f);
            chillando = false;
        }

        // Chilla y las grietas elegidas se encienden (aviso) antes de que salgan los murciélagos.
        IEnumerator Enjambre()
        {
            if (prefabMurcielago == null || grietas == null || grietas.Length == 0)
            {
                for (int i = 0; i < 4; i++) Invocar(transform.position + Random.insideUnitSphere * 2f * Escala, new Color(0.15f, 0.1f, 0.15f), 4f);
                yield break;
            }
            var lejos = grietas.Where(g => g != null && Vector3.Distance(g.position, PosJugador) >= distanciaMinima).ToList();
            if (lejos.Count == 0) lejos = grietas.Where(g => g != null).OrderByDescending(g => Vector3.Distance(g.position, PosJugador)).Take(1).ToList();
            var elegidas = lejos.OrderBy(_ => Random.value).Take(2).ToArray();
            MirarJugador();
            Animar("Chillido");
            chillando = true;
            Sonar("camazotz_chillido");
            Sonar("camazotz_enjambre", 0.9f, 0.6f);
            foreach (var g in elegidas) StartCoroutine(SalirDeGrieta(System.Array.IndexOf(grietas, g)));
            yield return Flotar(1f);
            chillando = false;
        }

        IEnumerator SalirDeGrieta(int i)
        {
            Transform grieta = grietas[i];
            var brillo = brillos[i];
            if (brillo != null) brillo.material.color = brilloGrieta * 3f;
            yield return Esperar(0.6f);
            for (int k = 0; k < murcielagosPorGrieta && MurcielagoCamazotz.Vivos.Count < maximoMurcielagos; k++)
            {
                var m = Instantiate(prefabMurcielago).GetComponent<MurcielagoCamazotz>();
                m.Salir(grieta.position, grieta.forward, 1.2f + k * 0.3f);
                Sonar("camazotz_murcielago", 0.5f);   // se lanzan escalonados, no todos a la vez
                yield return Esperar(0.15f);
            }
            yield return Esperar(0.4f);
            if (brillo != null) brillo.sharedMaterial = brillosApagados[i];
        }

        void QuitarMurcielagos()
        {
            foreach (var m in MurcielagoCamazotz.Vivos.ToArray()) if (m != null) Destroy(m.gameObject);
            for (int i = 0; i < brillos.Length; i++) if (brillos[i] != null) brillos[i].sharedMaterial = brillosApagados[i];
        }

        protected override void AlCambiarFase(int fase)
        {
            if (fase != 2) return;
            oscuro = true;
            Translucido(true);
            OjosEncendidos(true);
            var ambiente = FindFirstObjectByType<AmbienteArena>();
            if (ambiente != null) { ambiente.oscuridad = 0.85f; return; }   // la noche de la arena apaga la caverna
            if (luzArena != null) luzArena.intensity = luzOriginal * 0.12f;
            RenderSettings.ambientLight = ambienteOriginal * 0.15f;
        }

        // Fase 2: los materiales pasan a una copia transparente (URP Lit) para fundirse; al salir se devuelven los originales.
        void Translucido(bool si)
        {
            if (originales == null)
            {
                originales = new Material[cuerpo.Length][];
                translucidos = new Material[cuerpo.Length][];
                for (int i = 0; i < cuerpo.Length; i++)
                {
                    if (cuerpo[i] == null) continue;
                    originales[i] = cuerpo[i].sharedMaterials;
                    translucidos[i] = System.Array.ConvertAll(originales[i], m => m == null ? null : ATransparente(new Material(m)));
                }
            }
            for (int i = 0; i < cuerpo.Length; i++)
                if (cuerpo[i] != null && originales[i] != null) cuerpo[i].sharedMaterials = si ? translucidos[i] : originales[i];
            alfa = 1f;
        }

        static Material ATransparente(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return m;
        }

        void Opacidad(float a)
        {
            if (translucidos == null) return;
            foreach (var mats in translucidos)
                if (mats != null)
                    foreach (var m in mats)
                        if (m != null && m.HasProperty("_BaseColor")) { var col = m.GetColor("_BaseColor"); col.a = a; m.SetColor("_BaseColor", col); }
        }

        void Restaurar()
        {
            ritmoAlas = 1f;
            ultimaDireccion = Vector3.zero;
            oscuro = false;
            if (originales != null) Translucido(false);
            OjosEncendidos(false);
            var ambiente = FindFirstObjectByType<AmbienteArena>();
            if (ambiente != null) { ambiente.oscuridad = 0f; return; }
            if (luzArena != null) luzArena.intensity = luzOriginal;
            RenderSettings.ambientLight = ambienteOriginal;
        }

        protected override void AlReiniciar() { Restaurar(); QuitarMurcielagos(); }
        protected override void AlMorir() { Restaurar(); QuitarMurcielagos(); StartCoroutine(CaerAlSuelo()); }

        /// <summary>Al morir en el aire cae a plomo (acelerando) hasta el suelo, enderezado; CMZ_Muerte se tumba en él.</summary>
        IEnumerator CaerAlSuelo()
        {
            Enderezar();
            ritmoAlas = 1f;
            float v = 0f;
            while (true)
            {
                float dt = Time.deltaTime;
                float y = SueloEn(transform.position, 1f);
                if (float.IsNaN(y)) y = suelo;
                v += 18f * dt;
                var p = transform.position;
                p.y = Mathf.Max(y, p.y - v * dt);
                transform.position = p;
                if (p.y <= y + 0.001f) break;
                yield return null;
            }
            if (v > 4f) Sonar("supay_roca", 0.6f);                 // golpe sordo contra el suelo
        }
    }
}
