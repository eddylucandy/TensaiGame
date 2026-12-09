using static Idioma_U;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Muestra las cartas guardadas del jugador humano que tiene el turno.
/// </summary>
public class BonusUI_U : MonoBehaviour
{
    [Header("Slots de almacenamiento")]
    public GameObject storageCard1;
    public GameObject storageCard2;
    public GameObject storageCard3;

    [Header("Panel de explicación")]
    public GameObject cardExplaining;
    public TextMeshProUGUI cardExplainingText;
    public Button btnUsarCarta;
    public Button btnCerrarPanel;

    [Header("Referencias del jugador")]
    public MovePlayer_U jugador;

    // === Estado interno ===
    private readonly List<GameObject> storageSlots = new List<GameObject>();
    private int cartaSeleccionadaIndex = -1;
    private TextMeshProUGUI tituloMano;
    private int numeroJugador;
    private Transform bandeja;
    private List<Carta_U> manoVisible;
    private RectTransform nube, picoNube, origenNube;
    private TMP_Text textoNube;

    /// <summary>
    /// Candado de uso: TRUE solo en tu turno y antes de tirar el dado.
    /// </summary>
    private bool puedeUsarAhora = false;

    void Awake()
    {
        storageSlots.Add(storageCard1);
        storageSlots.Add(storageCard2);
        storageSlots.Add(storageCard3);

        CrearTituloMano();
        for (int i = 0; i < storageSlots.Count; i++)
        {
            var slot = storageSlots[i];
            if (!slot) continue;
            var boton = slot.AddComponent<PulsacionCarta_U>();

            int indice = i;
            boton.onClick.AddListener(() =>
            {
                if (manoVisible != null && indice < manoVisible.Count)
                    MostrarInfoCarta(indice, manoVisible[indice]);
            });

            var rect = (RectTransform)slot.transform;
            boton.Configurar(
                () =>
                {
                    if (manoVisible != null && indice < manoVisible.Count)
                        MostrarNube(rect, manoVisible[indice].pregunta);
                },
                () => OcultarNube(rect));
        }
        OcultarMano();

        if (btnUsarCarta != null)
        {
            btnUsarCarta.onClick.RemoveAllListeners();
            btnUsarCarta.onClick.AddListener(UsarCartaSeleccionada);
        }

        if (btnCerrarPanel != null)
        {
            btnCerrarPanel.onClick.RemoveAllListeners();
            btnCerrarPanel.onClick.AddListener(CerrarPanelExplicacion);
        }
    }

    private void CrearTituloMano()
    {
        if (!storageCard1) return;
        bandeja = storageCard1.transform.parent;
        var fondo = new GameObject("Cabecera del inventario", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)fondo.transform;
        rect.SetParent(bandeja, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.sizeDelta = new Vector2(182, 24);
        var banda = fondo.GetComponent<Image>();
        banda.color = new Color32(27, 43, 41, 246);
        banda.raycastTarget = false;

        var etiqueta = new GameObject("Titular y cantidad", typeof(RectTransform), typeof(TextMeshProUGUI));
        tituloMano = etiqueta.GetComponent<TextMeshProUGUI>();
        tituloMano.rectTransform.SetParent(rect, false);
        tituloMano.rectTransform.anchorMin = Vector2.zero;
        tituloMano.rectTransform.anchorMax = Vector2.one;
        tituloMano.rectTransform.offsetMin = new Vector2(8, 0);
        tituloMano.rectTransform.offsetMax = new Vector2(-8, 0);
        if (cardExplainingText) tituloMano.font = cardExplainingText.font;
        tituloMano.textWrappingMode = TextWrappingModes.NoWrap;
        tituloMano.enableAutoSizing = true;
        tituloMano.fontSizeMin = 11;
        tituloMano.fontSizeMax = 13;
        tituloMano.fontSize = 13;
        tituloMano.fontStyle = FontStyles.Bold;
        tituloMano.alignment = TextAlignmentOptions.Left;
        tituloMano.color = new Color32(249, 233, 192, 255);
        tituloMano.raycastTarget = false;
        foreach (var slot in storageSlots)
            if (slot) ((RectTransform)slot.transform).anchoredPosition += Vector2.up * 26;
        fondo.SetActive(false);
    }

    public void MostrarPropietario(MovePlayer_U peon, int numero)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        jugador = peon;
        numeroJugador = numero;
        if (bandeja) bandeja.gameObject.SetActive(true);
        if (tituloMano) tituloMano.transform.parent.gameObject.SetActive(true);
    }

    public void OcultarMano()
    {
        manoVisible = null;
        jugador = null;
        puedeUsarAhora = false;
        CerrarPanelExplicacion();
        OcultarNube();
        foreach (var slot in storageSlots)
            if (slot) slot.SetActive(false);
        if (bandeja) bandeja.gameObject.SetActive(false);
    }

    /// <summary>
    /// Llamar desde GameManager:
    /// - true  => al empezar el turno del jugador, ANTES de habilitar el dado.
    /// - false => en cuanto el jugador tira el dado, o durante turnos de bots.
    /// </summary>
    public void SetUsoHabilitado(bool habilitar)
    {
        if (puedeUsarAhora != habilitar) CerrarPanelExplicacion();
        puedeUsarAhora = habilitar;
    }

    /// <summary>
    /// Refresca los paneles visibles según la cantidad de cartas almacenadas.
    /// </summary>
    public void ActualizarUI(List<Carta_U> cartas)
    {
        CerrarPanelExplicacion();
        OcultarNube();
        manoVisible = cartas;
        if (tituloMano) tituloMano.text = $"{Jugador(numeroJugador)} · {T("Cartas", "Cartas", "Cards")} {cartas.Count}/{storageSlots.Count}";
        foreach (var slot in storageSlots)
            if (slot) slot.SetActive(false);

        for (int i = 0; i < cartas.Count && i < storageSlots.Count; i++)
        {
            GameObject slot = storageSlots[i];
            if (!slot) continue;
            slot.SetActive(true);

            TextMeshProUGUI txt = slot.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null)
            {
                txt.text = ResumenCarta(cartas[i]);
            }
        }
    }

    private void MostrarNube(RectTransform origen, string descripcion)
    {
        if (cardExplaining && cardExplaining.activeSelf) return;
        if (!nube) CrearNube();

        origenNube = origen;
        var lienzo = (RectTransform)nube.parent;
        Rect area = lienzo.rect;
        float ancho = Mathf.Min(238, area.width - 24);
        float alto = Mathf.Max(46, textoNube.GetPreferredValues(descripcion, ancho - 22, 0).y + 20);
        nube.sizeDelta = new Vector2(ancho, alto);
        textoNube.text = descripcion;

        Rect carta = origen.rect;
        Vector2 borde = lienzo.InverseTransformPoint(origen.TransformPoint(new Vector3(carta.xMax, carta.center.y, 0)));
        float centroY = Mathf.Clamp(borde.y, area.yMin + alto / 2 + 6, area.yMax - alto / 2 - 6);
        float izquierda = Mathf.Min(borde.x + 10, area.xMax - ancho - 6);
        nube.anchoredPosition = new Vector2(izquierda - area.xMin, centroY - area.yMin);
        picoNube.anchoredPosition = new Vector2(1, Mathf.Clamp(borde.y - centroY, -alto / 2 + 10, alto / 2 - 10));
        nube.SetAsLastSibling();
        nube.gameObject.SetActive(true);
    }

    private void OcultarNube(RectTransform origen = null)
    {
        if (!nube || (origen && origen != origenNube)) return;
        nube.gameObject.SetActive(false);
        origenNube = null;
    }

    private void CrearNube()
    {
        var fondo = new GameObject("Nube de carta", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        nube = fondo.rectTransform;
        nube.SetParent(transform, false);
        nube.anchorMin = nube.anchorMax = Vector2.zero;
        nube.pivot = new Vector2(0, .5f);
        fondo.color = new Color32(255, 244, 219, 255);
        fondo.raycastTarget = false;
        if (cardExplaining && cardExplaining.TryGetComponent<Image>(out var marco) && marco.type == Image.Type.Sliced)
        {
            fondo.sprite = marco.sprite;
            fondo.type = Image.Type.Sliced;
        }

        var pico = new GameObject("Pico", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        picoNube = pico.rectTransform;
        picoNube.SetParent(nube, false);
        picoNube.anchorMin = picoNube.anchorMax = new Vector2(0, .5f);
        picoNube.sizeDelta = new Vector2(12, 12);
        picoNube.localRotation = Quaternion.Euler(0, 0, 45);
        pico.color = fondo.color;
        pico.raycastTarget = false;

        textoNube = new GameObject("Efecto", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        var texto = textoNube.rectTransform;
        texto.SetParent(nube, false);
        texto.anchorMin = Vector2.zero;
        texto.anchorMax = Vector2.one;
        texto.offsetMin = new Vector2(11, 10);
        texto.offsetMax = new Vector2(-11, -10);
        if (cardExplainingText) textoNube.font = cardExplainingText.font;
        textoNube.fontSize = 16;
        textoNube.color = new Color32(36, 51, 45, 255);
        textoNube.alignment = TextAlignmentOptions.MidlineLeft;
        textoNube.raycastTarget = false;
    }

    internal static string ResumenCarta(Carta_U carta)
    {
        return carta.accion switch
        {
            "Avanza1" => T("Avanza +1", "Avança +1", "Forward +1"),
            "Avanza2" => T("Avanza +2", "Avança +2", "Forward +2"),
            "Avanza3" => T("Avanza +3", "Avança +3", "Forward +3"),
            "RepiteTurno" => T("Repite turno", "Repete o turno", "Extra turn"),
            "Intercambia" => T("Intercambiar", "Trocar de posição", "Swap places"),
            "Inmunidad" => T("Inmunidad", "Imunidade", "Immunity"),
            "DobleDado" => T("Dado extra", "Dado extra", "Extra die"),
            "TeletransporteAdelante" => T("Teletransporte+", "Teletransporte +", "Teleport forward"),
            "ElegirDado" => T("Elegir dado", "Escolher o dado", "Choose roll"),
            "RobarCarta" => T("Robar carta", "Roubar carta", "Steal a card"),
            "Retrocede1" => T("Retrocede -1", "Recua -1", "Back -1"),
            "Retrocede2" => T("Retrocede -2", "Recua -2", "Back -2"),
            "Retrocede3" => T("Retrocede -3", "Recua -3", "Back -3"),
            "PierdeTurno" => T("Pierde turno", "Perde o turno", "Miss a turn"),
            "IrSalida" => T("A salida", "Volta à partida", "Back to start"),
            _ => T("Especial", "Especial", "Special")
        };
    }

    private void MostrarInfoCarta(int index, Carta_U carta)
    {
        OcultarNube();
        cartaSeleccionadaIndex = index;
        Etiqueta(btnUsarCarta, Usar);
        Etiqueta(btnCerrarPanel, Idioma_U.Cerrar);

        if (cardExplaining)
        {
            cardExplaining.SetActive(true);

            // El detalle se abre sobre el HUD; las decisiones de sustitución tienen prioridad.
            if (!cardExplaining.TryGetComponent<Canvas>(out var lienzo))
                lienzo = cardExplaining.AddComponent<Canvas>();

            if (lienzo)
            {
                lienzo.overrideSorting = true;
                lienzo.sortingOrder = 1;
                if (!cardExplaining.TryGetComponent<GraphicRaycaster>(out _))
                    cardExplaining.AddComponent<GraphicRaycaster>();
            }
        }

        if (cardExplainingText)
            cardExplainingText.text = $"<b>{Beneficio}</b>\n\n{carta.pregunta}\n\n" +
                                      (puedeUsarAhora ? T("Pulsa «Usar» para activar esta carta.", "Carrega em «Usar» para activar esta carta.", "Select Use to play this card.") : T("Sólo puedes usar cartas al inicio de tu turno, antes de tirar.", "Só podes usar cartas no início do teu turno, antes de lançares o dado.", "You can only play cards at the start of your turn, before rolling."));

        if (btnUsarCarta)
        {
            btnUsarCarta.interactable = puedeUsarAhora;
            btnUsarCarta.gameObject.SetActive(true);
        }
        if (btnCerrarPanel) btnCerrarPanel.gameObject.SetActive(true);
    }

    private void UsarCartaSeleccionada()
    {
        // Enforce del candado por si alguien llama por código
        if (!puedeUsarAhora)
        {
            Debug.Log("[BonusUI] No puedes usar cartas ahora. Solo al inicio de tu turno y antes de tirar.");
            return;
        }

        if (cartaSeleccionadaIndex < 0)
        {
            Debug.LogWarning("[BonusUI] No hay carta seleccionada.");
            return;
        }

        if (CartaManager_U.instancia != null && jugador != null)
        {
            CartaManager_U.instancia.UsarCartaDelStorage(cartaSeleccionadaIndex, jugador);
            Debug.Log($"[BonusUI] Usando carta en posición {cartaSeleccionadaIndex}");
        }

        CerrarPanelExplicacion();

        // Opcional: tras usar una carta, puedes seguir usando otras en el mismo turno
        // Si NO quieres permitirlo, descomenta:
        // SetUsoHabilitado(false);
    }

    private void CerrarPanelExplicacion()
    {
        if (cardExplaining) cardExplaining.SetActive(false);
        if (btnUsarCarta) btnUsarCarta.gameObject.SetActive(false);
        if (btnCerrarPanel) btnCerrarPanel.gameObject.SetActive(false);
        cartaSeleccionadaIndex = -1;
    }
}
