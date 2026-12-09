using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Idioma_U;

/// <summary>Señala la decisión pendiente del asiento humano después de un periodo de inactividad.</summary>
public sealed class AyudaDeTurno_U : MonoBehaviour
{
    sealed class Indicacion
    {
        public readonly string texto;
        public readonly Button[] opciones;

        public Indicacion(string texto, params Button[] opciones)
        {
            this.texto = texto;
            this.opciones = opciones ?? System.Array.Empty<Button>();
        }

        public bool Disponible()
        {
            foreach (var b in opciones)
                if (Pulsable(b)) return true;
            return false;
        }
    }

    static readonly Color32 Tinta = new(36, 51, 45, 255), Papel = new(255, 244, 219, 255);
    static readonly Color32 Oro = new(248, 204, 113, 255);
    const float AnchoMano = 78, Margen = 9;

    GameManager_U juego;
    CartaUI_U cartas;
    BonusUI_U inventario;
    ReplacementUI_U reemplazo;
    Indicacion dado, respuestas, beneficio, penalidad, elegirCarta, confirmar, efecto, detalle, cerrar;
    Indicacion pendiente;
    int asiento = -1;
    float espera, desde, visibleDesde, proporcionMano, anchoDisponible;
    Vector2 tamNube;
    Vector2 ultimoRaton;
    GameObject ultimoFoco;

    Canvas lienzo;
    CanvasGroup grupo;
    RectTransform capa, mano, nube, pico, interiorPico, linea, extremoA, extremoB;
    TMP_Text mensaje;
    readonly Vector3[] esquinas = new Vector3[4];

    internal void Iniciar(GameManager_U partida, Sprite talla, Sprite marco, float segundos)
    {
        juego = partida;
        cartas = juego.cartaManager.cartaUI;
        inventario = juego.bonusUI;
        reemplazo = juego.cartaManager.replacementUI;
        espera = Mathf.Max(1, segundos);
        dado = new(juego.CantidadDados == 2
            ? T("Tira los dos dados y avanza su suma.", "Lança os dois dados e avança a soma.", "Roll both dice and move their total.")
            : T("Pulsa el dado para avanzar.", "Carrega no dado para avançar.", "Roll the die to move."), juego.dadoUI.diceButton);
        if (cartas)
        {
            respuestas = new(T("Elige una de las tres respuestas.", "Escolhe uma das três respostas.", "Choose one of the three answers."), cartas.boton1, cartas.boton2, cartas.boton3);
            beneficio = new(T("Elige «Guardar» o «Descartar».", "Escolhe «Guardar» ou «Descartar».", "Choose Keep or Discard."), cartas.btnGuardarBeneficio, cartas.btnDescartarBeneficio);
            penalidad = new(T("Pulsa Aceptar para aplicar la penalidad.", "Carrega em Aceitar para aplicar a penalização.", "Select Accept to apply the penalty."), cartas.btnAceptarPenalidad);
        }
        if (reemplazo)
        {
            elegirCarta = new(T("Elige qué carta sustituir o conserva las tres.", "Escolhe uma carta para substituir ou mantém as três.", "Choose a card to replace or keep all three."),
                reemplazo.storageCard1Button, reemplazo.storageCard2Button, reemplazo.storageCard3Button, reemplazo.cancelButton);
            confirmar = new(T("Confirma el cambio o vuelve a elegir.", "Confirma a troca ou volta a escolher.", "Confirm the swap or go back."), reemplazo.yesButton, reemplazo.noButton);
        }
        if (inventario)
        {
            detalle = new(T("Usa la carta ahora o cierra para seguir.", "Usa a carta agora ou fecha para continuar.", "Play the card now or close it to continue."), inventario.btnUsarCarta, inventario.btnCerrarPanel);
            cerrar = new(T("Cierra la carta para continuar.", "Fecha a carta para continuar.", "Close the card to continue."), inventario.btnCerrarPanel);
        }
        efecto = new(T("Elige una opción para aplicar el efecto.", "Escolhe uma opção para aplicar o efeito.", "Choose an option to apply the effect."), juego.OpcionesDeEfecto);
        CrearVista(talla, marco);
        ultimoRaton = Input.mousePosition;
    }

    static bool Pulsable(Button b) => b && b.isActiveAndEnabled && b.IsInteractable();
    static bool Abierto(GameObject panel) => panel && panel.activeInHierarchy;

    Indicacion DecisionActual()
    {
        if (!juego || juego.PartidaTerminada || juego.AsientoActivo < 0 || juego.AsientoActivo >= juego.NumeroHumanos)
            return null;
        if (reemplazo && Abierto(reemplazo.confirmationCanvas)) return confirmar;
        if (reemplazo && Abierto(reemplazo.selectionCanvas)) return elegirCarta;
        if (inventario && Abierto(inventario.cardExplaining))
            return Pulsable(inventario.btnUsarCarta) ? detalle : cerrar;
        if (efecto.Disponible()) return efecto;
        if (cartas && Abierto(cartas.panel))
        {
            if (cartas.dorso && cartas.dorso.isActiveAndEnabled) return null;
            if (Abierto(cartas.bloqueRespuestas)) return respuestas;
            if (Abierto(cartas.bloqueBeneficio)) return beneficio;
            if (Abierto(cartas.bloquePenalidad)) return penalidad;
            return null;
        }
        return juego.EsperaTiradaDe(juego.PeonActivo) ? dado : null;
    }

    bool HayActividad()
    {
        Vector2 raton = Input.mousePosition;
        var foco = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        bool cambioFoco = foco != ultimoFoco;
        ultimoFoco = foco;
        bool movimiento = (raton - ultimoRaton).sqrMagnitude >= 9f;
        if (movimiento) ultimoRaton = raton;
        return movimiento || cambioFoco || Input.anyKeyDown || Input.GetMouseButton(0) ||
               Input.touchCount > 0 || Input.mouseScrollDelta.sqrMagnitude > 0;
    }

    void ReiniciarEspera()
    {
        desde = Time.unscaledTime;
        if (capa && capa.gameObject.activeSelf) capa.gameObject.SetActive(false);
    }

    void OnApplicationFocus(bool enfocado) => ReiniciarEspera();
    void OnApplicationPause(bool pausa) => ReiniciarEspera();
    void OnDisable() => ReiniciarEspera();
    void OnDestroy() { if (lienzo) Destroy(lienzo.gameObject); }

    void LateUpdate()
    {
        if (!lienzo) return;
        if (juego.PartidaTerminada) { enabled = false; return; }
        var actual = DecisionActual();
        if (actual != null && !actual.Disponible()) actual = null;
        bool actividad = HayActividad();
        if (pendiente != actual || asiento != juego.AsientoActivo || actividad || !Application.isFocused || Time.timeScale <= 0)
        {
            pendiente = actual;
            asiento = juego.AsientoActivo;
            ReiniciarEspera();
        }
        if (pendiente == null || Time.unscaledTime - desde < espera) return;
        if (!capa.gameObject.activeSelf)
        {
            visibleDesde = Time.unscaledTime;
            mensaje.text = pendiente.texto;
            anchoDisponible = 0;
            capa.gameObject.SetActive(true);
        }
        float edad = Time.unscaledTime - visibleDesde;
        grupo.alpha = Mathf.Clamp01(edad / .18f);
        Colocar(edad);
    }

    static RectTransform Rectangulo(string nombre, Transform padre)
    {
        var r = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(padre, false);
        return r;
    }

    static RectTransform Forma(string nombre, Transform padre, Color color, Sprite marco = null)
    {
        var r = Rectangulo(nombre, padre);
        var img = r.gameObject.AddComponent<Image>();
        if (marco) { img.sprite = marco; img.type = Image.Type.Sliced; }
        img.color = color;
        img.raycastTarget = false;
        return r;
    }

    static void Estirar(RectTransform r, float margen = 0)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.one * margen;
        r.offsetMax = -r.offsetMin;
    }

    void CrearVista(Sprite talla, Sprite marco)
    {
        var raiz = Rectangulo("Ayuda de turno", null);
        lienzo = raiz.gameObject.AddComponent<Canvas>();
        lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
        lienzo.sortingOrder = 25;
        capa = Rectangulo("Indicación", raiz);
        Estirar(capa);
        grupo = capa.gameObject.AddComponent<CanvasGroup>();
        grupo.blocksRaycasts = false;
        grupo.interactable = false;

        linea = Forma("Grupo de opciones", capa, Oro);
        var relieve = linea.gameObject.AddComponent<Shadow>();
        relieve.effectColor = new Color(.18f, .13f, .08f, .85f);
        relieve.effectDistance = new Vector2(1.2f, -1.2f);
        extremoA = Forma("Inicio", linea, Oro);
        extremoB = Forma("Fin", linea, Oro);
        nube = Rectangulo("Nube", capa);
        pico = Forma("Punta", nube, Tinta);
        pico.sizeDelta = Vector2.one * 13;
        pico.localRotation = Quaternion.Euler(0, 0, 45);
        Estirar(Forma("Borde", nube, Tinta, marco));
        interiorPico = Forma("Interior de la punta", nube, Papel);
        interiorPico.sizeDelta = Vector2.one * 10;
        interiorPico.localRotation = pico.localRotation;
        var papel = Forma("Papel", nube, Papel, marco);
        Estirar(papel, 1.6f);
        var letras = Rectangulo("Instrucción", papel);
        Estirar(letras);
        letras.offsetMin = new Vector2(11, 4);
        letras.offsetMax = new Vector2(-11, -4);
        mensaje = letras.gameObject.AddComponent<TextMeshProUGUI>();
        mensaje.fontSize = 17;
        mensaje.fontStyle = FontStyles.Bold;
        mensaje.alignment = TextAlignmentOptions.Center;
        mensaje.textWrappingMode = TextWrappingModes.Normal;
        mensaje.color = Tinta;
        mensaje.raycastTarget = false;

        mano = Forma("Mano guía", capa, Color.white);
        var img = mano.GetComponent<Image>();
        img.sprite = talla;
        mano.pivot = talla.pivot / talla.rect.size;
        proporcionMano = talla.rect.height / talla.rect.width;
        var sombra = mano.gameObject.AddComponent<Shadow>();
        sombra.effectColor = new Color(.06f,.09f,.07f,.5f);
        sombra.effectDistance = new Vector2(1,-1.5f);
        capa.gameObject.SetActive(false);
    }

    Rect LimitesOpciones(float escala, out int cantidad, out Vector2 hueco)
    {
        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        cantidad = 0;
        hueco = Vector2.positiveInfinity;
        Rect primera = default;
        foreach (var boton in pendiente.opciones)
        {
            if (!Pulsable(boton)) continue;
            var r = (RectTransform)boton.transform;
            var canvas = boton.targetGraphic ? boton.targetGraphic.canvas : boton.GetComponentInParent<Canvas>();
            canvas = canvas.rootCanvas;
            Camera camara = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            r.GetWorldCorners(esquinas);
            // Los botones del HUD comparten ejes de pantalla. Los vértices 0 y 2 son opuestos.
            Vector2 a = RectTransformUtility.WorldToScreenPoint(camara, esquinas[0]) / escala;
            Vector2 b = RectTransformUtility.WorldToScreenPoint(camara, esquinas[2]) / escala;
            var caja = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            min = Vector2.Min(caja.min, min);
            max = Vector2.Max(caja.max, max);
            // Se señala el hueco entre opciones para que el dedo no sugiera una en particular.
            if (cantidad == 0) primera = caja;
            else if (cantidad == 1)
            {
                if (caja.xMin >= primera.xMax || primera.xMin >= caja.xMax)
                    hueco.x = (Mathf.Max(primera.xMin, caja.xMin) + Mathf.Min(primera.xMax, caja.xMax)) * .5f;
                if (caja.yMin >= primera.yMax || primera.yMin >= caja.yMax)
                    hueco.y = (Mathf.Max(primera.yMin, caja.yMin) + Mathf.Min(primera.yMax, caja.yMax)) * .5f;
            }
            cantidad++;
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    static void Posicionar(RectTransform r, Vector2 posicion)
    {
        r.anchorMin = r.anchorMax = Vector2.zero;
        r.anchoredPosition = posicion;
    }

    static Vector2 Lado(Rect zona, Rect objetivo, Vector2 tam, bool fila)
    {
        float izq = objetivo.xMin - zona.xMin, der = zona.xMax - objetivo.xMax;
        float abajo = objetivo.yMin - zona.yMin, arriba = zona.yMax - objetivo.yMax;
        float horizontal = Mathf.Max(izq, der) - tam.x, vertical = Mathf.Max(abajo, arriba) - tam.y;
        if (fila)
        {
            if (abajo >= tam.y + 46) return Vector2.down;
            if (arriba >= tam.y + 46) return Vector2.up;
        }
        if (horizontal >= AnchoMano + 13 || (horizontal > vertical && horizontal >= 50))
            return izq >= der ? Vector2.left : Vector2.right;
        if (abajo >= tam.y + 58) return Vector2.down;
        return arriba >= abajo ? Vector2.up : Vector2.down;
    }

    void Colocar(float edad)
    {
        Rect segura = Screen.safeArea;
        if (segura.width <= 0 || segura.height <= 0) segura = new Rect(0, 0, Screen.width, Screen.height);
        float escala = Mathf.Clamp(Mathf.Min(segura.width / 390f, segura.height / 600f), .4f, 1.65f);
        lienzo.scaleFactor = escala;
        Rect zona = Rect.MinMaxRect(segura.xMin / escala + Margen, segura.yMin / escala + Margen,
            segura.xMax / escala - Margen, segura.yMax / escala - Margen);
        Rect objetivo = LimitesOpciones(escala, out int cantidad, out Vector2 hueco);
        if (cantidad == 0) { ReiniciarEspera(); return; }

        if (!Mathf.Approximately(anchoDisponible, zona.width))
        {
            anchoDisponible = zona.width;
            tamNube.x = Mathf.Min(222f, zona.width, mensaje.preferredWidth + 27f);
            tamNube.y = Mathf.Max(40, mensaje.GetPreferredValues(pendiente.texto, tamNube.x - 26, Mathf.Infinity).y + 20);
        }
        float ancho = tamNube.x, alto = tamNube.y;
        bool fila = cantidad > 1 && objetivo.width > objetivo.height * 2;
        Vector2 lado = Lado(zona, objetivo, tamNube, fila);
        bool lateral = lado.x != 0;
        Vector2 centroDelBorde = objetivo.center + Vector2.Scale(objetivo.size * .5f, lado);
        Vector2 borde = centroDelBorde;
        if (lateral && !float.IsInfinity(hueco.y)) borde.y = hueco.y;
        if (!lateral && !float.IsInfinity(hueco.x)) borde.x = hueco.x;
        float espacio = lado.x < 0 ? borde.x - zona.xMin : lado.x > 0 ? zona.xMax - borde.x :
            lado.y < 0 ? borde.y - zona.yMin : zona.yMax - borde.y;
        float largo = Mathf.Clamp(espacio - (lateral ? ancho : alto) - 17, 38, AnchoMano);
        Vector2 punta = borde + lado * (7 + 2f * (1 - Mathf.Cos(edad * 4.4f)));
        Posicionar(mano, punta);
        mano.sizeDelta = new Vector2(largo, largo * proporcionMano);
        mano.localScale = new Vector3(lado.x > 0 ? -1 : 1, 1, 1);
        mano.localRotation = Quaternion.Euler(0, 0, -90 * lado.y);

        Vector2 centro = borde + lado * (largo + 13 + (lateral ? ancho : alto) * .5f);
        centro.x = Mathf.Clamp(centro.x, zona.xMin + ancho / 2, zona.xMax - ancho / 2);
        centro.y = Mathf.Clamp(centro.y, zona.yMin + alto / 2, zona.yMax - alto / 2);
        nube.sizeDelta = tamNube;
        Posicionar(nube, centro);
        Vector2 puntaNube = lateral
            ? new Vector2(-lado.x * (ancho / 2 - 2), Mathf.Clamp(punta.y - centro.y, -alto/2 + 12, alto/2 - 12))
            : new Vector2(Mathf.Clamp(punta.x - centro.x, -ancho/2 + 12, ancho/2 - 12), -lado.y * (alto / 2 - 2));
        pico.anchoredPosition = interiorPico.anchoredPosition = puntaNube;

        linea.gameObject.SetActive(cantidad > 1);
        if (cantidad <= 1) return;
        float extension = Mathf.Max(4, (lateral ? objetivo.height : objetivo.width) - 8);
        Posicionar(linea, centroDelBorde + 3 * lado);
        linea.sizeDelta = lateral ? new Vector2(2, extension) : new Vector2(extension, 2);
        Vector2 eje = lateral ? Vector2.up : Vector2.right;
        extremoA.sizeDelta = extremoB.sizeDelta = lateral ? new Vector2(5,2) : new Vector2(2,5);
        extremoA.anchoredPosition = -eje * (extension / 2) - lado * 1.5f;
        extremoB.anchoredPosition = eje * (extension / 2) - lado * 1.5f;
    }
}
