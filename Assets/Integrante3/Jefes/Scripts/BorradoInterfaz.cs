using System.Collections.Generic;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// GDD §8.8: la forma real de El Olvido "borra poco a poco la interfaz (vidas, combustible, chips) y el jugador pelea de
    /// memoria". Va en el HUD del nivel 8 (del Integrante 4; no se toca su prefab ni sus scripts: lo añade el constructor del
    /// Archivo a la instancia de la escena). Escucha JefeOlvido.OnBorrarInterfaz (0..1, sube 0,2 en cada pulso). Las piezas se
    /// borran de una en una (`entrePiezas` segundos entre ellas, aunque un pulso libere varias), de lo que menos le hace falta
    /// al jugador a lo que más: glifos, minimapa, puntaje, Ada, anomalía, chips, combustible, marca de objetivo, núcleos
    /// (vidas) y, al final, el cuadro de arriba a la derecha (va el último: contiene a las demás). Cada pieza suelta un
    /// destello y chispas de tinta (en un lienzo propio por encima del HUD, para que el atenuado no las apague), parpadea, se
    /// emborrona como tinta y desaparece; solo se ocultan, la partida sigue contándolas. Al vencerlo o si el robot muere (0)
    /// todo vuelve.
    /// La barra del jefe del Integrante 4 además atenúa todo el HUD a la vez (BossBarView): se suman.
    /// </summary>
    public class BorradoInterfaz : MonoBehaviour
    {
        [System.Serializable]
        public class Pieza
        {
            [Tooltip("A partir de este borrado (0..1) desaparece.")]
            public float desde;
            [Tooltip("Nombres de los objetos del HUD que forman la pieza.")]
            public string[] nombres;
        }

        // Por prioridad: primero lo que menos se echa en falta en la pelea; las vidas y su cuadro, lo último.
        public Pieza[] piezas =
        {
            new Pieza { desde = 0.1f, nombres = new[] { "ProgresoGlifos" } },
            new Pieza { desde = 0.2f, nombres = new[] { "Minimapa" } },
            new Pieza { desde = 0.3f, nombres = new[] { "Puntaje", "EtiquetaPuntaje" } },
            new Pieza { desde = 0.4f, nombres = new[] { "PanelAda" } },
            new Pieza { desde = 0.5f, nombres = new[] { "BarraAnomalia", "EtiquetaAnomalia" } },
            new Pieza { desde = 0.6f, nombres = new[] { "Ranuras" } },
            new Pieza { desde = 0.7f, nombres = new[] { "BarraCombustible", "EtiquetaCombustible", "TextoCombustible" } },
            new Pieza { desde = 0.8f, nombres = new[] { "MarcaObjetivo" } },
            new Pieza { desde = 0.9f, nombres = new[] { "Nucleos", "EtiquetaNucleos" } },
            new Pieza { desde = 1f, nombres = new[] { "PanelSuperiorDerecho" } },
        };
        [Tooltip("Segundos que tarda en borrarse cada pieza.")]
        public float duracion = 1.4f;
        [Tooltip("Segundos entre una pieza y la siguiente cuando un pulso libera varias: nunca se borran de golpe.")]
        public float entrePiezas = 2f;
        [Tooltip("Color del destello y de las chispas al borrarse una pieza.")]
        public Color colorDestello = new Color(0.75f, 0.45f, 1f);
        public int chispas = 14;

        class Estado { public CanvasGroup grupo; public RectTransform rect; public Vector3 escala; public float visible = 1f, meta = 1f; }
        List<Estado>[] porPieza;
        float borrado, proxima;
        int siguiente;                                         // primera pieza que aún no se ha empezado a borrar

        /// <summary>Borrado actual que se ha recibido (0..1).</summary>
        public float Borrado => borrado;
        /// <summary>Cuántas veces ha empezado a borrarse una pieza (para las pruebas).</summary>
        public int PiezasBorradas { get; private set; }
        /// <summary>Destellos que siguen en pantalla (para las pruebas).</summary>
        public int DestellosVivos => efectos != null ? efectos.childCount : 0;

        // ---------------- Destello al borrarse (lienzo propio encima de todo) ----------------

        RectTransform efectos;
        static Sprite brillo;

        RectTransform Efectos()
        {
            if (efectos != null) return efectos;
            var go = new GameObject("BorradoInterfaz_Destellos", typeof(RectTransform), typeof(Canvas));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 500;
            efectos = (RectTransform)go.transform;
            return efectos;
        }

        static Sprite Brillo()
        {
            if (brillo != null) return brillo;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "BrilloBorrado" };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - n / 2f + 0.5f, y - n / 2f + 0.5f).magnitude / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            brillo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return brillo;
        }

        // Rectángulo de la pieza en píxeles de pantalla.
        static Rect EnPantalla(RectTransform r)
        {
            var canvas = r.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            var esquinas = new Vector3[4];
            r.GetWorldCorners(esquinas);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, esquinas[0]), b = RectTransformUtility.WorldToScreenPoint(cam, esquinas[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        void Destello(RectTransform pieza, bool suave)
        {
            Rect r = EnPantalla(pieza);
            if (r.width < 1f || r.height < 1f) return;
            float tam = Mathf.Clamp(Mathf.Max(r.width, r.height) * 1.3f, 60f, 420f) * (suave ? 0.7f : 1f);
            Particula("Destello", r.center, new Vector2(tam, tam * 0.6f), colorDestello * 1.2f, Vector2.zero, 0.7f, 0.6f, 1.8f);
            Particula("Nucleo", r.center, new Vector2(tam, tam) * 0.35f, Color.white, Vector2.zero, 0.45f, 0.4f, 2.2f);
            int n = suave ? chispas / 2 : chispas;
            for (int i = 0; i < n; i++)
            {
                Vector2 desde = new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax));
                Vector2 vel = (desde - r.center).normalized * Random.Range(80f, 260f) + Random.insideUnitCircle * 60f;
                bool tinta = i % 3 == 0;                             // unas son gotas de tinta, otras chispas de luz
                Color c = tinta ? new Color(0.06f, 0.04f, 0.1f, 0.9f) : Color.Lerp(colorDestello, Color.white, Random.value * 0.5f);
                float s = Random.Range(8f, 18f) * (tinta ? 1.4f : 1f);
                Particula(tinta ? "Gota" : "Chispa", desde, new Vector2(s, s), c, vel, Random.Range(0.5f, 0.9f), 1f, 0.3f);
            }
        }

        void Particula(string nombre, Vector2 pos, Vector2 tam, Color color, Vector2 vel, float vida, float escalaIni, float escalaFin)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(Efectos(), false);
            rt.position = pos;
            rt.sizeDelta = tam;
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = Brillo();
            img.raycastTarget = false;
            img.color = color;
            go.AddComponent<DestelloBorrado>().Iniciar(vel, vida, escalaIni, escalaFin);
        }

        void Awake()
        {
            porPieza = new List<Estado>[piezas.Length];
            var todos = GetComponentsInChildren<RectTransform>(true);
            for (int i = 0; i < piezas.Length; i++)
            {
                porPieza[i] = new List<Estado>();
                foreach (var n in piezas[i].nombres)
                    foreach (var r in todos)
                        if (r.name == n)
                        {
                            var g = r.GetComponent<CanvasGroup>();
                            if (g == null) g = r.gameObject.AddComponent<CanvasGroup>();
                            porPieza[i].Add(new Estado { grupo = g, rect = r, escala = r.localScale });
                        }
            }
        }

        void OnEnable() => JefeOlvido.OnBorrarInterfaz += Borrar;
        void OnDisable() => JefeOlvido.OnBorrarInterfaz -= Borrar;

        /// <summary>Visibilidad (0..1) de la primera parte de la pieza i: para las pruebas.</summary>
        public float Visible(int i) => porPieza != null && i < porPieza.Length && porPieza[i].Count > 0 ? porPieza[i][0].grupo.alpha : 1f;

        void Borrar(float valor)
        {
            borrado = Mathf.Clamp01(valor);
            if (porPieza == null) return;
            // si baja (lo vencen o muere el robot), vuelven las piezas que ya no tocan; las que tocan se borran en Update, de una en una
            for (int i = siguiente - 1; i >= 0; i--)
                if (borrado < piezas[i].desde - 0.001f) { foreach (var e in porPieza[i]) e.meta = 1f; siguiente = i; }
        }

        void EmpezarABorrar(int i)
        {
            bool primero = true;
            foreach (var e in porPieza[i])
            {
                if (e.rect.gameObject.activeInHierarchy) { Destello(e.rect, !primero); primero = false; }
                e.meta = 0f;
            }
            PiezasBorradas++;
        }

        void Update()
        {
            if (porPieza == null) return;
            float dt = Time.unscaledDeltaTime;
            if (siguiente < piezas.Length && borrado >= piezas[siguiente].desde - 0.001f && Time.unscaledTime >= proxima)
            {
                EmpezarABorrar(siguiente++);
                proxima = Time.unscaledTime + entrePiezas;
            }
            foreach (var lista in porPieza)
                foreach (var e in lista)
                {
                    if (e.grupo == null) continue;
                    // se borra despacio (tinta) y vuelve rápido
                    e.visible = Mathf.MoveTowards(e.visible, e.meta, dt / (e.meta < e.visible ? duracion : 0.4f));
                    float v = e.visible, a = v;
                    if (e.meta == 0f && v > 0.05f)
                    {
                        float parpadeo = Mathf.PerlinNoise(Time.unscaledTime * 18f, e.escala.x * 7f + e.rect.GetInstanceID() * 0.01f);
                        a = v * (parpadeo > 0.45f ? 1f : 0.25f);          // titila mientras se borra
                    }
                    e.grupo.alpha = a;
                    float borron = 1f - v;                                // se estira y se aplasta como una mancha que se corre
                    e.rect.localScale = new Vector3(e.escala.x * (1f + 0.25f * borron), e.escala.y * (1f - 0.35f * borron), e.escala.z);
                }
        }
    }

    /// <summary>Destello o chispa del borrado de la interfaz: se mueve, crece o mengua y se desvanece (tiempo real).</summary>
    public class DestelloBorrado : MonoBehaviour
    {
        Vector2 vel; float vida, t, ini, fin; UnityEngine.UI.Image img; Color color;

        public void Iniciar(Vector2 v, float duracion, float escalaIni, float escalaFin)
        {
            vel = v; vida = duracion; ini = escalaIni; fin = escalaFin;
            img = GetComponent<UnityEngine.UI.Image>(); color = img.color;
            transform.localScale = Vector3.one * ini;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            float k = Mathf.Clamp01(t / vida);
            transform.position += (Vector3)(vel * dt);
            vel *= 1f - 2.5f * dt;
            transform.localScale = Vector3.one * Mathf.Lerp(ini, fin, 1f - (1f - k) * (1f - k));
            var c = color; c.a = color.a * (k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f);
            img.color = c;
            if (t >= vida) Destroy(gameObject);
        }
    }
}
