using static Idioma_U;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// UI de cartas bonus almacenadas (sólo info siempre; usar sólo en tu turno y antes de tirar).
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
        foreach (var slot in storageSlots)
            if (slot) slot.SetActive(false);
        CerrarPanelExplicacion();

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
        var bandeja = storageCard1.transform.parent;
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
        if (tituloMano) tituloMano.transform.parent.gameObject.SetActive(true);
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

            if (!slot.TryGetComponent<Button>(out var boton))
                boton = slot.AddComponent<Button>();
            int index = i;
            boton.onClick.RemoveAllListeners();
            boton.onClick.AddListener(() =>
            {
                if (index < cartas.Count) MostrarInfoCarta(index, cartas[index]);
            });

            var trigger = slot.GetComponent<EventTrigger>();
            if (trigger != null) Destroy(trigger);
        }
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
            "DobleDado" => T("Doble dado", "Dado duplo", "Double roll"),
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
