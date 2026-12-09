using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Una pulsación mantenida previsualiza la carta y consume el clic de ese puntero.</summary>
[DisallowMultipleComponent]
internal sealed class PulsacionCarta_U : Button, IBeginDragHandler, IDragHandler, ICancelHandler
{
    private const float SegundosParaPrevisualizar = .45f;
    private Action mostrar, ocultar;
    private PointerEventData puntero;
    private float inicio;
    private bool prolongada;

    public void Configurar(Action mostrarNube, Action ocultarNube)
    {
        mostrar = mostrarNube;
        ocultar = ocultarNube;
    }

    public override void OnPointerDown(PointerEventData evento)
    {
        base.OnPointerDown(evento);
        if (evento.button != PointerEventData.InputButton.Left || puntero != null || !IsInteractable()) return;
        puntero = evento;
        inicio = Time.unscaledTime;
        prolongada = false;
    }

    private void Update()
    {
        if (puntero == null || prolongada || Time.unscaledTime - inicio < SegundosParaPrevisualizar) return;
        prolongada = true;
        puntero.eligibleForClick = false;
        mostrar();
    }

    public override void OnPointerUp(PointerEventData evento)
    {
        base.OnPointerUp(evento);
        if (puntero == null || evento.pointerId != puntero.pointerId) return;
        if (prolongada || Time.unscaledTime - inicio >= SegundosParaPrevisualizar)
            evento.eligibleForClick = false;
        puntero = null;
        ocultar();
    }

    public override void OnPointerClick(PointerEventData evento)
    {
        if (evento.eligibleForClick) base.OnPointerClick(evento);
    }

    public override void OnPointerExit(PointerEventData evento)
    {
        base.OnPointerExit(evento);
        if (puntero != null && evento.pointerId == puntero.pointerId) Cancelar();
    }

    public void OnBeginDrag(PointerEventData evento)
    {
        if (puntero != null && evento.pointerId == puntero.pointerId) Cancelar();
    }
    public void OnDrag(PointerEventData evento) { }
    public void OnCancel(BaseEventData evento) => Cancelar();

    protected override void OnDisable()
    {
        Cancelar();
        base.OnDisable();
    }

    private void Cancelar()
    {
        if (puntero == null) return;
        puntero.eligibleForClick = false;
        puntero = null;
        ocultar();
    }
}
