using UnityEngine;

/// <summary>Mantiene la composición de Figma dentro del área segura y extiende el fondo hasta los bordes.</summary>
[ExecuteAlways]
public sealed class EncuadreMenu : MonoBehaviour
{
    static readonly Vector2 Referencia = new(896, 414);
    [SerializeField] RectTransform contenido;
    [SerializeField] RectTransform fondo;
    [SerializeField, Min(1)] float anchoEnVertical = 744f;
    [SerializeField] bool extenderContenido;
    [SerializeField] Rect marcoFondo = new(0, 0, 896, 414);

    Rect ultimaArea;
    Vector2 ultimoLienzo, ultimaPantalla;

    void OnEnable() => Ajustar(true);
    void LateUpdate() => Ajustar(false);

    void Ajustar(bool forzar)
    {
        if (!contenido || !fondo) return;
        Vector2 lienzo = ((RectTransform)transform).rect.size;
        Vector2 pantalla = new(Screen.width, Screen.height);
        if (lienzo.x <= 0 || lienzo.y <= 0 || pantalla.x <= 0 || pantalla.y <= 0) return;
        Rect area = Screen.safeArea;
        if (area.width <= 0 || area.height <= 0) area = new Rect(Vector2.zero, pantalla);
        if (!forzar && lienzo == ultimoLienzo && pantalla == ultimaPantalla && area == ultimaArea) return;
        ultimoLienzo = lienzo;
        ultimaPantalla = pantalla;
        ultimaArea = area;

        Vector2 unidades = lienzo / pantalla;
        Vector2 espacio = area.size * unidades;
        float ancho = espacio.y > espacio.x ? anchoEnVertical : Referencia.x;
        float escalaContenido = Mathf.Min(espacio.x / ancho, espacio.y / Referencia.y);
        contenido.sizeDelta = extenderContenido ? espacio / escalaContenido : Referencia;
        contenido.anchoredPosition = (area.center - pantalla * .5f) * unidades;
        contenido.localScale = Vector3.one * escalaContenido;

        float escala = Mathf.Max(1f, lienzo.x / marcoFondo.width, lienzo.y / marcoFondo.height);
        Vector2 tamano = marcoFondo.size * escala;
        Vector2 margen = Vector2.Max(Vector2.zero, (tamano - lienzo) * .5f);
        Vector2 centro = (marcoFondo.center - Referencia * .5f) * escala;
        fondo.sizeDelta = tamano;
        fondo.anchoredPosition = new Vector2(Mathf.Clamp(centro.x, -margen.x, margen.x),
            Mathf.Clamp(-centro.y, -margen.y, margen.y));
    }
}
