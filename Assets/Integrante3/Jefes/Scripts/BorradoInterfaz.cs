using System.Collections.Generic;
using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// GDD §8.8: la forma real de El Olvido "borra poco a poco la interfaz (vidas, combustible, chips) y el jugador pelea de
    /// memoria". Va en el HUD del nivel 8 (del Integrante 4; no se toca su prefab ni sus scripts: lo añade el constructor del
    /// Archivo a la instancia de la escena). Escucha JefeOlvido.OnBorrarInterfaz (0..1, sube 0,25 en cada pulso) y borra una
    /// pieza en cada pulso, en el orden del GDD: núcleos (vidas), combustible, chips y, al final, el resto (minimapa,
    /// anomalía, puntaje y glifos). Cada pieza parpadea, se emborrona como tinta y desaparece; solo se ocultan, la partida
    /// sigue contándolas. Al vencerlo o si el robot muere (0) todo vuelve. El panel de Ada no se borra.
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

        public Pieza[] piezas =
        {
            new Pieza { desde = 0.25f, nombres = new[] { "Nucleos", "EtiquetaNucleos" } },
            new Pieza { desde = 0.5f, nombres = new[] { "BarraCombustible", "EtiquetaCombustible", "TextoCombustible" } },
            new Pieza { desde = 0.75f, nombres = new[] { "Ranuras" } },
            new Pieza { desde = 1f, nombres = new[] { "Minimapa", "BarraAnomalia", "EtiquetaAnomalia", "Puntaje", "EtiquetaPuntaje", "ProgresoGlifos", "MarcaObjetivo" } },
        };
        [Tooltip("Segundos que tarda en borrarse cada pieza.")]
        public float duracion = 1.4f;

        class Estado { public CanvasGroup grupo; public RectTransform rect; public Vector3 escala; public float visible = 1f, meta = 1f; }
        List<Estado>[] porPieza;
        float borrado;

        /// <summary>Borrado actual que se ha recibido (0..1).</summary>
        public float Borrado => borrado;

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
            for (int i = 0; i < piezas.Length; i++)
                foreach (var e in porPieza[i]) e.meta = borrado >= piezas[i].desde - 0.001f ? 0f : 1f;
        }

        void Update()
        {
            if (porPieza == null) return;
            float dt = Time.unscaledDeltaTime;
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
}
