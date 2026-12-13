using UnityEngine;

namespace Unit404.Integrante3.Jefes
{
    /// <summary>
    /// Lo que se ve de un empuje de jefe (chillido de Camazotz, ráfaga de Supay, pulso de El Olvido), para que el robot no
    /// salga despedido "de la nada":
    ///  - Aviso: mientras el jefe carga, un anillo en el suelo marca hasta dónde llega y otro crece desde el centro hasta
    ///    tocarlo justo cuando empuja.
    ///  - Onda: al empujar, un anillo grueso sale del jefe hasta el borde del alcance y se desvanece.
    ///  - Flecha: si el robot estaba dentro, una flecha sobre él apunta hacia donde lo lanza.
    /// Son LineRenderer en el mundo con el material que pone el constructor de niveles (materialOnda del jefe).
    /// </summary>
    public class OndaEmpuje : MonoBehaviour
    {
        public enum Tipo { Aviso, Onda, Flecha, Marca }

        const int Segmentos = 64;
        public Tipo tipo;
        public float radio, duracion;
        public Color color;
        public Vector3 direccion;
        public Transform objetivo, fuente;   // Marca: sigue al robot y une al jefe con él

        float t;
        LineRenderer borde, relleno;

        public static Color ColorPorDefecto => new Color(0.75f, 0.92f, 1f, 0.9f);

        public static OndaEmpuje Aviso(Vector3 centro, float radio, float segundos, Color color, Material material)
            => Crear("AvisoEmpuje", Tipo.Aviso, AlSuelo(centro), radio, Mathf.Max(0.05f, segundos), color, material, Vector3.zero);

        public static OndaEmpuje Onda(Vector3 centro, float radio, Color color, Material material)
            => Crear("OndaEmpuje", Tipo.Onda, AlSuelo(centro), radio, 0.4f, color, material, Vector3.zero);

        public static OndaEmpuje Flecha(Transform robot, Vector3 direccion, Color color, Material material)
        {
            var f = Crear("FlechaEmpuje", Tipo.Flecha, robot.position + Vector3.up * 1.2f, 1f, 0.6f, color, material, direccion);
            f.transform.SetParent(robot, true);    // va con el robot mientras sale despedido
            return f;
        }

        /// <summary>Marca de un ataque dirigido (la picada de Camazotz): un anillo en el suelo bajo el robot que se cierra
        /// sobre él durante `segundos` y una línea desde el jefe, para ver quién va a atacar y a dónde aunque vuele alto.</summary>
        public static OndaEmpuje Marca(Transform robot, Transform jefe, float segundos, Color color, Material material)
        {
            var m = Crear("MarcaPicada", Tipo.Marca, AlSuelo(robot.position), 2.4f, Mathf.Max(0.05f, segundos), color, material, Vector3.zero);
            m.objetivo = robot; m.fuente = jefe;
            m.relleno = Linea(m.transform, "Linea", material);
            m.Dibujar(0f);
            return m;
        }

        static OndaEmpuje Crear(string nombre, Tipo tipo, Vector3 pos, float radio, float duracion, Color color, Material material, Vector3 dir)
        {
            var go = new GameObject(nombre);
            go.transform.position = pos;
            var o = go.AddComponent<OndaEmpuje>();
            o.tipo = tipo; o.radio = radio; o.duracion = duracion; o.color = color; o.direccion = dir;
            if (material == null) material = new Material(Shader.Find("Sprites/Default"));
            o.borde = Linea(go.transform, "Borde", material);
            if (tipo == Tipo.Aviso) o.relleno = Linea(go.transform, "Relleno", material);
            o.Dibujar(0f);
            return o;
        }

        static LineRenderer Linea(Transform padre, string nombre, Material material)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var l = go.AddComponent<LineRenderer>();
            l.useWorldSpace = true;
            l.sharedMaterial = material;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            l.numCapVertices = 2;
            return l;
        }

        // El suelo (capa Entorno) bajo el punto: el anillo se dibuja ahí aunque el jefe esté volando.
        static Vector3 AlSuelo(Vector3 p)
        {
            int capa = LayerMask.GetMask("Entorno");
            float mejor = float.MaxValue, y = p.y;
            foreach (var h in Physics.RaycastAll(p + Vector3.up * 0.5f, Vector3.down, 40f, capa == 0 ? ~0 : capa, QueryTriggerInteraction.Ignore))
                if (h.distance < mejor) { mejor = h.distance; y = h.point.y; }
            return new Vector3(p.x, y + 0.08f, p.z);
        }

        /// <summary>Progreso de 0 a 1 (para las pruebas).</summary>
        public float Progreso => Mathf.Clamp01(t / duracion);
        public float RadioBorde => tipo == Tipo.Onda ? radio * Mathf.Clamp01(Progreso * 1.6f) : radio;

        void Update()
        {
            t += Time.deltaTime;
            Dibujar(Progreso);
            if (t >= duracion) Destroy(gameObject);
        }

        void Dibujar(float k)
        {
            Vector3 c = transform.position;
            switch (tipo)
            {
                case Tipo.Aviso:
                    // el borde parpadea cada vez más deprisa; el relleno crece hasta él
                    float parpadeo = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * Mathf.Lerp(6f, 22f, k)));
                    Circulo(borde, c, radio, 0.18f, Alfa(color, parpadeo));
                    Circulo(relleno, c, Mathf.Max(0.05f, radio * k), 0.32f, Alfa(color, 0.35f + 0.45f * k));
                    break;
                case Tipo.Onda:
                    float r = RadioBorde;
                    Circulo(borde, c, Mathf.Max(0.05f, r), Mathf.Lerp(0.9f, 0.15f, k), Alfa(color, 1f - k));
                    break;
                case Tipo.Marca:
                    if (objetivo != null) transform.position = AlSuelo(objetivo.position);
                    c = transform.position;
                    // se cierra sobre el robot y parpadea cada vez más deprisa; la línea baja del jefe hasta él
                    float pulso = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * Mathf.Lerp(8f, 26f, k)));
                    Circulo(borde, c, Mathf.Lerp(radio, 0.9f, k), Mathf.Lerp(0.18f, 0.3f, k), Alfa(color, pulso));
                    if (relleno != null && fuente != null && objetivo != null)
                    {
                        relleno.loop = false;
                        relleno.positionCount = 2;
                        relleno.SetPositions(new[] { fuente.position, objetivo.position + Vector3.up * 0.8f });
                        relleno.widthMultiplier = 0.06f;
                        Colorear(relleno, Alfa(color, 0.35f + 0.4f * k));
                    }
                    break;
                case Tipo.Flecha:
                    // punta de flecha (V) que avanza hacia donde sale el robot y se desvanece
                    Vector3 d = new Vector3(direccion.x, 0f, direccion.z);
                    if (d.sqrMagnitude < 1e-4f) d = Vector3.forward;
                    d.Normalize();
                    Vector3 lado = Vector3.Cross(Vector3.up, d) * 0.9f;
                    Vector3 punta = c + d * (1.2f + 1.8f * k);
                    borde.positionCount = 3;
                    borde.loop = false;
                    borde.SetPositions(new[] { punta - d * 1.1f + lado, punta, punta - d * 1.1f - lado });
                    borde.widthMultiplier = 0.38f;
                    Colorear(borde, Alfa(color, 1f - k * k));
                    break;
            }
        }

        static void Circulo(LineRenderer l, Vector3 c, float r, float ancho, Color col)
        {
            l.loop = true;
            l.positionCount = Segmentos;
            for (int i = 0; i < Segmentos; i++)
            {
                float a = i * Mathf.PI * 2f / Segmentos;
                l.SetPosition(i, c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            }
            l.widthMultiplier = ancho;
            Colorear(l, col);
        }

        static void Colorear(LineRenderer l, Color c) { l.startColor = c; l.endColor = c; }
        static Color Alfa(Color c, float a) => new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(a));
    }
}
