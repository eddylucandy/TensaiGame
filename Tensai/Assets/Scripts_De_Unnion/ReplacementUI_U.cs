using static Idioma_U;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ReplacementUI_U : MonoBehaviour
{
    [Header("Panel de selección")]
    public GameObject selectionCanvas;
    public TextMeshProUGUI infoText;
    public Button cancelButton;
    public Button storageCard1Button;
    public Button storageCard2Button;
    public Button storageCard3Button;

    [Header("Panel de confirmación")]
    public GameObject confirmationCanvas;
    public TextMeshProUGUI notificationText;
    public Button yesButton;
    public Button noButton;

    [Header("Estilos visuales")]
    public Color colorConfirm = new Color(0.2f, 0.8f, 0.2f);
    public Color colorCancel = new Color(0.9f, 0.25f, 0.25f);
    public Color colorNeutral = Color.white;

    private Button[] opciones;
    private List<Carta_U> mano;
    private Carta_U nueva;
    private Carta_U anterior;
    private int indice;
    private Action alCompletar;
    private bool dadoEstabaBloqueado;

    void Awake()
    {
        opciones = new[] { storageCard1Button, storageCard2Button, storageCard3Button };
        if (selectionCanvas) selectionCanvas.SetActive(false);
        if (confirmationCanvas) confirmationCanvas.SetActive(false);
        Configurar(cancelButton, "", Cerrar);
        Configurar(noButton, "", Volver);
        Configurar(yesButton, "", Confirmar);
    }

    private static void Configurar(Button boton, string texto, UnityEngine.Events.UnityAction accion)
    {
        if (!boton) return;
        if (!string.IsNullOrEmpty(texto)) Etiqueta(boton, texto);
        boton.onClick.RemoveAllListeners();
        boton.onClick.AddListener(accion);
    }

    public void MostrarPanelReemplazo(List<Carta_U> cartasActuales, Carta_U nuevaCarta, Action onComplete = null)
    {
        if (!selectionCanvas || !confirmationCanvas || nueva != null)
        {
            onComplete?.Invoke();
            return;
        }
        mano = cartasActuales;
        nueva = nuevaCarta;
        alCompletar = onComplete;
        var dado = CartaManager_U.instancia.dadoController;
        if (dado)
        {
            dadoEstabaBloqueado = dado.EstaBloqueado;
            dado.BloquearDado(true);
        }
        Etiqueta(cancelButton, T("Conservar mis 3 cartas", "Manter as minhas 3 cartas", "Keep my 3 cards"));
        Etiqueta(noButton, T("Volver", "Voltar", "Back"));
        Etiqueta(yesButton, T("Sustituir", "Substituir", "Replace"));
        if (infoText)
            infoText.text = string.Format(T("Ya tienes tres cartas.\nNueva carta: <b>{0}</b>\nElige cuál sustituir o conserva tu mano.",
                "Já tens três cartas.\nNova carta: <b>{0}</b>\nEscolhe uma carta para substituir ou mantém a tua mão.",
                "You already have three cards.\nNew card: <b>{0}</b>\nChoose a card to replace or keep your hand."), BonusUI_U.ResumenCarta(nueva));

        for (int i = 0; i < opciones.Length; i++)
        {
            var boton = opciones[i];
            if (!boton) continue;
            boton.gameObject.SetActive(i < mano.Count);
            if (i >= mano.Count) continue;
            boton.interactable = true;
            int posicion = i;
            Configurar(boton, BonusUI_U.ResumenCarta(mano[i]), () => Elegir(posicion));
        }
        Volver();
    }

    private void Elegir(int posicion)
    {
        if (nueva == null || posicion >= mano.Count) return;
        indice = posicion;
        anterior = mano[indice];
        if (notificationText)
            notificationText.text = string.Format(T("¿Sustituir <b>{0}</b> por <b>{1}</b>?",
                "Substituir <b>{0}</b> por <b>{1}</b>?", "Replace <b>{0}</b> with <b>{1}</b>?"),
                BonusUI_U.ResumenCarta(anterior), BonusUI_U.ResumenCarta(nueva));
        selectionCanvas.SetActive(false);
        confirmationCanvas.SetActive(true);
    }

    private void Volver()
    {
        indice = -1;
        anterior = null;
        confirmationCanvas.SetActive(false);
        selectionCanvas.SetActive(true);
    }

    private void Confirmar()
    {
        var gestor = CartaManager_U.instancia;
        if (gestor && nueva != null && ReferenceEquals(gestor.storage, mano) &&
            indice >= 0 && indice < mano.Count && ReferenceEquals(mano[indice], anterior))
            gestor.ReemplazarCartaEnStorage(indice, nueva);
        Cerrar();
    }

    private void Cerrar()
    {
        if (nueva == null) return;
        selectionCanvas.SetActive(false);
        confirmationCanvas.SetActive(false);
        mano = null;
        nueva = anterior = null;
        var dado = CartaManager_U.instancia.dadoController;
        if (dado) dado.BloquearDado(dadoEstabaBloqueado);
        var completar = alCompletar;
        alCompletar = null;
        completar?.Invoke();
    }
}
