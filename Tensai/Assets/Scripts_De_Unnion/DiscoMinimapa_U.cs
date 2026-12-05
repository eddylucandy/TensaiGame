using UnityEngine;
using UnityEngine.UI;

/// <summary>Disco vectorial para el aro, la máscara de stencil y la zona pulsable del minimapa.</summary>
public sealed class DiscoMinimapa_U : MaskableGraphic, ICanvasRaycastFilter
{
    const int Segmentos = 80;

    protected override void OnPopulateMesh(VertexHelper malla)
    {
        malla.Clear();
        Rect rect = rectTransform.rect;
        Vector2 centro = rect.center;
        float radio = Mathf.Min(rect.width, rect.height) * .5f;
        malla.AddVert(centro, color, Vector2.zero);
        for (int i = 0; i < Segmentos; i++)
        {
            float angulo = i * (2f * Mathf.PI / Segmentos);
            var borde = centro + radio * new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo));
            malla.AddVert(borde, color, Vector2.zero);
        }
        for (int i = 0; i < Segmentos; i++)
            malla.AddTriangle(0, 1 + (i + 1) % Segmentos, 1 + i);
    }

    public bool IsRaycastLocationValid(Vector2 pantalla, Camera camara)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, pantalla, camara, out var local))
            return false;
        Rect rect = rectTransform.rect;
        float radio = Mathf.Min(rect.width, rect.height) * .5f;
        return radio > 0f && (local - rect.center).sqrMagnitude <= radio * radio;
    }
}
