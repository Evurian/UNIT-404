using System;
using System.Collections.Generic;
using UnityEngine;

// Disenos hechos por codigo para lo que antes era una figura basica de prueba (esferas, cajas, discos): zonas de
// tiempo, arena del techo, hachazo, niebla, barreras de las arenas, zonas de peligro, espejos y chips. Solo se ven:
// no tienen collider ni cambian el dano ni el tamano de cada zona.
public static class Disenos
{
    public const string Nombre = "Diseno";

    static readonly Color Oro = new Color(1f, 0.8f, 0.35f);
    static readonly Color Arena = new Color(0.86f, 0.68f, 0.36f);
    static readonly Color Violeta = new Color(0.62f, 0.45f, 1f);
    static readonly Color Bronce = new Color(1f, 0.55f, 0.2f);

    // Hace avanzar la animacion de un diseno. Mostrar(t) sirve para verlo en un instante fijo (capturas).
    public class Vivo : MonoBehaviour
    {
        public Action<float> paso;
        float t;
        void LateUpdate() { t += LocalTime.Delta(transform.position); paso?.Invoke(t); }
        public void Mostrar(float s) { t = s; paso?.Invoke(s); }
    }

    // ------------------------------------------------------------------ Cronos: zona de tiempo
    public static Vivo ZonaTiempo(GameObject zona, float radio)
    {
        Atenuar(zona, new Color(Violeta.r, Violeta.g, Violeta.b, 0.07f));
        Vivo vivo = Raiz(zona.transform);
        Transform raiz = vivo.transform;

        // esfera de reloj, siempre de cara a la camara
        Transform esfera = Nodo(raiz, "Reloj");
        Plano(esfera, "Fondo", MallaAro(0f, radio * 0.62f, 48, new Color(0.18f, 0.08f, 0.35f, 0.45f), new Color(0.35f, 0.2f, 0.65f, 0.15f)), 0);
        Plano(esfera, "Borde", MallaAro(radio * 0.58f, radio * 0.62f, 64, Oro, Oro), 1);
        Plano(esfera, "BordeInterior", MallaAro(radio * 0.40f, radio * 0.415f, 64, Oro, Oro), 1);
        string[] romanos = { "XII", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI" };
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI / 6f;
            Transform n = Nodo(esfera, "Numero_" + romanos[i]);
            n.localPosition = new Vector3(Mathf.Sin(a), Mathf.Cos(a)) * radio * 0.50f;
            n.localRotation = Quaternion.Euler(0f, 0f, -i * 30f);
            Plano(n, "Trazos", MallaRomano(romanos[i], radio * 0.11f, Oro), 2);
        }
        Transform horas = Nodo(esfera, "Horas"), minutos = Nodo(esfera, "Minutos");
        Plano(horas, "Aguja", MallaAguja(radio * 0.27f, radio * 0.07f, Oro), 3);
        Plano(minutos, "Aguja", MallaAguja(radio * 0.42f, radio * 0.045f, Color.white), 3);
        Plano(esfera, "Eje", MallaAro(0f, radio * 0.05f, 12, Color.white, Oro), 4);

        // dos orbitas que marcan el borde real de la zona
        Transform orbitaA = Nodo(raiz, "OrbitaA"), orbitaB = Nodo(raiz, "OrbitaB");
        Plano(orbitaA, "Aro", MallaAroCortado(radio * 0.96f, radio, 24, new Color(Violeta.r, Violeta.g, Violeta.b, 0.85f)), 1);
        Plano(orbitaB, "Aro", MallaAroCortado(radio * 0.94f, radio * 0.965f, 40, new Color(Oro.r, Oro.g, Oro.b, 0.7f)), 1);

        Grano[] granos = Granos(raiz, 46, radio * 0.085f, Arena, 7);

        vivo.paso = t =>
        {
            float entrada = Mathf.SmoothStep(0f, 1f, t / 0.4f);
            raiz.localScale = Inversa(zona.transform) * Mathf.Max(0.05f, entrada);
            Mirar(esfera);
            minutos.localRotation = Quaternion.Euler(0f, 0f, t * 110f);          // el tiempo va al reves
            horas.localRotation = Quaternion.Euler(0f, 0f, t * 18f);
            orbitaA.localRotation = Quaternion.Euler(72f, t * 35f, 0f);
            orbitaB.localRotation = Quaternion.Euler(-35f, -t * 50f, 20f);
            foreach (Grano g in granos)                                            // la arena sube en vez de caer
            {
                float y = Mathf.Repeat(g.fase + t * 0.22f * g.ritmo, 1f) * 2f - 1f;
                float r = radio * 0.92f * Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)) * g.lejos;
                g.t.localPosition = new Vector3(Mathf.Cos(g.angulo + t * 0.6f) * r, y * radio * 0.92f, Mathf.Sin(g.angulo + t * 0.6f) * r);
                Mirar(g.t);
            }
        };
        vivo.paso(0f);
        return vivo;
    }

    // ------------------------------------------------------------------ Apofis (arena del techo) y Chiyou (hachazo)
    public class Area : MonoBehaviour
    {
        public bool Golpeando { get; private set; }
        internal float desde = -1f;
        internal Vivo vivo;
        float ahora;
        internal void Reloj(float t) => ahora = t;
        public void Golpear() { if (Golpeando) return; Golpeando = true; desde = ahora; }
        public void Mostrar(float t) => vivo.Mostrar(t);
    }

    public static Area ArenaDelTecho(GameObject zona, float radio)
    {
        Ocultar(zona);
        Vivo vivo = Raiz(zona.transform);
        Transform raiz = vivo.transform;
        Area area = zona.AddComponent<Area>();
        area.vivo = vivo;

        Transform marca = Nodo(raiz, "Marca");
        Plano(marca, "Sombra", MallaAro(0f, radio, 48, new Color(0.45f, 0.3f, 0.08f, 0.30f), new Color(1f, 0.75f, 0.2f, 0.12f)), 0);
        Plano(marca, "Aro", MallaAroCortado(radio * 0.93f, radio, 22, new Color(1f, 0.82f, 0.3f, 0.95f)), 1);
        Plano(marca, "Grietas", MallaGrietas(radio * 0.9f, 9, radio * 0.035f, new Color(0.3f, 0.18f, 0.06f, 0.85f), 3), 2);

        Grano[] hilo = Granos(raiz, 26, radio * 0.11f, Arena, 11);
        Transform caida = Nodo(raiz, "Caida");
        Grano[] chorro = Granos(caida, 90, radio * 0.17f, Arena, 5);
        Transform columna = Nodo(caida, "Columna");
        Plano(columna, "Haz", MallaCaja(radio * 1.3f, radio * 3.2f, new Color(0.9f, 0.72f, 0.38f, 0.55f), new Color(0.9f, 0.72f, 0.38f, 0f)), 0);
        var rocas = new Transform[9];
        var azar = new System.Random(2);
        for (int i = 0; i < rocas.Length; i++)
            rocas[i] = Roca(caida, radio * (0.14f + 0.12f * (float)azar.NextDouble()), new Color(0.55f, 0.4f, 0.22f), 20 + i);
        Transform onda = Nodo(caida, "Onda");
        Plano(onda, "Aro", MallaAro(0.82f, 1f, 48, new Color(1f, 0.85f, 0.5f, 0f), new Color(1f, 0.85f, 0.5f, 0.9f)), 2);

        vivo.paso = t =>
        {
            area.Reloj(t);
            Mirar(marca);
            marca.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(t * 14f));
            foreach (Grano g in hilo)                                              // aviso: hilos de arena desde arriba
            {
                float k = Mathf.Repeat(g.fase + t * 1.1f * g.ritmo, 1f);
                g.t.localPosition = new Vector3(Mathf.Cos(g.angulo) * radio * 0.45f * g.lejos, Mathf.Lerp(radio * 2.6f, -radio * 0.6f, k), 0f);
                Mirar(g.t);
                g.t.gameObject.SetActive(!area.Golpeando);
            }
            caida.gameObject.SetActive(area.Golpeando);
            if (!area.Golpeando) return;
            float s = t - area.desde;
            foreach (Grano g in chorro)
            {
                float k = Mathf.Repeat(g.fase + s * 3.2f * g.ritmo, 1f);
                g.t.localPosition = new Vector3(Mathf.Cos(g.angulo) * radio * 0.8f * g.lejos, Mathf.Lerp(radio * 2.8f, -radio * 0.8f, k), Mathf.Sin(g.angulo) * radio * 0.5f * g.lejos);
                Mirar(g.t);
            }
            columna.localPosition = new Vector3(0f, radio * 0.9f, 0f);
            Mirar(columna);
            for (int i = 0; i < rocas.Length; i++)
            {
                float a = i * 2.4f, k = Mathf.Clamp01(s / 0.3f - i * 0.05f);
                rocas[i].localPosition = new Vector3(Mathf.Cos(a) * radio * 0.65f, Mathf.Lerp(radio * 2.6f, Mathf.Sin(a) * radio * 0.55f, k * k), Mathf.Sin(a * 1.7f) * radio * 0.3f);
                rocas[i].localRotation = Quaternion.Euler(s * 300f + i * 40f, i * 70f, s * 200f);
            }
            Mirar(onda);
            onda.localScale = Vector3.one * radio * Mathf.Lerp(0.3f, 1.25f, Mathf.Clamp01(s / 0.4f));
        };
        vivo.paso(0f);
        return area;
    }

    public static Area Hachazo(GameObject zona, float radio)
    {
        Ocultar(zona);
        Vivo vivo = Raiz(zona.transform);
        Transform raiz = vivo.transform;
        Area area = zona.AddComponent<Area>();
        area.vivo = vivo;

        Transform marca = Nodo(raiz, "Marca");
        Plano(marca, "Sombra", MallaAro(radio * 0.35f, radio, 64, new Color(0.6f, 0.1f, 0.05f, 0f), new Color(0.9f, 0.25f, 0.08f, 0.22f)), 0);
        Plano(marca, "Aro", MallaAroCortado(radio * 0.955f, radio, 36, new Color(1f, 0.55f, 0.2f, 0.95f)), 1);
        Plano(marca, "Puntas", MallaEstrella(radio * 0.78f, radio * 0.95f, 16, new Color(1f, 0.4f, 0.1f, 0.55f)), 1);
        Grano[] chispas = Granos(raiz, 34, radio * 0.05f, Bronce, 13);

        Transform golpe = Nodo(raiz, "Golpe");
        Transform tajos = Nodo(golpe, "Tajos");
        for (int i = 0; i < 3; i++)
        {
            Transform m = Nodo(tajos, "MediaLuna");
            m.localRotation = Quaternion.Euler(0f, 0f, i * 120f);
            Plano(m, "Filo", MallaMediaLuna(radio * 0.92f, radio * 0.34f, 150f, new Color(1f, 0.92f, 0.7f, 0.95f), new Color(1f, 0.35f, 0.08f, 0f)), 3);
        }
        Transform onda = Nodo(golpe, "Onda");
        Plano(onda, "Aro", MallaAro(0.8f, 1f, 64, new Color(1f, 0.6f, 0.2f, 0f), new Color(1f, 0.85f, 0.5f, 0.95f)), 2);
        var esquirlas = new Transform[14];
        for (int i = 0; i < esquirlas.Length; i++) esquirlas[i] = Roca(golpe, radio * 0.07f, new Color(0.45f, 0.28f, 0.14f), 40 + i);

        vivo.paso = t =>
        {
            area.Reloj(t);
            Mirar(marca);
            marca.localRotation *= Quaternion.Euler(0f, 0f, t * 30f);
            foreach (Grano g in chispas)                                           // aviso: chispas que se juntan en el hacha
            {
                float k = Mathf.Repeat(g.fase + t * 1.3f * g.ritmo, 1f);
                float r = radio * Mathf.Lerp(1f, 0.12f, k);
                g.t.localPosition = new Vector3(Mathf.Cos(g.angulo) * r, Mathf.Sin(g.angulo) * r, 0f);
                Mirar(g.t);
                g.t.gameObject.SetActive(!area.Golpeando);
            }
            golpe.gameObject.SetActive(area.Golpeando);
            if (!area.Golpeando) return;
            float s = t - area.desde, abre = Mathf.Clamp01(s / 0.18f);
            Mirar(tajos);
            tajos.localRotation *= Quaternion.Euler(0f, 0f, -s * 900f);
            tajos.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.05f, abre);
            Mirar(onda);
            onda.localScale = Vector3.one * radio * Mathf.Lerp(0.2f, 1.1f, Mathf.Clamp01(s / 0.3f));
            for (int i = 0; i < esquirlas.Length; i++)
            {
                float a = i * Mathf.PI * 2f / esquirlas.Length, r = radio * Mathf.Lerp(0.3f, 1.05f, Mathf.Clamp01(s / 0.3f));
                esquirlas[i].localPosition = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
                esquirlas[i].localRotation = Quaternion.Euler(s * 500f, i * 30f, 0f);
            }
        };
        vivo.paso(0f);
        return area;
    }

    // ------------------------------------------------------------------ Chiyou: niebla
    public static Vivo Niebla(GameObject esfera, float radio, Color color)
    {
        Ocultar(esfera);
        Vivo vivo = Raiz(esfera.transform);
        Transform raiz = vivo.transform;
        var azar = new System.Random(9);
        var nubes = new Transform[90];
        var sitios = new Vector3[nubes.Length];
        Material m = Suave(new Color(color.r, color.g, color.b, color.a * 0.55f));
        for (int i = 0; i < nubes.Length; i++)
        {
            Vector3 p;
            do p = new Vector3(Al(azar, -1f, 1f), Al(azar, -1f, 1f), Al(azar, -1f, 1f)); while (p.sqrMagnitude > 1f);
            sitios[i] = new Vector3(p.x, p.y * 0.55f, p.z) * radio * 0.8f;
            nubes[i] = Nodo(raiz, "Nube");
            Pieza(nubes[i], "Vapor", MallaCuadro(radio * Al(azar, 0.35f, 0.65f)), m, 0);
        }
        vivo.paso = t =>
        {
            raiz.localScale = Inversa(esfera.transform);
            for (int i = 0; i < nubes.Length; i++)
            {
                nubes[i].localPosition = sitios[i] + new Vector3(Mathf.Sin(t * 0.35f + i), Mathf.Sin(t * 0.5f + i * 2f) * 0.4f, Mathf.Cos(t * 0.3f + i)) * radio * 0.07f;
                Mirar(nubes[i]);
            }
        };
        vivo.paso(0f);
        return vivo;
    }

    // ------------------------------------------------------------------ barreras de las arenas: sellos que suben
    // "centro" en coordenadas de "pared"; "tamano" = grosor (x), alto (y) y ancho (z) de la cortina.
    public static Vivo Sellos(Transform pared, Vector3 centro, Vector3 tamano, Color color)
    {
        Vivo vivo = Raiz(pared);
        Transform raiz = vivo.transform;
        raiz.localPosition = centro;
        Color fuerte = new Color(color.r, color.g, color.b, 0.85f);
        int columnas = Mathf.Clamp(Mathf.RoundToInt(tamano.z / 1.6f), 2, 7), filas = Mathf.Clamp(Mathf.RoundToInt(tamano.y / 2.2f), 3, 8);
        var sellos = new List<(Transform t, float z, float fase)>();
        for (int c = 0; c < columnas; c++)
        {
            float z = Mathf.Lerp(-tamano.z / 2f, tamano.z / 2f, (c + 0.5f) / columnas);
            for (int f = 0; f < filas; f++)
            {
                Transform s = Nodo(raiz, "Sello");
                Plano(s, "Marco", MallaRombo(0.34f, 0.045f, fuerte), 1);
                Plano(s, "Nucleo", MallaRombo(0.1f, 0.1f, new Color(1f, 1f, 1f, 0.95f)), 2);
                sellos.Add((s, z, (f + (c % 2) * 0.5f) / filas));
            }
            Transform hilo = Nodo(raiz, "Hilo");
            hilo.localPosition = new Vector3(0f, 0f, z);
            hilo.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Plano(hilo, "Luz", MallaCaja(0.07f, tamano.y, new Color(color.r, color.g, color.b, 0.6f), new Color(color.r, color.g, color.b, 0.05f)), 0);
        }
        vivo.paso = t =>
        {
            foreach (var (s, z, fase) in sellos)
            {
                float k = Mathf.Repeat(fase + t * 0.09f, 1f);
                s.localPosition = new Vector3(0f, (k - 0.5f) * tamano.y, z);
                s.localRotation = Quaternion.Euler(0f, 90f, 0f);
                s.localScale = Vector3.one * Mathf.Clamp01(Mathf.Min(k, 1f - k) * 6f);
            }
        };
        vivo.paso(0f);
        return vivo;
    }

    // ------------------------------------------------------------------ zonas de peligro (rocas, suelo que se hunde)
    public static Vivo Peligro(GameObject caja, Color color, Func<bool> activa)
    {
        Ocultar(caja);
        Vivo vivo = Raiz(caja.transform);
        Transform raiz = vivo.transform;
        Vector3 tam = caja.transform.lossyScale;
        float ax = tam.x, az = tam.z, suelo = -tam.y / 2f, menor = Mathf.Min(ax, az);
        Color c = new Color(color.r, color.g, color.b, 1f);

        Transform marca = Nodo(raiz, "Marca");
        marca.localPosition = new Vector3(0f, suelo + 0.04f, 0f);
        marca.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Plano(marca, "Fondo", MallaCaja(ax, az, new Color(c.r, c.g, c.b, 0.22f), new Color(c.r, c.g, c.b, 0.22f)), 0);
        Plano(marca, "Borde", MallaMarco(ax, az, Mathf.Min(0.18f, menor * 0.08f), c), 1);
        var azar = new System.Random(17);
        int grietas = Mathf.Clamp(Mathf.RoundToInt(ax * az / 6f), 1, 14);
        float r = Mathf.Min(menor * 0.3f, 1.2f);
        for (int i = 0; i < grietas; i++)
        {
            Transform g = Nodo(marca, "Grieta");
            float u = Mathf.Repeat((i + 0.5f) * 0.618f, 1f), w = (i + 0.5f) / grietas;       // repartidas sin amontonarse
            g.localPosition = grietas == 1 ? Vector3.zero : new Vector3(Mathf.Lerp(-ax / 2f + r, ax / 2f - r, u), Mathf.Lerp(-az / 2f + r, az / 2f - r, w), 0f);
            Plano(g, "Trazo", MallaGrietas(r, 6, 0.09f, Color.Lerp(c, Color.white, 0.45f), 30 + i), 2);
        }

        Transform brote = Nodo(raiz, "Brote");
        brote.localPosition = new Vector3(0f, suelo, 0f);
        int n = Mathf.Clamp(Mathf.RoundToInt(ax * az / 1.6f), 6, 44);
        float alto = Mathf.Clamp(tam.y * 1.2f, 1.8f, 3.2f);
        var llamas = new (Transform t, float fase)[n];
        for (int i = 0; i < n; i++)
        {
            Transform p = Nodo(brote, "Llama");
            p.localPosition = new Vector3(Al(azar, -ax * 0.45f, ax * 0.45f), 0f, Al(azar, -az * 0.45f, az * 0.45f));
            float h = alto * Al(azar, 0.55f, 1f), w = Al(azar, 0.5f, 0.95f);
            Plano(p, "Lengua", MallaLlama(w, h, new Color(c.r, c.g, c.b, 0.95f), new Color(1f, 0.95f, 0.6f, 0f)), 3);
            llamas[i] = (p, (float)azar.NextDouble() * 6f);
        }

        vivo.paso = t =>
        {
            raiz.localScale = Inversa(caja.transform);
            bool sale = activa != null && activa();
            float pulso = sale ? 1f : 0.96f + 0.04f * Mathf.Abs(Mathf.Sin(t * 10f));
            marca.localScale = new Vector3(pulso, pulso, 1f);
            brote.gameObject.SetActive(sale);
            if (!sale) return;
            Camera cam = Camara();
            Vector3 mira = cam != null ? cam.transform.forward : Vector3.forward;
            mira.y = 0f;
            foreach (var (p, fase) in llamas)
            {
                p.localScale = new Vector3(1f, 0.75f + 0.25f * Mathf.Sin(t * 17f + fase), 1f);
                if (mira.sqrMagnitude > 0.001f) p.rotation = Quaternion.LookRotation(mira);
            }
        };
        vivo.paso(0f);
        return vivo;
    }

    // ------------------------------------------------------------------ Tezcatlipoca: espejo de obsidiana
    // El disco original es un cilindro acostado: su eje local Y es la normal del espejo.
    public static Vivo Espejo(GameObject disco)
    {
        Ocultar(disco);
        Vivo vivo = Raiz(disco.transform);
        Transform raiz = vivo.transform;
        Transform cara = Nodo(raiz, "Cara");
        cara.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Plano(cara, "Canto", MallaEstrella(0.82f, 0.99f, 14, new Color(0.85f, 0.6f, 0.18f, 1f)), 0);
        Plano(cara, "Obsidiana", MallaAro(0f, 0.72f, 40, new Color(0.3f, 0.17f, 0.48f, 1f), new Color(0.03f, 0.01f, 0.07f, 1f)), 1);
        Plano(cara, "Marco", MallaAro(0.72f, 0.85f, 40, new Color(0.95f, 0.72f, 0.25f, 1f), new Color(0.55f, 0.35f, 0.08f, 1f)), 2);
        for (int i = 0; i < 7; i++)
        {
            float a = i * Mathf.PI * 2f / 7f;
            Transform j = Nodo(cara, "Jade");
            j.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 0.785f;
            Plano(j, "Piedra", MallaRombo(0.06f, 0.06f, new Color(0.2f, 0.85f, 0.6f, 1f)), 3);
        }
        Transform brillo = Nodo(cara, "Brillo");
        Plano(brillo, "Reflejo", MallaMediaLuna(0.55f, 0.16f, 110f, new Color(0.85f, 0.8f, 1f, 0.8f), new Color(0.85f, 0.8f, 1f, 0f)), 3);
        var humo = new Grano[14];
        var azar = new System.Random(4);
        Material vapor = Suave(new Color(0.55f, 0.5f, 0.65f, 0.45f));
        for (int i = 0; i < humo.Length; i++)
        {
            Transform h = Nodo(cara, "Humo");
            Pieza(h, "Vapor", MallaCuadro(Al(azar, 0.3f, 0.55f)), vapor, 4);
            humo[i] = new Grano(h, azar);
        }
        vivo.paso = t =>
        {
            brillo.localRotation = Quaternion.Euler(0f, 0f, -t * 70f);
            foreach (Grano g in humo)
            {
                float k = Mathf.Repeat(g.fase + t * 0.35f * g.ritmo, 1f);
                g.t.localPosition = new Vector3(Mathf.Cos(g.angulo) * 0.6f * g.lejos + Mathf.Sin(t * 2f + g.angulo) * 0.08f, Mathf.Lerp(-0.6f, 1.1f, k), 0f);
                g.t.localScale = Vector3.one * Mathf.Sin(k * Mathf.PI);
            }
        };
        vivo.paso(0f);
        return vivo;
    }

    // ------------------------------------------------------------------ chip que se recoge
    public static Vivo Chip(GameObject caja)
    {
        Ocultar(caja);
        Vivo vivo = Raiz(caja.transform);
        Transform raiz = vivo.transform;
        Color cian = new Color(0.25f, 0.95f, 1f);
        Solido(raiz, "Placa", MallaBloque(new Vector3(0.62f, 0.62f, 0.09f)), new Color(0.04f, 0.16f, 0.2f));
        for (int i = -2; i <= 2; i++)
            foreach (var (x, y, w, h) in new[] { (i * 0.11f, 0.36f, 0.05f, 0.11f), (i * 0.11f, -0.36f, 0.05f, 0.11f), (0.36f, i * 0.11f, 0.11f, 0.05f), (-0.36f, i * 0.11f, 0.11f, 0.05f) })
                Solido(raiz, "Pata", MallaBloque(new Vector3(w, h, 0.05f)), Oro).localPosition = new Vector3(x, y, 0f);
        foreach (float z in new[] { -0.052f, 0.052f })
        {
            Transform c = Nodo(raiz, "Circuito");
            c.localPosition = new Vector3(0f, 0f, z);
            Plano(c, "Marco", MallaRombo(0.23f, 0.03f, cian), 1);
            Plano(c, "Nucleo", MallaRombo(0.11f, 0.11f, new Color(0.85f, 1f, 1f, 1f)), 2);
        }
        Transform halo = Nodo(raiz, "Halo");
        Pieza(halo, "Luz", MallaCuadro(1.5f), Suave(new Color(cian.r, cian.g, cian.b, 0.5f)), 0);
        vivo.paso = t =>
        {
            raiz.localScale = Inversa(caja.transform);
            raiz.localPosition = new Vector3(0f, Mathf.Sin(t * 3f) * 0.12f / caja.transform.lossyScale.y, 0f);
            Mirar(halo);
            Camera cam = Camara();
            if (cam != null) halo.position = raiz.position + cam.transform.forward * 0.5f;
        };
        vivo.paso(0f);
        return vivo;
    }

    // Roca facetada (con luz): para derrumbes, esquirlas y piedras de honda.
    public static Transform Roca(Transform padre, float radio, Color color, int semilla) =>
        Solido(padre, "Roca", MallaRoca(radio, semilla), color);

    // ------------------------------------------------------------------ piezas
    struct Grano
    {
        public Transform t;
        public float angulo, fase, lejos, ritmo;
        public Grano(Transform t, System.Random azar)
        {
            this.t = t;
            angulo = Al(azar, 0f, Mathf.PI * 2f); fase = Al(azar, 0f, 1f); lejos = Al(azar, 0.25f, 1f); ritmo = Al(azar, 0.7f, 1.3f);
        }
    }

    static Grano[] Granos(Transform padre, int n, float tamano, Color color, int semilla)
    {
        var azar = new System.Random(semilla);
        var lista = new Grano[n];
        Mesh rombo = MallaRombo(tamano * 0.5f, tamano * 0.5f, color);
        for (int i = 0; i < n; i++)
        {
            Transform g = Nodo(padre, "Grano");
            Plano(g, "Punto", rombo, 4);
            lista[i] = new Grano(g, azar);
        }
        return lista;
    }

    static float Al(System.Random azar, float a, float b) => Mathf.Lerp(a, b, (float)azar.NextDouble());

    static Camera Camara() => Camera.main != null ? Camera.main : UnityEngine.Object.FindAnyObjectByType<Camera>();

    static void Mirar(Transform t)
    {
        Camera cam = Camara();
        if (cam != null) t.rotation = cam.transform.rotation;
    }

    // Escala local que deja al diseno en metros aunque cuelgue de una figura estirada.
    static Vector3 Inversa(Transform padre)
    {
        Vector3 s = padre.lossyScale;
        return new Vector3(1f / Mathf.Max(1e-4f, s.x), 1f / Mathf.Max(1e-4f, s.y), 1f / Mathf.Max(1e-4f, s.z));
    }

    static Vivo Raiz(Transform padre)
    {
        Transform t = Nodo(padre, Nombre);
        t.localScale = Inversa(padre);
        return t.gameObject.AddComponent<Vivo>();
    }

    static Transform Nodo(Transform padre, string nombre)
    {
        var go = new GameObject(nombre);
        go.layer = padre.gameObject.layer;
        go.transform.SetParent(padre, false);
        return go.transform;
    }

    static void Ocultar(GameObject go)
    {
        var r = go.GetComponent<Renderer>();
        if (r != null) r.enabled = false;
    }

    static void Atenuar(GameObject go, Color color)
    {
        var r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = MaterialPrueba.Transparente(color);
    }

    static Transform Pieza(Transform padre, string nombre, Mesh malla, Material material, int orden)
    {
        Transform t = Nodo(padre, nombre);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = malla;
        var r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.sortingOrder = orden;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return t;
    }

    static Transform Plano(Transform padre, string nombre, Mesh malla, int orden) => Pieza(padre, nombre, malla, Vertices(), orden);

    static Transform Solido(Transform padre, string nombre, Mesh malla, Color color) =>
        Pieza(padre, nombre, malla, MaterialPrueba.Opaco(color), 0);

    // Sin luz, transparente y con el color de cada vertice.
    static Material vertices;
    static Material Vertices()
    {
        if (vertices == null) vertices = MaterialPrueba.Transparente(Color.white);
        return vertices;
    }

    // Mancha redonda de borde suave (vapor y halos).
    static Texture2D mancha;
    static Material Suave(Color color)
    {
        if (mancha == null)
        {
            const int n = 64;
            mancha = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var p = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).magnitude / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    p[y * n + x] = new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
                }
            mancha.SetPixels(p);
            mancha.Apply();
        }
        Material m = MaterialPrueba.Transparente(color);
        m.mainTexture = mancha;
        return m;
    }

    // ------------------------------------------------------------------ mallas (en el plano XY salvo las solidas)
    class Trazo
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> i = new List<int>();

        public void Cuatro(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color ca, Color cb, Color cd, Color ce)
        {
            int n = v.Count;
            v.Add(a); v.Add(b); v.Add(d); v.Add(e);
            c.Add(ca); c.Add(cb); c.Add(cd); c.Add(ce);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
            i.AddRange(new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
        }

        public void Cuatro(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color color) => Cuatro(a, b, d, e, color, color, color, color);

        public void Linea(Vector2 a, Vector2 b, float ancho, Color color)
        {
            Vector2 n = new Vector2(-(b - a).y, (b - a).x).normalized * ancho * 0.5f;
            Cuatro(a - n, b - n, b + n, a + n, color);
        }

        public Mesh Malla()
        {
            var m = new Mesh { name = "Diseno" };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(i, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }

    static Vector3 Polar(float r, float a) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);

    static void Arco(Trazo t, float r0, float r1, float desde, float hasta, int seg, Color dentro, Color fuera)
    {
        for (int k = 0; k < seg; k++)
        {
            float a = Mathf.Lerp(desde, hasta, k / (float)seg), b = Mathf.Lerp(desde, hasta, (k + 1) / (float)seg);
            t.Cuatro(Polar(r0, a), Polar(r1, a), Polar(r1, b), Polar(r0, b), dentro, fuera, fuera, dentro);
        }
    }

    static Mesh MallaAro(float r0, float r1, int seg, Color dentro, Color fuera)
    {
        var t = new Trazo();
        Arco(t, r0, r1, 0f, Mathf.PI * 2f, seg, dentro, fuera);
        return t.Malla();
    }

    static Mesh MallaAroCortado(float r0, float r1, int trozos, Color color)
    {
        var t = new Trazo();
        float paso = Mathf.PI * 2f / trozos;
        for (int k = 0; k < trozos; k++) Arco(t, r0, r1, k * paso, k * paso + paso * 0.68f, 4, color, color);
        return t.Malla();
    }

    // Puntas hacia fuera entre los radios r0 y r1.
    static Mesh MallaEstrella(float r0, float r1, int puntas, Color color)
    {
        var t = new Trazo();
        float paso = Mathf.PI * 2f / puntas;
        for (int k = 0; k < puntas; k++)
        {
            float a = k * paso;
            t.Cuatro(Polar(r0 * 0.9f, a), Polar(r0, a + paso * 0.35f), Polar(r1, a), Polar(r0, a - paso * 0.35f), color);
        }
        return t.Malla();
    }

    static Mesh MallaMediaLuna(float radio, float ancho, float grados, Color punta, Color cola)
    {
        var t = new Trazo();
        const int seg = 24;
        float arco = grados * Mathf.Deg2Rad;
        for (int k = 0; k < seg; k++)
        {
            float u = k / (float)seg, w = (k + 1) / (float)seg;
            float a = arco * u, b = arco * w;
            Color cu = Color.Lerp(punta, cola, u), cw = Color.Lerp(punta, cola, w);
            t.Cuatro(Polar(radio - ancho * Mathf.Sin(u * Mathf.PI), a), Polar(radio, a), Polar(radio, b), Polar(radio - ancho * Mathf.Sin(w * Mathf.PI), b), cu, cu, cw, cw);
        }
        return t.Malla();
    }

    static Mesh MallaCaja(float ancho, float alto, Color abajo, Color arriba)
    {
        var t = new Trazo();
        float x = ancho / 2f, y = alto / 2f;
        t.Cuatro(new Vector3(-x, -y), new Vector3(x, -y), new Vector3(x, y), new Vector3(-x, y), abajo, abajo, arriba, arriba);
        return t.Malla();
    }

    static Mesh MallaCuadro(float lado) => MallaCaja(lado, lado, Color.white, Color.white);

    static Mesh MallaMarco(float ancho, float alto, float grosor, Color color)
    {
        var t = new Trazo();
        float x = ancho / 2f - grosor / 2f, y = alto / 2f - grosor / 2f;
        t.Linea(new Vector2(-ancho / 2f, -y), new Vector2(ancho / 2f, -y), grosor, color);
        t.Linea(new Vector2(-ancho / 2f, y), new Vector2(ancho / 2f, y), grosor, color);
        t.Linea(new Vector2(-x, -y), new Vector2(-x, y), grosor, color);
        t.Linea(new Vector2(x, -y), new Vector2(x, y), grosor, color);
        return t.Malla();
    }

    // Rombo relleno (grosor >= radio) o solo su marco.
    static Mesh MallaRombo(float radio, float grosor, Color color)
    {
        var t = new Trazo();
        if (grosor >= radio) t.Cuatro(new Vector3(0, -radio), new Vector3(radio, 0), new Vector3(0, radio), new Vector3(-radio, 0), color);
        else
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI / 2f, b = a + Mathf.PI / 2f;
                t.Cuatro(Polar(radio - grosor, a), Polar(radio, a), Polar(radio, b), Polar(radio - grosor, b), color);
            }
        return t.Malla();
    }

    static Mesh MallaGrietas(float radio, int ramas, float ancho, Color color, int semilla)
    {
        var t = new Trazo();
        var azar = new System.Random(semilla);
        for (int k = 0; k < ramas; k++)
        {
            float a = (k + Al(azar, -0.3f, 0.3f)) * Mathf.PI * 2f / ramas;
            Vector2 antes = Vector2.zero;
            for (int p = 1; p <= 3; p++)
            {
                Vector2 q = Polar(radio * p / 3f * Al(azar, 0.8f, 1f), a + Al(azar, -0.3f, 0.3f));
                t.Linea(antes, q, ancho * (1.3f - p * 0.3f), color);
                antes = q;
            }
        }
        return t.Malla();
    }

    static Mesh MallaRomano(string numero, float alto, Color color)
    {
        var t = new Trazo();
        float g = alto * 0.13f, h = alto / 2f;
        float Ancho(char ch) => ch == 'I' ? alto * 0.25f : alto * 0.55f;
        float total = 0f;
        foreach (char ch in numero) total += Ancho(ch);
        float x = -total / 2f;
        foreach (char ch in numero)
        {
            float w = Ancho(ch), m = x + w / 2f, l = x + w * 0.1f, r = x + w * 0.9f;
            if (ch == 'I') t.Linea(new Vector2(m, -h), new Vector2(m, h), g, color);
            else if (ch == 'V') { t.Linea(new Vector2(l, h), new Vector2(m, -h), g, color); t.Linea(new Vector2(r, h), new Vector2(m, -h), g, color); }
            else { t.Linea(new Vector2(l, -h), new Vector2(r, h), g, color); t.Linea(new Vector2(l, h), new Vector2(r, -h), g, color); }
            x += w;
        }
        return t.Malla();
    }

    static Mesh MallaAguja(float largo, float ancho, Color color)
    {
        var t = new Trazo();
        t.Cuatro(new Vector3(0, -largo * 0.18f), new Vector3(ancho / 2f, 0), new Vector3(0, largo), new Vector3(-ancho / 2f, 0), color);
        return t.Malla();
    }

    static Mesh MallaLlama(float ancho, float alto, Color base_, Color punta)
    {
        var t = new Trazo();
        float x = ancho / 2f;
        Color medio = Color.Lerp(base_, punta, 0.35f); medio.a = base_.a * 0.85f;
        t.Cuatro(new Vector3(-x * 0.6f, 0), new Vector3(x * 0.6f, 0), new Vector3(x, alto * 0.3f), new Vector3(-x, alto * 0.3f), base_, base_, medio, medio);
        t.Cuatro(new Vector3(-x, alto * 0.3f), new Vector3(x, alto * 0.3f), new Vector3(x * 0.1f, alto), new Vector3(-x * 0.1f, alto), medio, medio, punta, punta);
        return t.Malla();
    }

    static Mesh MallaBloque(Vector3 tam)
    {
        var t = new Trazo();
        Vector3 h = tam / 2f;
        foreach (var (n, u, w) in new[]
        {
            (Vector3.forward, Vector3.right, Vector3.up), (Vector3.back, Vector3.left, Vector3.up),
            (Vector3.right, Vector3.back, Vector3.up), (Vector3.left, Vector3.forward, Vector3.up),
            (Vector3.up, Vector3.right, Vector3.back), (Vector3.down, Vector3.right, Vector3.forward),
        })
        {
            Vector3 c = Vector3.Scale(n, h), a = Vector3.Scale(u, h), b = Vector3.Scale(w, h);
            t.Cuatro(c - a - b, c + a - b, c + a + b, c - a + b, Color.white);
        }
        return t.Malla();
    }

    // Icosaedro con los vertices movidos al azar y caras planas.
    static Mesh MallaRoca(float radio, int semilla)
    {
        float f = (1f + Mathf.Sqrt(5f)) / 2f;
        Vector3[] p =
        {
            new Vector3(-1, f, 0), new Vector3(1, f, 0), new Vector3(-1, -f, 0), new Vector3(1, -f, 0),
            new Vector3(0, -1, f), new Vector3(0, 1, f), new Vector3(0, -1, -f), new Vector3(0, 1, -f),
            new Vector3(f, 0, -1), new Vector3(f, 0, 1), new Vector3(-f, 0, -1), new Vector3(-f, 0, 1),
        };
        int[] caras = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                        3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        var azar = new System.Random(semilla);
        for (int i = 0; i < p.Length; i++) p[i] = p[i].normalized * radio * Al(azar, 0.65f, 1.25f);
        var v = new Vector3[caras.Length];
        var tri = new int[caras.Length];
        for (int i = 0; i < caras.Length; i++) { v[i] = p[caras[i]]; tri[i] = i; }
        var m = new Mesh { name = "Roca", vertices = v, triangles = tri };
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }
}
