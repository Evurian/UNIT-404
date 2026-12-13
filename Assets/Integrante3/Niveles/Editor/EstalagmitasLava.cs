using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Unit404.Integrante3.Herramientas
{
    /// <summary>
    /// Estalagmitas y estalactitas de la caverna de Camazotz (nivel 5): roca volcánica oscura, irregular (una aguja
    /// principal torcida, con rebordes de goteo, y dos o tres agujas menores en la base) y vetas de lava que brillan.
    /// La malla se genera aquí (sin Blender), con caras planas como el resto del arte, en dos submallas (roca y lava),
    /// y se guarda como asset: unas pocas variantes reutilizadas. Mide 1 x 1 x 1 con la base en el origen.
    /// Cada pieza es un padre con el collider (algo más estrecho que la roca) y un hijo "Kit_" con la malla.
    /// </summary>
    public static class EstalagmitasLava
    {
        const string Carpeta = "Assets/Integrante3/Niveles/Mallas", CarpetaMat = "Assets/Integrante3/Niveles/Materiales";
        public const int Variantes = 4;

        public static GameObject Crear(Transform padre, string nombre, Vector3 apoyo, float ancho, float alto, bool colgando, int variante, string tag, int capa)
        {
            var go = new GameObject(nombre) { layer = capa };
            go.transform.SetParent(padre, false);
            float signo = colgando ? -1f : 1f;
            go.transform.position = apoyo + Vector3.up * signo * alto / 2f;
            if (!string.IsNullOrEmpty(tag)) go.tag = tag;
            // más estrecho que la roca y algo más corto (la punta es fina), pero apoyado en el suelo o en el techo
            var caja = go.AddComponent<BoxCollider>();
            caja.size = new Vector3(ancho * 0.5f, alto * 0.95f, ancho * 0.5f);
            caja.center = Vector3.down * signo * alto * 0.025f;

            var kit = new GameObject("Kit_" + nombre) { layer = capa };
            kit.transform.SetParent(go.transform, false);
            kit.transform.position = apoyo;
            kit.transform.rotation = Quaternion.Euler(colgando ? 180f : 0f, (variante * 97 + nombre.Length * 31) % 360, 0f);
            kit.transform.localScale = new Vector3(ancho, alto, ancho);
            kit.AddComponent<MeshFilter>().sharedMesh = Malla(variante % Variantes);
            var r = kit.AddComponent<MeshRenderer>();
            r.sharedMaterials = Materiales();
            return go;
        }

        public static Material[] Materiales()
        {
            Carpetas();
            var roca = Material(CarpetaMat + "/M_Roca_Volcanica.mat", m =>
            {
                m.SetColor("_BaseColor", new Color(0.34f, 0.28f, 0.27f));
                m.SetFloat("_Smoothness", 0.18f);
                m.DisableKeyword("_EMISSION");
            });
            var lava = Material(CarpetaMat + "/M_Lava_Vetas.mat", m =>
            {
                m.SetColor("_BaseColor", new Color(0.8f, 0.15f, 0.02f));
                m.SetFloat("_Smoothness", 0.5f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(1f, 0.2f, 0.02f) * 2.2f);   // HDR: el bloom de la noche las hace brillar
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            });
            return new[] { roca, lava };
        }

        static Material Material(string ruta, System.Action<Material> ajustar)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, ruta); }
            ajustar(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Carpetas()
        {
            if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets/Integrante3/Niveles", "Mallas");
            if (!AssetDatabase.IsValidFolder(CarpetaMat)) AssetDatabase.CreateFolder("Assets/Integrante3/Niveles", "Materiales");
        }

        public static Mesh Malla(int variante)
        {
            Carpetas();
            string ruta = Carpeta + "/Estalagmita_Lava_" + variante + ".asset";
            var nueva = Generar(variante);
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (m == null) { nueva.name = "Estalagmita_Lava_" + variante; AssetDatabase.CreateAsset(nueva, ruta); return nueva; }
            EditorUtility.CopySerialized(nueva, m);
            m.name = "Estalagmita_Lava_" + variante;
            Object.DestroyImmediate(nueva);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------- geometría ----------------

        class Constructor
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<int> roca = new List<int>(), lava = new List<int>();
            public void Tri(Vector3 a, Vector3 b, Vector3 c, bool esLava)
            {
                var lista = esLava ? lava : roca;
                lista.Add(v.Count); v.Add(a);
                lista.Add(v.Count); v.Add(b);
                lista.Add(v.Count); v.Add(c);
            }
        }

        public static Mesh Generar(int semilla)
        {
            var rnd = new System.Random(1234 + semilla * 7919);
            float R() => (float)rnd.NextDouble();
            var k = new Constructor();

            // aguja principal: casi todo el ancho, torcida hacia un lado
            float giro = R() * Mathf.PI * 2f;
            Aguja(k, rnd, Vector3.zero, 0.42f, 1f, new Vector3(Mathf.Cos(giro), 0f, Mathf.Sin(giro)) * (0.06f + R() * 0.06f), 1f);
            // agujas menores en la base, inclinadas hacia fuera
            int menores = 2 + rnd.Next(2);
            for (int i = 0; i < menores; i++)
            {
                float a = giro + Mathf.PI * (0.6f + i * 2f / menores) + R() * 0.5f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Aguja(k, rnd, dir * (0.27f + R() * 0.05f), 0.13f + R() * 0.07f, 0.32f + R() * 0.3f, dir * (0.05f + R() * 0.05f), 0.7f);
            }

            var mesh = new Mesh { name = "Estalagmita_Lava" };
            mesh.SetVertices(k.v);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(k.roca, 0);
            mesh.SetTriangles(k.lava, 1);
            mesh.RecalculateNormals();   // vértices sin compartir: caras planas
            mesh.RecalculateBounds();
            return mesh;
        }

        // Una aguja: anillos de radio decreciente con ondulaciones (rebordes de goteo y bultos), centro que se curva y punta.
        static void Aguja(Constructor k, System.Random rnd, Vector3 base0, float radio, float alto, Vector3 inclinacion, float vetas)
        {
            float R() => (float)rnd.NextDouble();
            const int seg = 13, anillos = 11;
            float f1 = R() * 6.28f, f2 = R() * 6.28f, f3 = R() * 6.28f, f4 = R() * 6.28f, f5 = R() * 6.28f;
            var p = new Vector3[anillos + 1, seg];
            for (int i = 0; i <= anillos; i++)
            {
                float t = i / (float)anillos;
                Vector3 c = base0 + inclinacion * (t * t) + Vector3.up * (alto * t - (i == 0 ? 0.04f : 0f));
                float rt = radio * Mathf.Pow(1f - t * 0.97f, 1.3f) * (1f + 0.12f * Mathf.Sin(t * 15f + f3));   // rebordes de goteo
                for (int j = 0; j < seg; j++)
                {
                    float a = j * Mathf.PI * 2f / seg;
                    float bulto = 1f + 0.2f * Mathf.Sin(3f * a + f1 + t * 4f) + 0.1f * Mathf.Sin(5f * a + f2 - t * 7f) + (R() - 0.5f) * 0.16f;
                    float r = i == anillos ? 0f : rt * bulto;
                    p[i, j] = c + new Vector3(Mathf.Cos(a) * r, (R() - 0.5f) * 0.02f * (i == anillos ? 0f : 1f), Mathf.Sin(a) * r);
                }
            }
            for (int i = 0; i < anillos; i++)
                for (int j = 0; j < seg; j++)
                {
                    int j2 = (j + 1) % seg;
                    float t = (i + 0.5f) / anillos, a = (j + 0.5f) * Mathf.PI * 2f / seg;
                    // vetas: bandas finas que suben en espiral por la roca, y la base al rojo en algunos tramos
                    float veta = Mathf.Sin(2f * a + t * 7f + f4) + 0.6f * Mathf.Sin(5f * a - t * 11f + f5);
                    bool esLava = (Mathf.Abs(veta) < 0.24f * vetas && t < 0.82f) || (i == 0 && Mathf.Sin(3f * a + f4) > 0.55f);
                    Vector3 a0 = p[i, j], a1 = p[i, j2], b0 = p[i + 1, j], b1 = p[i + 1, j2];
                    k.Tri(a0, b0, a1, esLava);
                    if (i < anillos - 1) k.Tri(a1, b0, b1, esLava);
                }
        }
    }
}
