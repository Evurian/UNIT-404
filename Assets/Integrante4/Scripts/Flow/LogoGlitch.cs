using TMPro;
using UnityEngine;

// Logo del inicio con efecto de error (GDD 11.1): "UNIT-404" aparece desarmado y se corrige solo, en referencia
// al "registro no encontrado"; despues falla un instante de vez en cuando. Lo agrega StartMenu al titulo de la
// escena, asi que no hace falta regenerar Inicio.
public class LogoGlitch : MonoBehaviour
{
    public const float Entrada = 1.6f;      // desarmado -> correcto
    public const float Periodo = 5.5f;      // cada cuanto vuelve a fallar
    public const float Fallo = 0.28f;       // cuanto dura ese fallo

    const string Simbolos = "#%&/?<>_01=+*";
    const float Cambio = 0.06f;             // cada cuanto cambia el dibujo del error

    static readonly Color Cian = new Color(0.25f, 0.95f, 1f, 0.7f);
    static readonly Color Rojo = new Color(1f, 0.2f, 0.3f, 0.7f);

    TMP_Text titulo;
    TMP_Text cian, rojo;                    // copias de color que se separan del titulo
    string original;
    float inicio;

    public string Original => original;

    // Cuanto esta desarmado el logo (0 = correcto, 1 = del todo) a los t segundos de aparecer.
    public static float Intensidad(float t)
    {
        if (t < 0f) return 1f;
        if (t < Entrada) return 1f - t / Entrada;
        float resto = Mathf.Repeat(t - Entrada, Periodo);
        return resto > Periodo - Fallo ? 0.45f : 0f;
    }

    // El texto con cerca de "intensidad" de sus letras cambiadas por simbolos o desalineadas (texto enriquecido).
    public static string Desarmar(string texto, float intensidad, int semilla)
    {
        if (intensidad <= 0f) return texto;
        var azar = new System.Random(semilla);
        var salida = new System.Text.StringBuilder();
        foreach (char letra in texto)
        {
            if (azar.NextDouble() >= intensidad) { salida.Append(letra); continue; }
            int salto = azar.Next(-18, 19);
            char otra = azar.NextDouble() < 0.6 ? Simbolos[azar.Next(Simbolos.Length)] : letra;
            salida.Append("<voffset=").Append(salto).Append("px><noparse>").Append(otra).Append("</noparse></voffset>");
        }
        return salida.ToString();
    }

    void Awake()
    {
        titulo = GetComponent<TMP_Text>();
        original = titulo.text;
        titulo.richText = true;
        cian = Copia("LogoCian", Cian);
        rojo = Copia("LogoRojo", Rojo);
    }

    void OnEnable()
    {
        inicio = Time.unscaledTime;
        Mostrar(0f);
    }

    void Update() => Mostrar(Time.unscaledTime - inicio);

    public void Mostrar(float t)
    {
        float k = Intensidad(t);
        bool fallando = k > 0f;
        cian.enabled = rojo.enabled = fallando;
        if (!fallando) { if (titulo.text != original) titulo.text = original; return; }

        int paso = Mathf.FloorToInt(t / Cambio);
        titulo.text = Desarmar(original, k, paso);
        cian.text = Desarmar(original, k, paso + 1000);
        rojo.text = Desarmar(original, k, paso + 2000);
        var azar = new System.Random(paso);
        float lado = 6f + 22f * k;
        Vector2 sitio = titulo.rectTransform.anchoredPosition;
        cian.rectTransform.anchoredPosition = sitio + new Vector2(-lado * (float)azar.NextDouble(), azar.Next(-4, 5));
        rojo.rectTransform.anchoredPosition = sitio + new Vector2(lado * (float)azar.NextDouble(), azar.Next(-4, 5));
    }

    // Copia del titulo dibujada detras, sin el componente LogoGlitch.
    TMP_Text Copia(string nombre, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        var base_ = titulo.rectTransform;
        rt.SetParent(base_.parent, false);
        rt.SetSiblingIndex(base_.GetSiblingIndex());
        rt.anchorMin = base_.anchorMin; rt.anchorMax = base_.anchorMax; rt.pivot = base_.pivot;
        rt.sizeDelta = base_.sizeDelta; rt.anchoredPosition = base_.anchoredPosition;
        var texto = go.AddComponent<TextMeshProUGUI>();
        texto.font = titulo.font;
        texto.fontSize = titulo.fontSize;
        texto.alignment = titulo.alignment;
        texto.textWrappingMode = titulo.textWrappingMode;
        texto.margin = titulo.margin;
        texto.color = color;
        texto.raycastTarget = false;
        texto.text = original;
        texto.enabled = false;
        return texto;
    }
}
