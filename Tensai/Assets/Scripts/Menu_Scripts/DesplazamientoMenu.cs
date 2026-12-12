using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Mantiene visible el control seleccionado al recorrer una lista con teclado o mando.</summary>
[RequireComponent(typeof(ScrollRect))]
public sealed class DesplazamientoMenu : MonoBehaviour
{
    ScrollRect lista;
    GameObject ultimoFoco;

    void Awake() => lista = GetComponent<ScrollRect>();
    void OnEnable() => ultimoFoco = null;

    void LateUpdate()
    {
        var actual = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        if (actual == ultimoFoco) return;
        ultimoFoco = actual;
        if (!actual || !actual.transform.IsChildOf(lista.content)) return;

        var marco = lista.viewport ? lista.viewport : (RectTransform)lista.transform;
        var limites = RectTransformUtility.CalculateRelativeRectTransformBounds(marco, actual.transform);
        var visible = marco.rect;
        float recorrido = lista.content.rect.height - visible.height;
        if (recorrido <= 0) return;
        float ajuste = Mathf.Max(0, visible.yMin - limites.min.y) + Mathf.Min(0, visible.yMax - limites.max.y);
        if (Mathf.Abs(ajuste) < .5f) return;
        lista.StopMovement();
        lista.verticalNormalizedPosition = Mathf.Clamp01(lista.verticalNormalizedPosition - ajuste / recorrido);
    }
}
