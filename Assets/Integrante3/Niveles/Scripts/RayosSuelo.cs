using System.Collections.Generic;
using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Rayos de tinta que chisporrotean sobre el suelo peligroso del Archivo (nivel 8): cada poco nace, cerca del robot, un
    /// rayo quebrado que repta por el suelo y se apaga en décimas de segundo. Solo dibuja LineRenderer: no daña (eso lo
    /// hace SueloPeligroso); avisa de que ese suelo no se pisa.
    /// </summary>
    public class RayosSuelo : MonoBehaviour
    {
        public Material material;
        public Color color = new Color(1f, 0.45f, 1f, 1f);
        [Tooltip("Segundos entre rayo y rayo (de media).")]
        public float cada = 0.035f;
        public float alcance = 28f;
        public float duracion = 0.22f;
        public int maximo = 18;
        const int Puntos = 9;

        class Rayo { public LineRenderer linea; public Vector3 a, b; public float t, vida; }
        readonly List<Rayo> rayos = new List<Rayo>();
        readonly List<SueloPeligroso> zonas = new List<SueloPeligroso>();
        readonly List<Bounds> cajas = new List<Bounds>();
        float espera;
        Transform jugador;

        /// <summary>Rayos encendidos ahora (para las pruebas).</summary>
        public int Activos { get { int n = 0; foreach (var r in rayos) if (r.linea.enabled) n++; return n; } }

        void Start()
        {
            GetComponentsInChildren(zonas);
            foreach (var z in zonas) cajas.Add(z.GetComponent<BoxCollider>().bounds);
            if (material == null) material = new Material(Shader.Find("Sprites/Default"));
            for (int i = 0; i < maximo; i++)
            {
                var go = new GameObject("Rayo_" + i);
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<LineRenderer>();
                l.useWorldSpace = true;
                l.sharedMaterial = material;
                l.positionCount = Puntos;
                l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                l.receiveShadows = false;
                l.numCapVertices = 1;
                l.enabled = false;
                rayos.Add(new Rayo { linea = l });
            }
        }

        void Update()
        {
            if (jugador == null) { var j = GameObject.FindWithTag("Player"); if (j != null) jugador = j.transform; }
            Vector3 centro = jugador != null ? jugador.position : transform.position;
            espera -= Time.deltaTime;
            while (espera <= 0f)
            {
                espera += cada * Random.Range(0.5f, 1.5f);
                Nacer(centro);
            }
            foreach (var r in rayos)
            {
                if (!r.linea.enabled) continue;
                r.t += Time.deltaTime;
                if (r.t >= r.vida) { r.linea.enabled = false; continue; }
                Dibujar(r, r.t / r.vida);
            }
        }

        void Nacer(Vector3 centro)
        {
            Rayo libre = rayos.Find(r => !r.linea.enabled);
            if (libre == null || cajas.Count == 0) return;
            // una zona que quede cerca del robot, y un punto suyo en esa franja
            for (int intento = 0; intento < 6; intento++)
            {
                int i = Random.Range(0, cajas.Count);
                Bounds c = cajas[i];
                float x0 = Mathf.Max(c.min.x, centro.x - alcance), x1 = Mathf.Min(c.max.x, centro.x + alcance);
                if (x1 - x0 < 0.5f) continue;
                float y = zonas[i].superficie + 0.04f;
                Vector3 a = new Vector3(Random.Range(x0, x1), y, Random.Range(c.min.z, c.max.z));
                float ang = Random.Range(0f, Mathf.PI * 2f), largo = Random.Range(2f, 5f);
                Vector3 b = a + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * largo;
                b.x = Mathf.Clamp(b.x, c.min.x, c.max.x); b.z = Mathf.Clamp(b.z, c.min.z, c.max.z);
                libre.a = a; libre.b = b; libre.t = 0f; libre.vida = duracion * Random.Range(0.7f, 1.4f);
                libre.linea.enabled = true;
                Dibujar(libre, 0f);
                return;
            }
        }

        void Dibujar(Rayo r, float k)
        {
            // quebrado, y vuelve a quebrarse cada frame: chisporrotea
            Vector3 d = r.b - r.a, lado = Vector3.Cross(Vector3.up, d.normalized);
            for (int i = 0; i < Puntos; i++)
            {
                float u = i / (float)(Puntos - 1);
                float salto = (i == 0 || i == Puntos - 1) ? 0f : Random.Range(-0.5f, 0.5f);
                r.linea.SetPosition(i, r.a + d * u + lado * salto + Vector3.up * Random.Range(0f, 0.25f) * Mathf.Sin(u * Mathf.PI));
            }
            r.linea.widthMultiplier = Mathf.Lerp(0.16f, 0.05f, k);
            Color c = color; c.a *= (1f - k * k) * Random.Range(0.6f, 1f);
            r.linea.startColor = c; r.linea.endColor = c;
        }
    }
}
