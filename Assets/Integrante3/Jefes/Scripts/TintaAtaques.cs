using System.Collections;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Efectos de los ataques de El Olvido (GDD §8.8): sus proyectiles dejan de ser esferas y pasan a ser tinta.
    /// Cada guardián imitado tiene su forma: chorro de tinta (Tiamat), veneno que gotea (Apofis), rayo de humo
    /// (Tezcatlipoca), roca de tinta ardiendo (Supay) y páginas arrancadas que vuelan girando (forma real).
    /// La tinta es oscura y se lee sobre las páginas claras del Libro; un brillo del color del guardián la hace visible
    /// en el aire. Al chocar salpica y deja una mancha en el suelo que se seca. Solo efectos: el daño sigue siendo el del
    /// proyectil (ProyectilJefe), que conserva su collider.
    /// </summary>
    public class TintaAtaques : MonoBehaviour
    {
        public enum Tipo { Chorro, Veneno, Humo, Roca, Pagina }

        [Tooltip("Partículas de tinta (mezcla alfa, bocanada blanca que se tiñe).")]
        public Material materialTinta;
        [Tooltip("Brillo aditivo del color del guardián.")]
        public Material materialBrillo;
        [Tooltip("Página arrancada (pergamino con glifos, dos caras).")]
        public Material materialPagina;
        [Tooltip("Roca de tinta con grietas de fuego (forma de Supay).")]
        public Material materialRoca;
        [Tooltip("Mancha de tinta en el suelo (Unlit transparente).")]
        public Material materialMancha;
        [Tooltip("Letras sueltas (atlas 8x8 de glifos) para la estela de las páginas.")]
        public Material materialLetras;
        [Tooltip("Rayos que caen del cielo en la fase 3 (aditivo, sin textura); lo pone el constructor de niveles.")]
        public Material materialRayo;

        public static readonly Color Tinta = new Color(0.03f, 0.025f, 0.05f, 0.9f);

        /// <summary>Viste un proyectil de El Olvido. `color` es el del guardián (brillo, gotas y mancha).</summary>
        public void Vestir(ProyectilJefe p, Tipo tipo, Color color)
        {
            if (p == null) return;
            float tam = p.transform.localScale.x;
            var esfera = p.GetComponent<Renderer>();
            if (tipo == Tipo.Roca && materialRoca != null)
            {
                esfera.sharedMaterial = materialRoca;
                p.GetComponent<MeshFilter>().sharedMesh = MallaRoca(Random.Range(0, 3));
                p.transform.localScale = new Vector3(tam * 1.15f, tam * 0.9f, tam);
                p.transform.rotation = Random.rotation;
                p.gameObject.AddComponent<GiroRoca>();
            }
            else if (esfera != null) esfera.enabled = false;
            if (tipo == Tipo.Pagina) Pagina(p.transform, tam);

            var estela = new GameObject("Tinta_" + tipo).AddComponent<EstelaTinta>();
            estela.transform.position = p.transform.position;
            estela.Iniciar(this, p.transform, tipo, color, tam);
        }

        /// <summary>
        /// Ola de tinta que corre por el suelo (la coz de arena de Cronos hecha tinta): una cresta baja que golpea (tag Enemigo)
        /// lo que toca; se salta. Sigue la altura del suelo y deja charcos.
        /// </summary>
        public OlaTinta Ola(Vector3 desde, Vector3 direccion, float ancho, float alcance, float velocidad, Color color)
        {
            direccion.y = 0f;
            var go = new GameObject("Ola_Tinta");
            go.transform.SetPositionAndRotation(desde, Quaternion.LookRotation(direccion.normalized));
            var cresta = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            cresta.name = "Cresta";
            Destroy(cresta.GetComponent<Collider>());
            cresta.transform.SetParent(go.transform, false);
            cresta.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);         // tumbada a lo ancho
            cresta.transform.localScale = new Vector3(0.9f, ancho / 2f, 1.1f);
            var r = cresta.GetComponent<Renderer>();
            r.sharedMaterial = MaterialOla(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var caja = go.AddComponent<BoxCollider>();
            caja.isTrigger = true; caja.size = new Vector3(ancho, 0.8f, 0.9f); caja.center = new Vector3(0f, 0.4f, 0f);
            go.tag = "Enemigo";
            for (float x = -ancho / 2f + 1f; x <= ancho / 2f - 0.5f; x += 2.2f)      // espuma de tinta a lo largo de la cresta
            {
                var punto = new GameObject("Espuma").transform;
                punto.SetParent(go.transform, false);
                punto.localPosition = new Vector3(x, 0.45f, 0f);
                Rastro(punto, Tinta, 0.35f, 0.7f, 0.25f, 0.45f, 4f, false, -0.2f);
                Gotas(punto, Color.Lerp(Tinta, color, 0.4f), 0.12f, 3f, 1.5f);
            }
            var ola = go.AddComponent<OlaTinta>();
            ola.Iniciar(this, alcance, velocidad, ancho, color);
            return ola;
        }

        /// <summary>
        /// Géiser de tinta: un charco que burbujea bajo `suelo` (aviso) y luego brota en columna (golpea durante `duracion`).
        /// </summary>
        public AreaPeligro Geiser(Vector3 suelo, float radio, float aviso, float duracion, Color color)
        {
            var area = AreaPeligro.Crear(suelo + Vector3.up * 1.2f, new Vector3(radio * 2f, 2.4f, radio * 2f), aviso, duracion, color);
            area.name = "Geiser_Tinta";
            area.GetComponent<Renderer>().enabled = false;                       // se ve la tinta, no la caja
            Mancha(suelo, Vector3.up, radio * 1.1f, Color.Lerp(Tinta, color, 0.45f), true);
            StartCoroutine(Brotar(area.transform, suelo, radio, aviso, color));
            return area;
        }

        /// <summary>
        /// Rayo de tinta que cae del cielo (fase 3 de El Olvido, como la lluvia de rocas de Supay): durante `aviso` segundos
        /// un anillo en el suelo marca dónde caerá y se va llenando; luego cae el rayo y la zona golpea un instante.
        /// </summary>
        public AreaPeligro RayoDelCielo(Vector3 suelo, float radio, float aviso, Color color, Material materialAviso)
        {
            var area = AreaPeligro.Crear(suelo + Vector3.up * 1.5f, new Vector3(radio * 2f, 3f, radio * 2f), aviso, 0.25f, color);
            area.name = "Rayo_Tinta";
            area.GetComponent<Renderer>().enabled = false;                       // se ve el aviso y el rayo, no la caja
            OndaEmpuje.Aviso(suelo, radio, aviso / Mathf.Max(0.01f, LocalTime.Scale(suelo)), color, materialAviso);
            StartCoroutine(CaerRayo(suelo, radio, aviso, color));
            return area;
        }

        System.Collections.IEnumerator CaerRayo(Vector3 suelo, float radio, float aviso, Color color)
        {
            for (float t = 0f; t < aviso; t += LocalTime.Delta(suelo)) yield return null;
            var go = new GameObject("Rayo_Cielo");
            go.transform.position = suelo;
            var lineas = new LineRenderer[2];
            for (int i = 0; i < lineas.Length; i++)
            {
                var l = new GameObject(i == 0 ? "Rayo" : "Rama").AddComponent<LineRenderer>();
                l.transform.SetParent(go.transform, false);
                l.useWorldSpace = true;
                l.sharedMaterial = materialRayo != null ? materialRayo : materialBrillo;
                l.positionCount = 14;
                l.numCapVertices = 2;
                l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lineas[i] = l;
            }
            Destello(go.transform, color, radio * 4f);
            Estallido(go.transform, Color.Lerp(Tinta, color, 0.5f), materialTinta, 30, radio * 0.5f, 9f, 0.7f, 1.2f);
            Charco(suelo + Vector3.up * 0.5f, radio * 0.9f, Color.Lerp(Tinta, color, 0.45f));
            const float dura = 0.35f;
            Vector3 cielo = suelo + Vector3.up * 24f + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f));
            for (float t = 0f; t < dura; t += Time.deltaTime)
            {
                float k = t / dura;
                // quebrado y vuelve a quebrarse cada frame: chisporrotea; la rama sale de la mitad
                Zigzag(lineas[0], cielo, suelo, 1.1f);
                Vector3 medio = Vector3.Lerp(cielo, suelo, Random.Range(0.35f, 0.6f));
                Zigzag(lineas[1], medio, medio + new Vector3(Random.Range(-4f, 4f), -Random.Range(3f, 6f), Random.Range(-4f, 4f)), 0.6f);
                Color c = Color.Lerp(Color.white, color, 0.35f); c.a = (1f - k * k) * Random.Range(0.7f, 1f);
                lineas[0].widthMultiplier = Mathf.Lerp(0.55f, 0.15f, k) * Mathf.Max(1f, radio / 1.8f);
                lineas[1].widthMultiplier = lineas[0].widthMultiplier * 0.45f;
                foreach (var l in lineas) { l.startColor = c; l.endColor = c; }
                yield return null;
            }
            foreach (var l in lineas) l.enabled = false;
            Destroy(go, 1.5f);
        }

        static void Zigzag(LineRenderer l, Vector3 a, Vector3 b, float salto)
        {
            int n = l.positionCount;
            Vector3 d = b - a, lado = Vector3.Cross(d, Vector3.forward).normalized, otro = Vector3.Cross(d, lado).normalized;
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), s = (i == 0 || i == n - 1) ? 0f : salto;
                l.SetPosition(i, a + d * u + lado * Random.Range(-s, s) + otro * Random.Range(-s, s));
            }
        }

        System.Collections.IEnumerator Brotar(Transform area, Vector3 suelo, float radio, float aviso, Color color)
        {
            for (float t = 0f; t < aviso; t += LocalTime.Delta(suelo)) yield return null;
            var go = new GameObject("Geiser_Brote");
            go.transform.position = suelo;
            Estallido(go.transform, Tinta, materialTinta, 40, radio * 0.9f, 9f, 1.1f, 1.2f);
            Estallido(go.transform, Color.Lerp(Tinta, color, 0.4f), materialTinta, 25, radio * 0.5f, 12f, 0.9f, 1.5f);
            Destello(go.transform, color, radio * 3f);
            Destroy(go, 2.5f);
        }

        Material materialOla;
        Material MaterialOla(Color color)
        {
            if (materialOla != null) return materialOla;
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) return materialMancha;
            materialOla = new Material(sh) { name = "Ola_Tinta" };
            materialOla.SetColor("_BaseColor", new Color(0.04f, 0.03f, 0.06f));
            materialOla.SetFloat("_Smoothness", 0.92f);
            materialOla.EnableKeyword("_EMISSION");
            materialOla.SetColor("_EmissionColor", color * 0.35f);
            return materialOla;
        }

        internal void Charco(Vector3 donde, float radio, Color color)
        {
            if (materialMancha != null && SueloFijo(donde, out RaycastHit h)) Mancha(h.point, h.normal, radio, color, false);
        }

        // ---------------- Estelas (siguen al proyectil; al desaparecer él, se apagan y salpican) ----------------

        internal void Estela(Transform padre, Tipo tipo, Color color, float tam)
        {
            switch (tipo)
            {
                case Tipo.Chorro:      // gota alargada de tinta con reflejos del color del guardián y gotas que caen
                    Nucleo(padre, color, tam * 1.1f, 1.3f);
                    Rastro(padre, Tinta, tam * 0.6f, tam * 0.9f, 0.2f, 0.35f, 50f, true);
                    Gotas(padre, Color.Lerp(Tinta, color, 0.35f), tam * 0.25f, 20f, 1.2f);
                    break;
                case Tipo.Veneno:      // bola de veneno que gotea y humea verde
                    Nucleo(padre, color, tam * 1.3f, 1f);
                    Rastro(padre, Color.Lerp(Tinta, color, 0.2f), tam * 0.6f, tam * 0.9f, 0.3f, 0.5f, 25f, false);
                    Gotas(padre, Color.Lerp(Tinta, color, 0.5f), tam * 0.3f, 16f, 1f);
                    Rastro(padre, new Color(color.r * 0.45f, color.g * 0.45f, color.b * 0.45f, 0.4f), tam * 0.4f, tam * 0.8f, 0.5f, 0.8f, 4f, false, -0.15f);
                    break;
                case Tipo.Humo:        // rayo: estela de humo morado larga y un destello estirado
                    Nucleo(padre, color, tam * 1.5f, 1.3f);
                    Rastro(padre, Color.Lerp(Tinta, color, 0.25f), tam * 0.5f, tam * 0.9f, 0.3f, 0.5f, 30f, false);
                    Rayo(padre, color, tam);
                    break;
                case Tipo.Roca:        // roca de tinta cayendo con llamas de tinta y humo negro
                    Nucleo(padre, color, tam * 1.8f, 0.9f);
                    Rastro(padre, color, tam * 0.7f, tam * 1.2f, 0.25f, 0.45f, 30f, true, -0.3f, true);
                    Rastro(padre, Tinta, tam * 1f, tam * 1.8f, 0.6f, 1f, 8f, false);
                    break;
                case Tipo.Pagina:      // letras que se desprenden de la página
                    Letras(padre, tam);
                    Nucleo(padre, color, tam * 3f, 0.8f);
                    break;
            }
        }

        // Al desaparecer el proyectil: salpica (gotas o trozos de papel) y, si está cerca del suelo, deja mancha.
        internal void Salpicar(Vector3 donde, Tipo tipo, Color color, float tam)
        {
            var go = new GameObject("Salpicadura_" + tipo);
            go.transform.position = donde;
            if (tipo == Tipo.Pagina)
            {
                Estallido(go.transform, new Color(0.88f, 0.82f, 0.68f, 1f), materialLetras != null ? materialLetras : materialTinta, 18, tam * 0.7f, 3f, 1.2f, 0.4f);
                Estallido(go.transform, Tinta, materialTinta, 10, tam * 0.4f, 2f, 0.8f, 0.3f);
            }
            else
            {
                Estallido(go.transform, tipo == Tipo.Roca ? color : Color.Lerp(Tinta, color, 0.3f), materialTinta, tipo == Tipo.Roca ? 18 : 24, tam * 0.35f, tipo == Tipo.Roca ? 5f : 4f, 0.9f, 1f);
                Destello(go.transform, color, tam * 4f);
            }
            Destroy(go, 2.5f);

            if (tipo == Tipo.Pagina || materialMancha == null) return;
            if (!SueloFijo(donde, out RaycastHit h)) return;
            float radio = tipo == Tipo.Roca ? tam * 3.2f : tipo == Tipo.Veneno ? tam * 4f : tam * 3f;
            Mancha(h.point, h.normal, radio, tipo == Tipo.Veneno ? Color.Lerp(Tinta, color, 0.35f) : Tinta, tipo == Tipo.Veneno);
        }

        // Suelo bajo el impacto, sin contar al robot ni nada que se mueva (con Rigidbody): si la tinta le da al robot, el
        // charco queda en el suelo a sus pies y no flotando encima de él.
        static readonly RaycastHit[] Impactos = new RaycastHit[8];
        internal static bool SueloFijo(Vector3 donde, out RaycastHit suelo)
        {
            suelo = default;
            int n = Physics.RaycastNonAlloc(donde + Vector3.up * 0.3f, Vector3.down, Impactos, 4f, ~0, QueryTriggerInteraction.Ignore);
            float mejor = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var c = Impactos[i].collider;
                if (c.attachedRigidbody != null || c.GetComponentInParent<CharacterController>() != null) continue;
                if (c.CompareTag("Player") || c.CompareTag("Enemigo") || c.CompareTag("Jefe")) continue;
                if (Impactos[i].normal.y < 0.6f) continue;           // solo suelo, no paredes ni cabezas
                if (Impactos[i].distance < mejor) { mejor = Impactos[i].distance; suelo = Impactos[i]; }
            }
            return mejor < float.MaxValue;
        }

        // ---------------- Piezas ----------------

        void Pagina(Transform padre, float tam)
        {
            var go = new GameObject("Pagina");
            go.transform.SetParent(padre, false);
            go.transform.localScale = new Vector3(2.6f, 3.6f, 2.6f);         // ~0,6 x 0,8 m (512x704: proporción de la textura)
            go.AddComponent<MeshFilter>().sharedMesh = MallaPagina();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = materialPagina;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<PaginaVolando>();
        }

        static readonly Mesh[] mallasRoca = new Mesh[3];
        // Piedra irregular: icosaedro subdividido con caras planas y bultos al azar (no una bola lisa).
        static Mesh MallaRoca(int variante)
        {
            if (mallasRoca[variante] != null) return mallasRoca[variante];
            float f = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new System.Collections.Generic.List<Vector3> {
                new Vector3(-1, f, 0), new Vector3(1, f, 0), new Vector3(-1, -f, 0), new Vector3(1, -f, 0), new Vector3(0, -1, f), new Vector3(0, 1, f),
                new Vector3(0, -1, -f), new Vector3(0, 1, -f), new Vector3(f, 0, -1), new Vector3(f, 0, 1), new Vector3(-f, 0, -1), new Vector3(-f, 0, 1) };
            int[] caras = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            var medios = new System.Collections.Generic.Dictionary<long, int>();
            int Medio(int a, int b)
            {
                long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (!medios.TryGetValue(k, out int i)) { i = v.Count; v.Add((v[a] + v[b]) * 0.5f); medios[k] = i; }
                return i;
            }
            var t = new System.Collections.Generic.List<int>();
            for (int c = 0; c < caras.Length; c += 3)
            {
                int a = caras[c], b = caras[c + 1], d = caras[c + 2], ab = Medio(a, b), bd = Medio(b, d), da = Medio(d, a);
                t.AddRange(new[] { a, ab, da, b, bd, ab, d, da, bd, ab, bd, da });
            }
            var rnd = new System.Random(17 + variante * 31);
            for (int i = 0; i < v.Count; i++)
            {
                Vector3 n = v[i].normalized;
                float bulto = 0.82f + (float)rnd.NextDouble() * 0.3f + 0.12f * Mathf.PerlinNoise(n.x * 2f + variante * 3f, n.z * 2f + n.y);
                v[i] = n * 0.5f * bulto;
            }
            var pos = new Vector3[t.Count]; var tri = new int[t.Count]; var uv = new Vector2[t.Count];
            for (int i = 0; i < t.Count; i++)                       // vértices sin compartir: caras planas, aristas de piedra
            {
                pos[i] = v[t[i]]; tri[i] = i;
                Vector3 n = pos[i].normalized;
                uv[i] = new Vector2(0.5f + Mathf.Atan2(n.z, n.x) / (2f * Mathf.PI), 0.5f + Mathf.Asin(Mathf.Clamp(n.y, -1f, 1f)) / Mathf.PI);
            }
            var m = new Mesh { name = "Roca_Tinta_" + variante, vertices = pos, uv = uv, triangles = tri };
            m.RecalculateNormals(); m.RecalculateBounds();
            return mallasRoca[variante] = m;
        }

        static Mesh mallaPagina;
        // Hoja algo curvada (no un plano rígido), 4x4 vértices con un arco a lo ancho. Dos caras con vértices propios y
        // normales opuestas, separadas 2 mm (si compartieran vértices las normales se anularían y se vería negra).
        internal static Mesh MallaPagina()
        {
            if (mallaPagina != null) return mallaPagina;
            const int n = 4, por = (n + 1) * (n + 1);
            var v = new Vector3[por * 2]; var uv = new Vector2[v.Length];
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    float x = i / (float)n - 0.5f, y = j / (float)n - 0.5f;
                    var p = new Vector3(x * 0.5f, y * 0.5f, -0.06f * (1f - 4f * x * x) - 0.03f * y * y * 4f);
                    v[j * (n + 1) + i] = p + Vector3.back * 0.001f;
                    v[por + j * (n + 1) + i] = p + Vector3.forward * 0.001f;
                    uv[j * (n + 1) + i] = uv[por + j * (n + 1) + i] = new Vector2(i / (float)n, j / (float)n);
                }
            var t = new int[n * n * 12];
            int k = 0;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = j * (n + 1) + i, b = a + 1, c = a + n + 1, d = c + 1;
                    t[k++] = a; t[k++] = c; t[k++] = b; t[k++] = b; t[k++] = c; t[k++] = d;
                    a += por; b += por; c += por; d += por;                              // cara de atrás
                    t[k++] = a; t[k++] = b; t[k++] = c; t[k++] = b; t[k++] = d; t[k++] = c;
                }
            mallaPagina = new Mesh { name = "Pagina_Arrancada", vertices = v, uv = uv, triangles = t };
            mallaPagina.RecalculateNormals();
            mallaPagina.RecalculateBounds();
            return mallaPagina;
        }

        void Nucleo(Transform padre, Color color, float tamano, float intensidad)
        {
            var ps = Sistema("Brillo", padre, materialBrillo, 1);
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startLifetime = 100000f; m.startSpeed = 0f; m.startSize = tamano;
            m.startColor = new Color(color.r, color.g, color.b, 1f) * intensidad;
            var e = ps.emission; e.rateOverTime = 0f;
            ps.GetComponent<ParticleSystemRenderer>().sortingFudge = -20f;   // por delante de su propia estela de tinta
            ps.Emit(1);
        }

        // Estela que se queda atrás: bocanadas que crecen y se desvanecen. `estirada` = gotas alargadas en la dirección.
        void Rastro(Transform padre, Color color, float min, float max, float vidaMin, float vidaMax, float porMetro, bool estirada,
                    float gravedad = 0f, bool aditiva = false)
        {
            var ps = Sistema(aditiva ? "Llamas_Tinta" : "Rastro", padre, aditiva ? materialBrillo : materialTinta, 300);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(vidaMin, vidaMax);
            m.startSize = new ParticleSystem.MinMaxCurve(min, max);
            m.startColor = color;
            m.gravityModifier = gravedad;
            var f = ps.shape; f.enabled = true; f.shapeType = ParticleSystemShapeType.Sphere; f.radius = min * 0.3f;
            var e = ps.emission; e.rateOverTime = 10f; e.rateOverDistance = porMetro;
            var tam = ps.sizeOverLifetime; tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, estirada ? 0.2f : 1.6f)));
            var col = ps.colorOverLifetime;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            if (estirada) { var vel = ps.inheritVelocity; vel.enabled = true; vel.mode = ParticleSystemInheritVelocityMode.Initial; vel.curve = 0.15f; }
        }

        // Gotas que se desprenden y caen.
        void Gotas(Transform padre, Color color, float tamano, float porMetro, float gravedad)
        {
            var ps = Sistema("Gotas", padre, materialTinta, 120);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            m.startSize = new ParticleSystem.MinMaxCurve(tamano * 0.6f, tamano * 1.2f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1f);
            m.startColor = color;
            m.gravityModifier = gravedad;
            var f = ps.shape; f.enabled = true; f.shapeType = ParticleSystemShapeType.Sphere; f.radius = tamano;
            var e = ps.emission; e.rateOverTime = 4f; e.rateOverDistance = porMetro;
            var tam = ps.sizeOverLifetime; tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.5f)));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1.5f;
        }

        // Destello estirado en la dirección del vuelo (el "rayo").
        void Rayo(Transform padre, Color color, float tam)
        {
            var ps = Sistema("Rayo", padre, materialBrillo, 60);
            var m = ps.main;
            m.startLifetime = 0.22f;
            m.startSize = tam * 0.8f;
            m.startColor = new Color(color.r, color.g, color.b, 1f) * 1.3f;
            var e = ps.emission; e.rateOverTime = 0f; e.rateOverDistance = 14f;
            var vel = ps.inheritVelocity; vel.enabled = true; vel.mode = ParticleSystemInheritVelocityMode.Initial; vel.curve = 0.35f;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.14f; r.lengthScale = 1.6f;
            var rot = ps.rotationOverLifetime; rot.enabled = false;
        }

        void Letras(Transform padre, float tam)
        {
            var ps = Sistema("Letras", padre, materialLetras != null ? materialLetras : materialTinta, 80);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            m.startSize = new ParticleSystem.MinMaxCurve(tam * 0.35f, tam * 0.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            m.startColor = new Color(1f, 0.88f, 0.65f, 1f);               // letras de pergamino que se desprenden
            m.gravityModifier = -0.05f;
            var f = ps.shape; f.enabled = true; f.shapeType = ParticleSystemShapeType.Sphere; f.radius = tam * 0.6f;
            var e = ps.emission; e.rateOverTime = 8f; e.rateOverDistance = 4f;
            if (materialLetras != null) UnaLetra(ps);
            var rot = ps.rotationOverLifetime; rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
        }

        // Cada partícula, una letra al azar del atlas 8x8.
        static void UnaLetra(ParticleSystem ps)
        {
            var hoja = ps.textureSheetAnimation; hoja.enabled = true; hoja.numTilesX = 8; hoja.numTilesY = 8;
            hoja.animation = ParticleSystemAnimationType.WholeSheet;
            hoja.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            hoja.startFrame = new ParticleSystem.MinMaxCurve(0f, 63f / 64f);
            hoja.cycleCount = 1;
        }

        void Estallido(Transform padre, Color color, Material material, int cuantas, float tamano, float velocidad, float vida, float gravedad)
        {
            if (material == null) return;
            var ps = Sistema("Estallido", padre, material, cuantas);
            if (material == materialLetras) UnaLetra(ps);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(vida * 0.6f, vida);
            m.startSize = new ParticleSystem.MinMaxCurve(tamano * 0.5f, tamano * 1.3f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(velocidad * 0.4f, velocidad);
            m.startColor = color;
            m.gravityModifier = gravedad;
            var f = ps.shape; f.enabled = true; f.shapeType = ParticleSystemShapeType.Hemisphere; f.radius = tamano * 0.3f;
            f.rotation = new Vector3(-90f, 0f, 0f);
            var e = ps.emission; e.rateOverTime = 0f;
            var tam = ps.sizeOverLifetime; tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.4f)));
            ps.Emit(cuantas);
        }

        void Destello(Transform padre, Color color, float tamano)
        {
            var ps = Sistema("Destello", padre, materialBrillo, 1);
            var m = ps.main;
            m.startLifetime = 0.3f; m.startSpeed = 0f; m.startSize = tamano;
            m.startColor = new Color(color.r, color.g, color.b, 1f) * 1.5f;
            var e = ps.emission; e.rateOverTime = 0f;
            var tam = ps.sizeOverLifetime; tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.3f)));
            ps.Emit(1);
        }

        void Mancha(Vector3 punto, Vector3 normal, float radio, Color color, bool burbujas)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Mancha_Tinta";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = punto + normal * 0.03f;
            go.transform.rotation = Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            go.transform.localScale = Vector3.one * radio * 2f;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = materialMancha;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<ManchaTinta>().Iniciar(color, 3.5f);
            if (burbujas)
            {
                var ps = Sistema("Burbujas", go.transform, materialTinta, 40);
                ps.transform.rotation = Quaternion.identity;
                ps.transform.localScale = Vector3.one / (radio * 2f);
                var m = ps.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.25f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
                m.startColor = new Color(color.r * 2f, color.g * 2f, color.b * 2f, 0.6f);
                m.gravityModifier = -0.1f;
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // la duración no se cambia en marcha
                m.duration = 2.5f; m.loop = false;
                var f = ps.shape; f.enabled = true; f.shapeType = ParticleSystemShapeType.Circle; f.radius = radio * 0.6f; f.rotation = new Vector3(-90f, 0f, 0f);
                var e = ps.emission; e.rateOverTime = 10f;
                ps.Play();
            }
        }

        // Sistema base en espacio del mundo, tamaños en metros, con aparición y desvanecido suaves.
        static ParticleSystem Sistema(string nombre, Transform padre, Material material, int maximo)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.scalingMode = ParticleSystemScalingMode.Shape;
            m.maxParticles = maximo;
            m.startSpeed = 0f;
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.playOnAwake = true;
            var sh = ps.shape; sh.enabled = false;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1f, 1f);
            var tam = ps.sizeOverLifetime; tam.enabled = true;
            tam.size = new ParticleSystem.MinMaxCurve(1f);           // por defecto es una rampa 0→1: el brillo eterno no se vería
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }
    }

    /// <summary>Ola de tinta en marcha: sube, avanza siguiendo el suelo, deja charcos y al final se hunde.</summary>
    public class OlaTinta : MonoBehaviour
    {
        TintaAtaques dueno;
        float alcance, velocidad, ancho, recorrido, proximoCharco;
        Color color;
        Transform cresta;

        public float Recorrido => recorrido;

        public void Iniciar(TintaAtaques d, float alc, float vel, float anc, Color c)
        {
            dueno = d; alcance = alc; velocidad = vel; ancho = anc; color = c;
            cresta = transform.Find("Cresta");
            proximoCharco = 1.5f;
        }

        void Update()
        {
            float dt = LocalTime.Delta(transform.position);
            float paso = velocidad * dt;
            recorrido += paso;
            Vector3 p = transform.position + transform.forward * paso;
            if (TintaAtaques.SueloFijo(p + Vector3.up * 2.5f, out RaycastHit h)) p.y = Mathf.MoveTowards(p.y, h.point.y, 8f * dt);
            transform.position = p;
            float alto = Mathf.Clamp01(recorrido / 1.5f) * (1f - Mathf.Clamp01((recorrido - alcance + 2f) / 2f));   // crece y se hunde
            if (cresta != null) cresta.localPosition = Vector3.up * Mathf.Lerp(-0.5f, 0f, alto);
            if (recorrido >= proximoCharco && dueno != null)
            {
                proximoCharco += 3f;
                dueno.Charco(transform.position + transform.right * Random.Range(-ancho * 0.4f, ancho * 0.4f), Random.Range(0.8f, 1.3f), TintaAtaques.Tinta);
            }
            if (recorrido >= alcance)
            {
                foreach (var ps in GetComponentsInChildren<ParticleSystem>()) { var e = ps.emission; e.enabled = false; }
                var c = GetComponent<Collider>(); if (c != null) c.enabled = false;
                if (cresta != null) cresta.gameObject.SetActive(false);
                enabled = false;
                Destroy(gameObject, 1f);
            }
        }
    }

    /// <summary>Estela de un proyectil de El Olvido: lo sigue; cuando él desaparece deja de emitir, salpica y se borra.</summary>
    public class EstelaTinta : MonoBehaviour
    {
        TintaAtaques dueno;
        Transform objetivo;
        TintaAtaques.Tipo tipo;
        Color color;
        float tam;
        bool terminado;

        public TintaAtaques.Tipo Tipo => tipo;

        public void Iniciar(TintaAtaques d, Transform o, TintaAtaques.Tipo t, Color c, float tamano)
        {
            dueno = d; objetivo = o; tipo = t; color = c; tam = tamano;
            d.Estela(transform, t, c, tamano);
        }

        void LateUpdate()
        {
            if (terminado) return;
            if (objetivo != null) { transform.position = objetivo.position; return; }
            terminado = true;
            foreach (var ps in GetComponentsInChildren<ParticleSystem>())
            {
                var e = ps.emission; e.enabled = false;
                if (ps.main.simulationSpace == ParticleSystemSimulationSpace.Local) ps.Clear();
            }
            if (dueno != null) dueno.Salpicar(transform.position, tipo, color, tam);
            Destroy(gameObject, 1.2f);
        }
    }

    /// <summary>Roca que cae dando vueltas.</summary>
    public class GiroRoca : MonoBehaviour
    {
        Vector3 eje; float vel;
        void Start() { eje = Random.onUnitSphere; vel = Random.Range(90f, 200f); }
        void Update() => transform.Rotate(eje, vel * LocalTime.Delta(transform.position), Space.World);
    }

    /// <summary>Página arrancada que vuela girando y aleteando.</summary>
    public class PaginaVolando : MonoBehaviour
    {
        Vector3 eje;
        float giro, fase;

        void Start()
        {
            eje = Random.onUnitSphere;
            giro = Random.Range(260f, 420f) * (Random.value < 0.5f ? -1f : 1f);
            fase = Random.Range(0f, 10f);
            transform.localRotation = Random.rotation;
        }

        void Update()
        {
            float dt = LocalTime.Delta(transform.position);
            fase += dt;
            transform.Rotate(eje, giro * dt, Space.Self);
            transform.Rotate(Vector3.right, Mathf.Sin(fase * 9f) * 120f * dt, Space.Self);   // aletea
        }
    }

    /// <summary>Mancha de tinta en el suelo: aparece, se queda y se seca (se desvanece).</summary>
    public class ManchaTinta : MonoBehaviour
    {
        Color color;
        float duracion, t;
        Renderer r;
        MaterialPropertyBlock bloque;

        public void Iniciar(Color c, float segundos)
        {
            color = c; duracion = segundos;
            r = GetComponent<Renderer>();
            bloque = new MaterialPropertyBlock();
            Aplicar(0f);
        }

        void Update()
        {
            t += Time.deltaTime;
            float a = t < 0.15f ? t / 0.15f : 1f - Mathf.Clamp01((t - duracion * 0.6f) / (duracion * 0.4f));
            Aplicar(a);
            if (t > duracion) Destroy(gameObject);
        }

        void Aplicar(float a)
        {
            if (r == null) return;
            bloque.SetColor("_BaseColor", new Color(color.r, color.g, color.b, color.a * a));
            r.SetPropertyBlock(bloque);
        }

        public float Opacidad => r == null ? 0f : (t < 0.15f ? t / 0.15f : 1f - Mathf.Clamp01((t - duracion * 0.6f) / (duracion * 0.4f)));
    }
}
