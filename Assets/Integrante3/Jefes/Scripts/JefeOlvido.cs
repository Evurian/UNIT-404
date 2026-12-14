using System;
using System.Collections;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// El Olvido (jefe final, GDD §8.8), sobre el Libro gigante del Archivo.
    /// Fase 1: toma la forma de Tiamat, Apofis y Cronos y repite su ataque más conocido.
    /// Fase 2: Chiyou, Camazotz, Tezcatlipoca y Supay, cada vez más rápido.
    /// Fase 3: forma real (páginas arrancadas y núcleo de luz) quieta en el centro del Libro: si la fase 2 lo dejó en otro
    /// sitio se derrite, se hunde en las páginas y vuelve a surgir allí. Borra poco a poco la interfaz (OnBorrarInterfaz).
    /// Ventana de castigo: en cada cambio de forma la tinta se abre 2 s y deja ver el núcleo.
    /// Cada forma es el modelo de ese guardián cubierto de tinta (Tiamat, Apofis, Cronos y Chiyou son los del Integrante 2,
    /// con sus propios clips: Chorro, Veneno, Coz, Tajo...); si a una forma le falta el modelo, ataca la masa de tinta.
    /// </summary>
    public class JefeOlvido : JefeBase
    {
        [Serializable]
        public class Forma
        {
            public string guardian;
            [Tooltip("Modelo del guardián (opcional). Si falta, ataca la masa de tinta.")]
            public GameObject modelo;
            [Tooltip("Prefijo de sus clips: CMZ_, TZC_, SPY_ ... (vacío en los del Integrante 2: Idle, Chorro, Coz...)")]
            public string prefijo;
            [HideInInspector] public Animator animador;
        }

        [Header("El Olvido")]
        public GameObject masa;
        public Animator animadorMasa;
        public GameObject formaReal;
        public Animator animadorForma;
        public Forma[] formas =
        {
            new Forma { guardian = "Tiamat" }, new Forma { guardian = "Apofis" }, new Forma { guardian = "Cronos" },
            new Forma { guardian = "Chiyou" }, new Forma { guardian = "Camazotz" }, new Forma { guardian = "Tezcatlipoca" }, new Forma { guardian = "Supay" },
        };
        public float ventanaNucleo = 2f;
        [Tooltip("Alto de la forma real (fase 3) a escala 1 (se multiplica por la escala del jefe). El collider crece con ella.")]
        public float altoFormaReal = 6.5f;
        public float velocidadFase2 = 1.5f;
        [Tooltip("Tamaño de sus ataques de tinta (proyectiles, géiseres, rocas y sus zonas) respecto al original.")]
        public float tamanoAtaques = 1.35f;
        [Header("Fase 3: tormenta de rayos")]
        [Tooltip("Rayos por tanda: el primero cae donde está el robot, los demás a su alrededor.")]
        public int rayosPorTanda = 3;
        public int tandasRayos = 2;
        [Tooltip("Segundos de aviso (anillo en el suelo) antes de que caiga cada rayo: tiempo para apartarse.")]
        public float avisoRayo = 1.3f;
        public float radioRayo = 1.8f;
        /// <summary>Rayos que lleva lanzados (para los tests y el panel de revisión).</summary>
        public int RayosLanzados { get; private set; }
        [Tooltip("Cuánto de la interfaz borra cada pulso de la forma real (0..1): 0,2 = cinco pulsos, dos piezas por pulso.")]
        public float pasoBorrado = 0.2f;
        /// <summary>Velocidad del rayo de humo de su forma de Tezcatlipoca (el de Tezcatlipoca va a 11).</summary>
        public const float VelocidadRayoTezcatlipoca = 12f;
        [Tooltip("Zona del Libro gigante: El Olvido pelea sobre él y no se baja (sus ataques sí llegan a toda la arena).")]
        public Bounds zonaLibro;

        /// <summary>0 = interfaz intacta, 1 = borrada del todo (fase 3). Lo escuchan el HUD (Integrante 4) y el jugador (Integrante 1).</summary>
        public static event Action<float> OnBorrarInterfaz;

        static readonly Color Tinta = new Color(0.05f, 0.04f, 0.08f);
        // Color de cada guardián en sus ataques de tinta (brillo, gotas y manchas).
        static readonly Color ColorTiamat = new Color(0.15f, 0.5f, 0.95f), ColorApofis = new Color(0.35f, 0.85f, 0.15f),
            ColorTezcatlipoca = new Color(0.6f, 0.25f, 0.95f), ColorSupay = new Color(1f, 0.38f, 0.06f), ColorPagina = new Color(1f, 0.85f, 0.6f),
            ColorCronos = new Color(0.95f, 0.78f, 0.35f), ColorNucleo = new Color(0.55f, 0.2f, 0.95f),
            ColorRayo = new Color(0.75f, 0.45f, 1f);
        TintaAtaques efectos;
        CapsuleCollider cuerpo;
        float altoBase, radioBase;

        string prefijo = "OLV_Masa_";
        int indice;
        float borrado;
        bool hundido;
        Vector3 baseFormaReal;
        GameObject actual;
        PresenciaFormaReal presencia;
        CameraFollow camara;
        float escalaCamara = -1f;

        protected override string Prefijo => prefijo;

        protected override void Awake()
        {
            base.Awake();
            efectos = GetComponent<TintaAtaques>();
            cuerpo = GetComponent<CapsuleCollider>();
            if (cuerpo != null) { altoBase = cuerpo.height; radioBase = cuerpo.radius; }
            foreach (var f in formas)
                if (f.modelo != null) { f.animador = f.modelo.GetComponentInChildren<Animator>(); f.modelo.SetActive(false); }
            if (formaReal != null)
            {
                baseFormaReal = formaReal.transform.localPosition;
                formaReal.SetActive(false);                           // antes de añadir la presencia: su Awake espera a que salga
                presencia = formaReal.GetComponent<PresenciaFormaReal>();
                if (presencia == null) presencia = formaReal.AddComponent<PresenciaFormaReal>();
                presencia.alto = altoFormaReal * Escala;               // la presencia mide en metros del mundo
                presencia.radioOrbita *= Escala;
                presencia.colorNucleo = Color.Lerp(ColorNucleo, Color.white, 0.25f);
                if (efectos != null) presencia.materialPagina = efectos.materialPagina;
            }
            Mostrar(masa, animadorMasa, "OLV_Masa_");
        }

        protected override Vector3 DentroDeArena(Vector3 p, float margen = 2f)
        {
            p = base.DentroDeArena(p, margen);
            if (zonaLibro.size.x <= 0f) return p;
            p.x = Mathf.Clamp(p.x, zonaLibro.min.x, zonaLibro.max.x);
            p.z = Mathf.Clamp(p.z, zonaLibro.min.z, zonaLibro.max.z);
            return p;
        }

        protected override IEnumerator Turno(int fase)
        {
            if (fase == 3) { yield return TurnoFormaReal(); yield break; }

            int desde = fase == 1 ? 0 : 3, cuantas = fase == 1 ? 3 : 4;
            var f = formas[desde + indice % cuantas];
            indice++;
            float rapidez = fase == 2 ? velocidadFase2 : 1f;

            hundido = false;
            yield return CambiarA(f);
            yield return AtaqueDe(f.guardian, rapidez);
            yield return Esperar(0.8f / rapidez);
            yield return AbrirNucleo();                               // la tinta se abre: ventana de castigo
        }

        // ---------------- Cambios de forma ----------------

        IEnumerator CambiarA(Forma f)
        {
            if (f.modelo == null) { Mostrar(masa, animadorMasa, "OLV_Masa_"); Animar("Surgir"); yield return Esperar(0.6f); yield break; }
            yield return Derretir(actual);
            Mostrar(f.modelo, f.animador, f.prefijo);
            var tinta = f.modelo.GetComponent<TintaOlvido>();
            if (tinta != null) tinta.Formar(0.6f);
            Sonar("olvido_tinta_ola", 0.6f);                     // la tinta toma la forma del guardián
            Animar("Reposo"); Animar("Idle");                      // los estados que el controlador no tiene se ignoran
            yield return Esperar(0.6f);
        }

        IEnumerator AbrirNucleo()
        {
            if (actual != masa) { yield return Derretir(actual); Mostrar(masa, animadorMasa, "OLV_Masa_"); }
            Animar("Abrir");
            Sonar("olvido_latido");
            yield return VentanaDeCastigo(ventanaNucleo);
            Animar("Hundirse");
            yield return Esperar(0.5f);
            hundido = true;                                          // bajo las páginas hasta su próxima forma
        }

        IEnumerator Derretir(GameObject modelo)
        {
            if (modelo == null || modelo == masa) yield break;
            var tinta = modelo.GetComponent<TintaOlvido>();
            if (tinta != null) { Sonar("olvido_borrado", 0.5f); tinta.Derretir(0.6f); yield return Esperar(0.6f); }
        }

        void Mostrar(GameObject modelo, Animator anim, string pref)
        {
            if (masa != null) masa.SetActive(modelo == masa);
            foreach (var f in formas) if (f.modelo != null) f.modelo.SetActive(f.modelo == modelo);
            if (formaReal != null) formaReal.SetActive(modelo == formaReal);
            actual = modelo;
            animator = anim;
            prefijo = pref;
            if (cuerpo != null && altoBase > 0f)                     // la forma real es más grande: su collider también
            {
                float k = modelo != null && modelo == formaReal ? altoFormaReal / altoBase : 1f;
                cuerpo.height = altoBase * k; cuerpo.radius = radioBase * Mathf.Sqrt(k); cuerpo.center = Vector3.up * cuerpo.height / 2f;
            }
        }

        // ---------------- Ataque característico de cada guardián, hecho de tinta ----------------

        IEnumerator AtaqueDe(string guardian, float r)
        {
            MirarJugador();
            Sonar("olvido_grito", 0.8f);
            Vector3 boca = transform.position + Vector3.up * 1.8f * Escala;
            switch (guardian)
            {
                case "Tiamat":         // chorros de agua en línea
                    Animar("Ataque"); Animar("Chorro");
                    yield return Esperar(0.5f / r);
                    Sonar("olvido_geiser", 0.7f);
                    for (int i = 0; i < 4; i++) { Vestir(Proyectil(boca, (PosJugador + Vector3.up * 0.5f - boca).normalized * 13f * r, 0.5f * tamanoAtaques, Tinta), TintaAtaques.Tipo.Chorro, ColorTiamat); yield return Esperar(0.25f / r); }
                    break;
                case "Apofis":         // veneno en arco
                    Animar("Ataque"); Animar("Veneno");
                    Sonar("supay_amaru");                                   // siseo de serpiente
                    yield return Esperar(0.5f / r);
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 obj = PosJugador + new Vector3(UnityEngine.Random.Range(-2f, 2f), 0f, UnityEngine.Random.Range(-2f, 2f));
                        Vestir(Proyectil(boca, (obj - boca) / 1.1f - 0.5f * Physics.gravity * 1.1f, 0.6f * tamanoAtaques, ColorApofis, true), TintaAtaques.Tipo.Veneno, ColorApofis);
                        yield return Esperar(0.3f / r);
                    }
                    break;
                case "Cronos":         // coz de arena hecha tinta: se encabrita y al caer suelta una ola por el suelo que hay que saltar
                    Animar("Ataque"); Animar("Coz");
                    yield return Esperar(0.8f / r);
                    Vector3 hacia = PosJugador - transform.position; hacia.y = 0f;
                    if (hacia.sqrMagnitude < 0.01f) hacia = transform.forward;
                    Vector3 salida = transform.position + hacia.normalized * 1.5f * Escala;
                    salida.y = SueloBajo(salida);
                    Sonar("olvido_tinta_ola");
                    if (efectos != null)
                        efectos.Ola(salida, hacia, Mathf.Min(arenaMedioZ * 2f, 14f), Mathf.Clamp(hacia.magnitude + 8f, 12f, 30f), 10f * r, ColorCronos);
                    else
                        Peligro(new Vector3(PosJugador.x, SueloBajo(PosJugador) + 0.6f, 0f), new Vector3(3f, 1.2f, arenaMedioZ * 2f), 0.1f, 0.4f, ColorCronos);
                    yield return Esperar(1.5f / r);
                    break;
                case "Chiyou":         // tajo, hachazo y embestida: salta del Libro hacia el robot (como la picada de Camazotz) y vuelve
                    string[] golpes = { "Tajo", "Hachazo", "Embestida" };
                    for (int i = 0; i < 3; i++)
                    {
                        MirarJugador(); Animar("Ataque"); Animar(golpes[i]);
                        yield return Esperar(0.35f / r);
                        Vector3 robot = PosJugador; robot.y = transform.position.y;
                        Vector3 golpe = EnLaArena(Vector3.MoveTowards(transform.position, robot, 7f));   // la arena entera, no solo el Libro
                        golpe.y = SueloBajo(golpe);
                        Sonar("tezca_garras");
                        yield return CargaAerea(golpe, 11f * r);
                    }
                    yield return Esperar(0.3f / r);
                    yield return VolverAlLibro(10f * r);
                    break;
                case "Camazotz":       // picada y chillido: la picada sale del Libro y llega al robot esté donde esté
                    Animar("Picada");
                    yield return CargaAerea(transform.position + Vector3.up * 3f * Escala, 8f * r);
                    yield return Esperar(0.4f / r);
                    Sonar("camazotz_picada");
                    Vector3 picada = EnLaArena(PosJugador);
                    picada.y = SueloBajo(picada);
                    yield return CargaAerea(picada, 15f * r);
                    Animar("Chillido");
                    Sonar("camazotz_chillido");
                    AvisoEmpuje(transform.position, Alcance(9f), 0.35f / r);
                    yield return Esperar(0.35f / r);
                    Empujar(transform.position, Alcance(9f), 12f);
                    yield return Esperar(0.6f / r);
                    yield return VolverAlLibro(10f * r);
                    break;
                case "Tezcatlipoca":   // rayos de humo: a 12 m/s (Tezcatlipoca va a 11), sin acelerar en la fase 2 y finos (no crecen)
                    for (int i = 0; i < 3; i++)
                    {
                        MirarJugador(); Animar("RayoHumo");
                        yield return Esperar(0.5f / r);
                        Sonar("tezca_rayo_humo");
                        Vestir(Proyectil(boca, (PosJugador + Vector3.up * 0.5f - boca).normalized * VelocidadRayoTezcatlipoca, 0.4f, ColorTezcatlipoca), TintaAtaques.Tipo.Humo, ColorTezcatlipoca);
                        yield return Esperar(0.35f / r);
                    }
                    break;
                default:               // Supay: bolas de fuego y lluvia de rocas
                    Animar("Llamarada");
                    yield return Esperar(0.5f / r);
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 p = i % 2 == 0 ? PosJugador : PuntoAlAzarEnArena();
                        p.y = SueloBajo(p);
                        Peligro(p + Vector3.up * 0.05f, new Vector3(2.5f, 0.1f, 2.5f) * tamanoAtaques, 0.9f / r, 0.5f, new Color(1f, 0.35f, 0.05f));
                        Vestir(Proyectil(p + Vector3.up * 12f, Vector3.down * 13f, 0.9f * tamanoAtaques, ColorSupay), TintaAtaques.Tipo.Roca, ColorSupay);
                        Sonar("supay_roca", 0.8f, 12f / 13f);
                        yield return Esperar(0.35f / r);
                    }
                    break;
            }
            if (actual == null || actual == masa) Animar("Reposo");   // la vuelta al suelo la hace JefeBase
        }

        // ---------------- Fase 3: la forma real ----------------

        IEnumerator TurnoFormaReal()
        {
            Vector3 centro = posicionInicial - transform.position; centro.y = 0f;
            if (actual != formaReal || centro.magnitude > 0.5f) yield return VolverAlCentro();
            MirarJugador();
            Animar("Golpe");                                         // golpea el Libro y la tinta brota bajo el robot
            Sonar("olvido_grito");
            Vector3 bajo = PosJugador; bajo.y = SueloBajo(bajo);
            Sonar("olvido_geiser");
            if (efectos != null) efectos.Geiser(bajo, 1.3f * tamanoAtaques, 0.9f, 0.5f, ColorNucleo);
            else Peligro(bajo + Vector3.up, new Vector3(2.6f, 2f, 2.6f) * tamanoAtaques, 0.9f, 0.5f, new Color(0.25f, 0.1f, 0.45f));
            yield return Esperar(1.4f);

            Animar("Lanzar_Paginas");
            yield return Esperar(0.6f);
            Sonar("olvido_paginas");
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f;
                Vector3 desde = transform.position + new Vector3(Mathf.Cos(a) * 2.2f, altoFormaReal * 0.55f, Mathf.Sin(a) * 2.2f) * Escala;   // del pecho
                Vestir(Proyectil(desde, (PosJugador + Vector3.up - desde).normalized * 9f + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 3f, 0.45f * tamanoAtaques, new Color(0.88f, 0.82f, 0.68f)),
                       TintaAtaques.Tipo.Pagina, ColorPagina);
            }
            yield return Esperar(1.2f);

            yield return Marea();

            yield return Tormenta();

            Animar("Pulso");
            Sonar("olvido_rugido", 0.9f);
            float pulso = Alcance(8f);
            AvisoEmpuje(transform.position, pulso, 0.8f);
            yield return Esperar(0.8f);
            Sonar("olvido_latido");
            Sonar("olvido_borrado", 1f, 0.15f);                         // la interfaz se borra
            borrado = Mathf.Min(1f, borrado + pasoBorrado);   // BorradoInterfaz quita las piezas de una en una
            OnBorrarInterfaz?.Invoke(borrado);
            if (presencia != null) presencia.Pulso();
            Empujar(transform.position, pulso, 10f);
            if (presencia != null) presencia.Expuesto(true);
            yield return VentanaDeCastigo(ventanaNucleo);          // el núcleo queda al descubierto tras el pulso
            if (presencia != null) presencia.Expuesto(false);
        }

        // Tormenta de rayos (como la lluvia de rocas de Supay): alza los brazos y en cada tanda caen rayos donde está el robot
        // y a su alrededor. Cada uno se anuncia con un anillo en el suelo `avisoRayo` segundos: hay tiempo de apartarse.
        IEnumerator Tormenta()
        {
            MirarJugador();
            Animar("Lanzar_Paginas");
            Sonar("olvido_grito");                                   // alza los brazos y llama a la tormenta
            yield return Esperar(0.5f);
            for (int tanda = 0; tanda < tandasRayos; tanda++)
            {
                Vector3 robot = PosJugador;
                for (int i = 0; i < rayosPorTanda; i++)
                {
                    Vector3 p = robot;
                    if (i > 0)
                    {
                        Vector2 o = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(3f, 5.5f);
                        p = EnLaArena(robot + new Vector3(o.x, 0f, o.y));
                    }
                    p.y = robot.y + 6f;
                    p.y = SueloBajo(p);
                    float radioR = radioRayo * tamanoAtaques;
                    RayosLanzados++;
                    Sonar("olvido_rayo", i == 0 ? 1f : 0.6f, avisoRayo);   // suena cuando cae, tras el aviso
                    if (efectos != null) efectos.RayoDelCielo(p, radioR, avisoRayo, ColorRayo, materialOnda);
                    else Peligro(p + Vector3.up * 1.5f, new Vector3(radioR * 2f, 3f, radioR * 2f), avisoRayo, 0.25f, ColorRayo);
                    yield return Esperar(0.25f);
                }
                yield return Esperar(avisoRayo + 0.3f);
            }
        }

        /// <summary>Ancho de la marea de tinta: toda la arena de lado a lado.</summary>
        public float AnchoMarea => arenaMedioZ * 2f;

        // Marea de tinta: golpea el Libro y dos olas que cubren la arena de lado a lado salen hacia el robot, una tras otra;
        // no hay hueco para rodearlas: hay que saltarlas o volar por encima.
        IEnumerator Marea()
        {
            MirarJugador();
            Animar("Golpe");
            yield return Esperar(0.5f);
            float lado = PosJugador.x >= transform.position.x ? 1f : -1f;
            float borde = lado > 0f ? arenaFinX : arenaInicioX;
            for (int i = 0; i < 2; i++)
            {
                Vector3 desde = new Vector3(transform.position.x + lado * 2.5f, 0f, 0f);
                desde.y = SueloBajo(desde + Vector3.up * 10f);
                float alcance = Mathf.Abs(borde - desde.x);
                Sonar(i == 0 ? "olvido_marea" : "olvido_tinta_ola");
                if (efectos != null) efectos.Ola(desde, Vector3.right * lado, AnchoMarea, alcance, 7.5f, ColorNucleo);
                else Peligro(desde + Vector3.right * lado * alcance / 2f, new Vector3(alcance, 1f, AnchoMarea), 0.8f, 0.6f, ColorNucleo);
                yield return Esperar(1.3f);
            }
            yield return Esperar(0.6f);
        }

        void AlejarCamara(bool alejar)
        {
            if (camara == null) camara = FindFirstObjectByType<CameraFollow>();
            if (camara == null) return;
            if (alejar && escalaCamara < 0f) { escalaCamara = camara.distanceScale3D; camara.distanceScale3D = Mathf.Min(1f, escalaCamara * 1.25f); }
            else if (!alejar && escalaCamara >= 0f) { camara.distanceScale3D = escalaCamara; escalaCamara = -1f; }
        }

        void Vestir(ProyectilJefe p, TintaAtaques.Tipo tipo, Color color)
        {
            if (efectos != null) efectos.Vestir(p, tipo, color);
        }

        // Límites de la arena entera (no solo del Libro): para los ataques que salen de él.
        Vector3 EnLaArena(Vector3 p) => base.DentroDeArena(p, 1f);

        // Si un ataque lo dejó fuera del Libro, sube, vuela por encima hasta el punto del Libro más cercano y se posa.
        IEnumerator VolverAlLibro(float velocidad)
        {
            if (zonaLibro.size.x <= 0f) yield break;
            Vector3 destino = DentroDeArena(transform.position);
            if (new Vector2(destino.x - transform.position.x, destino.z - transform.position.z).sqrMagnitude < 0.01f) yield break;
            float alto = zonaLibro.max.y + 2.5f;
            Animar("Vuelo_Idle");
            yield return CargaAerea(new Vector3(transform.position.x, alto, transform.position.z), velocidad);
            yield return CargaAerea(new Vector3(destino.x, alto, destino.z), velocidad);
            destino.y = alto;
            destino.y = SueloBajo(destino);                         // la página bajo él, buscada desde arriba
            yield return CargaAerea(destino, velocidad);
        }

        // Suelo bajo un punto (el de la arena o las páginas del Libro): El Olvido está subido al Libro, así que su propia altura
        // no sirve para colocar los peligros junto al robot.
        float SueloBajo(Vector3 p)
        {
            float y = SueloEn(p, 1f);
            return float.IsNaN(y) ? suelo : y;
        }

        // Se hunde en las páginas donde esté (si no lo estaba ya) y surge en el centro del Libro directamente como su forma
        // real: sube desde las páginas mientras la tinta se forma, sin pasar antes por la masa.
        IEnumerator VolverAlCentro()
        {
            if (!hundido)
            {
                yield return Derretir(actual);
                Mostrar(masa, animadorMasa, "OLV_Masa_");
                Animar("Hundirse");
                yield return Esperar(0.8f);
            }
            if (masa != null) masa.SetActive(false);
            transform.SetPositionAndRotation(posicionInicial, rotacionInicial);
            Mostrar(formaReal, animadorForma, "OLV_Forma_");
            Animar("Reposo");
            Sonar("olvido_rugido");                                  // surge la forma real
            SonarBucle("olvido_presencia", 0.7f);                  // y mientras está, respira y late
            Sonar("olvido_latido", 1f, SubidaFormaReal);
            AlejarCamara(true);                                      // la forma real es enorme: la cámara se aleja un poco
            var t = formaReal.GetComponent<TintaOlvido>();
            if (t != null) { t.Fijar(1f); t.Formar(SubidaFormaReal); }
            Transform m = formaReal.transform;
            for (float s = 0f; s < SubidaFormaReal; s += LocalTime.Delta(transform.position))
            {
                float k = Mathf.SmoothStep(0f, 1f, s / SubidaFormaReal);
                m.localPosition = baseFormaReal + Vector3.down * (altoFormaReal * 0.55f * (1f - k));   // local: crece con la escala del jefe
                yield return null;
            }
            m.localPosition = baseFormaReal;
            hundido = false;
            yield return Esperar(0.3f);
        }

        const float SubidaFormaReal = 1.6f;

        protected override void AlCambiarFase(int fase) => Sonar("olvido_rugido", 0.8f);

        protected override IEnumerator AlEmpezar() { Sonar("olvido_rugido"); yield break; }

        void Restaurar()
        {
            SonarBucle(null);
            indice = 0;
            hundido = false;
            if (formaReal != null) formaReal.transform.localPosition = baseFormaReal;
            if (presencia != null) presencia.Expuesto(false);
            AlejarCamara(false);
            if (borrado > 0f) { borrado = 0f; OnBorrarInterfaz?.Invoke(0f); }
            Mostrar(masa, animadorMasa, "OLV_Masa_");
        }

        protected override void AlReiniciar() => Restaurar();
        void OnDestroy()
        {
            if (escalaCamara >= 0f && camara != null) camara.distanceScale3D = escalaCamara;
        }

        protected override void AlMorir()
        {
            SonarBucle(null);
            borrado = 0f;
            OnBorrarInterfaz?.Invoke(0f);                          // al vencerlo la interfaz vuelve
            AlejarCamara(false);
            if (presencia != null) presencia.Soltar();             // las páginas caen y se desvanecen
        }
    }
}
