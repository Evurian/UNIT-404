using System.Collections.Generic;
using UnityEngine;

namespace Unit404.Integrante3
{
    /// <summary>
    /// Muros que se vuelven translúcidos cuando tapan al robot, en lugar de que la cámara se meta hasta pegarse a él
    /// (caverna de Camazotz). Esos muros van en la capa Ignore Raycast: siguen frenando al robot, pero la cámara 3D, que se
    /// acerca al chocar con lo que hay detrás del robot, los atraviesa. Cada pieza guarda sus materiales opacos y unos
    /// gemelos transparentes (assets: así el build incluye la variante transparente del shader); mientras tapa la vista
    /// usa los gemelos con la opacidad bajando suave, y al dejar de tapar vuelve a los opacos.
    /// </summary>
    public class TransparenciaCamara : MonoBehaviour
    {
        [System.Serializable]
        public class Pieza
        {
            public Renderer render;
            public Material[] opacos;
            public Material[] transparentes;
        }

        public Pieza[] piezas = new Pieza[0];
        [Tooltip("Opacidad de un muro que tapa al robot.")]
        [Range(0f, 1f)] public float alfaTapando = 0.22f;
        [Tooltip("Margen alrededor de la línea cámara-robot: el muro se aclara un poco antes de cortarla.")]
        public float margen = 0.8f;
        [Tooltip("Altura sobre el robot a la que mira la cámara.")]
        public float alturaRobot = 1f;
        public float velocidad = 5f;

        static readonly int ColorBase = Shader.PropertyToID("_BaseColor");
        float[] alfas;
        MaterialPropertyBlock bloque;
        Transform jugador;
        float buscarJugador;

        void Awake()
        {
            alfas = new float[piezas.Length];
            for (int i = 0; i < alfas.Length; i++) alfas[i] = 1f;
            bloque = new MaterialPropertyBlock();
        }

        /// <summary>Opacidad actual de la pieza i (1 = opaca). Para las pruebas.</summary>
        public float Alfa(int i) => alfas != null && i >= 0 && i < alfas.Length ? alfas[i] : 1f;
        public int IndiceDe(Renderer r) => System.Array.FindIndex(piezas, p => p.render == r);

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || !BuscarJugador()) return;
            Vector3 desde = cam.transform.position, hasta = jugador.position + Vector3.up * alturaRobot;
            Vector3 seg = hasta - desde;
            float largo = seg.magnitude;
            var rayo = new Ray(desde, largo > 0.001f ? seg / largo : Vector3.forward);
            float paso = Time.deltaTime * velocidad;

            for (int i = 0; i < piezas.Length; i++)
            {
                var p = piezas[i];
                if (p.render == null) continue;
                Bounds b = p.render.bounds;
                b.Expand(margen * 2f);
                bool tapa = b.Contains(desde) || (b.IntersectRay(rayo, out float d) && d <= largo);
                float meta = tapa ? alfaTapando : 1f;
                if (Mathf.Approximately(alfas[i], meta)) continue;
                alfas[i] = Mathf.MoveTowards(alfas[i], meta, paso);
                Aplicar(p, alfas[i]);
            }
        }

        void Aplicar(Pieza p, float alfa)
        {
            if (alfa >= 0.999f)
            {
                p.render.sharedMaterials = p.opacos;
                p.render.SetPropertyBlock(null);
                for (int k = 0; k < p.opacos.Length; k++) p.render.SetPropertyBlock(null, k);
                return;
            }
            if (p.render.sharedMaterial != p.transparentes[0]) p.render.sharedMaterials = p.transparentes;
            for (int k = 0; k < p.transparentes.Length; k++)
            {
                var m = p.transparentes[k];
                Color c = m.HasProperty(ColorBase) ? m.GetColor(ColorBase) : Color.white;
                bloque.Clear();
                bloque.SetColor(ColorBase, new Color(c.r, c.g, c.b, c.a * alfa));
                p.render.SetPropertyBlock(bloque, k);
            }
        }

        bool BuscarJugador()
        {
            if (jugador != null) return true;
            if (Time.time < buscarJugador) return false;
            buscarJugador = Time.time + 1f;
            var g = GameObject.FindWithTag("Player");
            jugador = g != null ? g.transform : null;
            return jugador != null;
        }
    }
}
