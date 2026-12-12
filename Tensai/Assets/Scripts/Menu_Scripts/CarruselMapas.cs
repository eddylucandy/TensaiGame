using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class CarruselMapas : ScrollRect
{
    public int Indice { get; private set; }
    public int Cantidad => content.childCount;
    public FichaMapa Ficha(int indice) => content.GetChild(indice).GetComponent<FichaMapa>();
    public event System.Action<int> AlElegir;
    Vector2 inicioGesto;
    int indiceAlArrastrar;
    float siguienteRueda;
    const float Duracion = .22f;
    float inicioTransicion, origen, destino;
    bool animando;

    public void Anterior() => Centrar(Indice - 1, true);
    public void Siguiente() => Centrar(Indice + 1, true);

    public override void OnBeginDrag(PointerEventData evento)
    {
        animando = false;
        base.OnBeginDrag(evento);
        inicioGesto = evento.position;
        indiceAlArrastrar = Indice;
    }

    public override void OnEndDrag(PointerEventData evento)
    {
        base.OnEndDrag(evento);
        if (evento.button != PointerEventData.InputButton.Left) return;
        int cercano = Mathf.RoundToInt(horizontalNormalizedPosition * (Cantidad - 1));
        float dx = evento.position.x - inicioGesto.x;
        if (cercano == indiceAlArrastrar && Mathf.Abs(dx) > viewport.rect.width * viewport.lossyScale.x * .12f)
            cercano += dx < 0 ? 1 : -1;
        Centrar(cercano, true);
    }

    public override void OnScroll(PointerEventData evento)
    {
        float delta = Mathf.Abs(evento.scrollDelta.x) > Mathf.Abs(evento.scrollDelta.y) ? evento.scrollDelta.x : -evento.scrollDelta.y;
        if (Mathf.Abs(delta) < .01f || Time.unscaledTime < siguienteRueda) return;
        siguienteRueda = Time.unscaledTime + .22f;
        Centrar(Indice + (delta > 0 ? 1 : -1), true);
    }

    public void Elegir(int indice) => Centrar(indice, false);

    void Centrar(int indice, bool animar)
    {
        if (Cantidad == 0) return;
        StopMovement();
        Indice = Mathf.Clamp(indice, 0, Cantidad - 1);
        origen = horizontalNormalizedPosition;
        destino = Cantidad == 1 ? 0 : (float)Indice / (Cantidad - 1);
        animando = animar && isActiveAndEnabled && Mathf.Abs(destino - origen) > .0001f;
        inicioTransicion = Time.unscaledTime;
        if (!animando) horizontalNormalizedPosition = destino;
        AlElegir?.Invoke(Indice);
    }

    protected override void LateUpdate()
    {
        base.LateUpdate();
        if (!animando) return;
        float t = Mathf.Clamp01((Time.unscaledTime - inicioTransicion) / Duracion);
        horizontalNormalizedPosition = Mathf.Lerp(origen, destino, 1f - (1f - t) * (1f - t) * (1f - t));
        if (t >= 1f) animando = false;
    }
}
