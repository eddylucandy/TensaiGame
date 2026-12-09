// ============================================
// CartaUI_U.cs (Unificado, con modos y reset completo)
// ============================================
using static Idioma_U;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;

public class CartaUI_U : MonoBehaviour
{
    // -------- Modo de la UI (evita que el bot afecte al jugador) --------
    private enum Modo { None, PreguntaHumano, PreguntaBot, Beneficio, Penalidad }
    private Modo modoActual = Modo.None;

    [Header("Botones de respuestas (trivia)")]
    [SerializeField] private GameObject[] botonesRespuesta; // Asigna BotonRespuesta1/2/3

    [Header("Panel base")]
    public GameObject panel;
    public Image panelFondo;
    [Tooltip("Geografía, historia, deportes, artes, beneficio y penalidad")]
    public Sprite[] frentes, dorsos;
    public Image dorso;
    public Image diagramaEfecto;
    public Sprite[] diagramasMovimiento;
    public GameManager_U reglas;
    public TMP_Text puntosEfecto;
    private Coroutine revelado;

    [Header("Vista pregunta")]
    public GameObject bloqueRespuestas;
    public TextMeshProUGUI textoPregunta;
    public TextMeshProUGUI textoRespuesta1;
    public TextMeshProUGUI textoRespuesta2;
    public TextMeshProUGUI textoRespuesta3;
    public Button boton1;
    public Button boton2;
    public Button boton3;

    [SerializeField] TMP_Text ayudaBeneficio, ayudaPenalidad;
    TextMeshProUGUI tituloDorso;

    [Header("Título de la carta")]
    public TextMeshProUGUI textoTitulo;

    [Header("Botones efecto")]
    public GameObject bloquePenalidad;
    public Button btnAceptarPenalidad;
    public GameObject bloqueBeneficio;
    public Button btnDescartarBeneficio;
    public Button btnGuardarBeneficio;

    [Header("Colores y tiempos")]
    public float delayCierreJugador = 1.5f;
    public float delayCierreBot = 1.8f;
    public float delayEfectoAuto = 1.6f;

    [Header("Bot – feedback")]
    public Color colorResalteBot = new Color(1f, 0.92f, 0.3f);

    // ---- estado / callbacks ----
    private Carta_U cartaActual;
    private readonly int[] ordenRespuestas = new int[3];
    private Action<bool> onRespondidaBool;            // preguntas (true=acierta)
    private Action onAceptarPenalidadCB;              // penalidad (Aceptar)
    private Action<bool> onBeneficioDecisionCB;       // beneficio (true=guardar)

    // cache de colores para resetear
    private bool defaultsCacheados = false;
    private Color defaultBtn1, defaultBtn2, defaultBtn3;
    private Color defaultTxt1, defaultTxt2, defaultTxt3;
    // debajo de los caches existentes
    private Color defaultBtnBenefGuardar, defaultBtnBenefDescartar, defaultBtnPenalAceptar;


    // colores de feedback
    private readonly Color colOK  = new(0.58f, 0.89f, 0.63f);
    private readonly Color colBAD = new(1f, 0.58f, 0.57f);
    private readonly Color colCOR = new(1f, 0.9f, 0.2f);

    // =================== Inicio ===================
    void Start()
    {
        if (panel) panel.SetActive(false);

        // clicks de respuestas
        if (boton1) boton1.onClick.AddListener(() => PulsarJugador(1));
        if (boton2) boton2.onClick.AddListener(() => PulsarJugador(2));
        if (boton3) boton3.onClick.AddListener(() => PulsarJugador(3));

        // penalidad
        if (btnAceptarPenalidad) btnAceptarPenalidad.onClick.AddListener(() =>
        {
            if (modoActual != Modo.Penalidad) return;
            var cb = onAceptarPenalidadCB; // guarda y limpia
            Cerrar();
            cb?.Invoke();                  // GameManager avanza turno al recibir esto
        });

        // beneficio
        if (btnDescartarBeneficio) btnDescartarBeneficio.onClick.AddListener(() =>
        {
            if (modoActual != Modo.Beneficio) return;
            var cb = onBeneficioDecisionCB;
            Cerrar();
            cb?.Invoke(false);             // descartar → avanza turno fuera
        });

        if (btnGuardarBeneficio) btnGuardarBeneficio.onClick.AddListener(() =>
        {
            if (modoActual != Modo.Beneficio) return;
            var cb = onBeneficioDecisionCB;
            Cerrar();
            cb?.Invoke(true);              // guardar → avanza turno fuera
        });

        CachearColores();
    }

    // =================== Helpers visuales ===================
    void SetRespuestasVisible(bool visible)
    {
        if (botonesRespuesta == null) return;
        foreach (var go in botonesRespuesta)
            if (go) go.SetActive(visible);
    }

    void CachearColores()
    {
        if (defaultsCacheados) return;
        defaultBtn1 = (boton1 && boton1.targetGraphic) ? boton1.targetGraphic.color : Color.white;
        defaultBtn2 = (boton2 && boton2.targetGraphic) ? boton2.targetGraphic.color : Color.white;
        defaultBtn3 = (boton3 && boton3.targetGraphic) ? boton3.targetGraphic.color : Color.white;
        defaultTxt1 = textoRespuesta1 ? textoRespuesta1.color : Color.white;
        defaultTxt2 = textoRespuesta2 ? textoRespuesta2.color : Color.white;
        defaultTxt3 = textoRespuesta3 ? textoRespuesta3.color : Color.white;
        defaultBtnBenefGuardar   = (btnGuardarBeneficio   && btnGuardarBeneficio.targetGraphic)   ? btnGuardarBeneficio.targetGraphic.color   : Color.white;
        defaultBtnBenefDescartar = (btnDescartarBeneficio && btnDescartarBeneficio.targetGraphic) ? btnDescartarBeneficio.targetGraphic.color : Color.white;
        defaultBtnPenalAceptar   = (btnAceptarPenalidad   && btnAceptarPenalidad.targetGraphic)   ? btnAceptarPenalidad.targetGraphic.color   : Color.white;
        defaultsCacheados = true;
    }

    void ResetVisual()
    {
        if (bloqueRespuestas) bloqueRespuestas.SetActive(false);
        if (bloquePenalidad)  bloquePenalidad.SetActive(false);
        if (bloqueBeneficio)  bloqueBeneficio.SetActive(false);

        CachearColores();
        if (boton1 && boton1.targetGraphic) boton1.targetGraphic.color = defaultBtn1;
        if (boton2 && boton2.targetGraphic) boton2.targetGraphic.color = defaultBtn2;
        if (boton3 && boton3.targetGraphic) boton3.targetGraphic.color = defaultBtn3;
        if (textoRespuesta1) textoRespuesta1.color = defaultTxt1;
        if (textoRespuesta2) textoRespuesta2.color = defaultTxt2;
        if (textoRespuesta3) textoRespuesta3.color = defaultTxt3;

        if (boton1) boton1.interactable = true;
        if (boton2) boton2.interactable = true;
        if (boton3) boton3.interactable = true;

        if (btnGuardarBeneficio)
        {
            btnGuardarBeneficio.interactable = true;
            if (btnGuardarBeneficio.targetGraphic)
                btnGuardarBeneficio.targetGraphic.color = defaultBtnBenefGuardar;
        }
        if (btnDescartarBeneficio)
        {
            btnDescartarBeneficio.interactable = true;
            if (btnDescartarBeneficio.targetGraphic)
                btnDescartarBeneficio.targetGraphic.color = defaultBtnBenefDescartar;
        }
        if (btnAceptarPenalidad)
        {
            btnAceptarPenalidad.interactable = true;
            if (btnAceptarPenalidad.targetGraphic)
                btnAceptarPenalidad.targetGraphic.color = defaultBtnPenalAceptar;
        }

        SetRespuestasVisible(false);
    }

    void Abrir()
    {
        if (panel) panel.SetActive(true);
        if (dorso && dorso.sprite) revelado = StartCoroutine(Revelar());
    }

    IEnumerator Revelar()
    {
        dorso.gameObject.SetActive(true);
        yield return new WaitForSeconds(.30f);
        dorso.gameObject.SetActive(false);
        revelado = null;
    }

    void Cerrar()
    {
        if (revelado != null) { StopCoroutine(revelado); revelado = null; }
        if (dorso) dorso.gameObject.SetActive(false);
        if (diagramaEfecto) diagramaEfecto.gameObject.SetActive(false);
        if (puntosEfecto) puntosEfecto.gameObject.SetActive(false);
        // reset completo para no contaminar turnos siguientes
        modoActual = Modo.None;
        cartaActual = null;
        onRespondidaBool = null;
        onAceptarPenalidadCB = null;
        onBeneficioDecisionCB = null;

        ResetVisual();
        if (panel) panel.SetActive(false);
    }

    // =================== Preguntas (jugador) ===================
    public void MostrarCartaJugador(Carta_U carta, Tile_U.Categoria categoria, Action<bool> callback)
    {
        Cerrar(); // asegura estado limpio
        modoActual = Modo.PreguntaHumano;

        cartaActual = carta;
        onRespondidaBool = callback;

        PrepararPregunta(carta, categoria);

        Abrir();
    }

    void PrepararPregunta(Carta_U carta, Tile_U.Categoria categoria)
    {
        var respuestas = new[] { carta.respuesta1, carta.respuesta2, carta.respuesta3 };
        for (int i = 0; i < ordenRespuestas.Length; i++)
            ordenRespuestas[i] = i + 1;

        for (int i = ordenRespuestas.Length - 1; i > 0; i--)
        {
            int otro = UnityEngine.Random.Range(0, i + 1);
            (ordenRespuestas[i], ordenRespuestas[otro]) = (ordenRespuestas[otro], ordenRespuestas[i]);
        }

        int indiceArte = categoria switch {
            Tile_U.Categoria.Geografia => 0, Tile_U.Categoria.Historia => 1,
            Tile_U.Categoria.Deportes => 2, Tile_U.Categoria.Artes => 3, _ => -1
        };
        AplicarTema(Tile_U.NombreCategoria(categoria), carta.pregunta, Tile_U.ColorCategoria(categoria), indiceArte);
        if (bloqueRespuestas) bloqueRespuestas.SetActive(true);
        if (textoRespuesta1) textoRespuesta1.text = respuestas[ordenRespuestas[0] - 1];
        if (textoRespuesta2) textoRespuesta2.text = respuestas[ordenRespuestas[1] - 1];
        if (textoRespuesta3) textoRespuesta3.text = respuestas[ordenRespuestas[2] - 1];
        SetRespuestasVisible(true);
    }

    int PosicionVisibleRespuesta(int respuesta) => Array.IndexOf(ordenRespuestas, respuesta) + 1;

    void AplicarTema(string titulo, string descripcion, Color color, int indice = -1)
    {
        if (modoActual == Modo.Beneficio) indice = 4;
        if (modoActual == Modo.Penalidad) indice = 5;
        Sprite frente = indice >= 0 && indice < (frentes?.Length ?? 0) ? frentes[indice] : null;
        if (panelFondo) { panelFondo.sprite = frente; panelFondo.color = frente ? Color.white : color; }
        if (dorso)
        {
            dorso.sprite = indice >= 0 && indice < (dorsos?.Length ?? 0) ? dorsos[indice] : null;
            if (dorso.sprite)
            {
                if (!tituloDorso) CrearTituloDorso();
                tituloDorso.text = titulo;
            }
        }
        if (textoTitulo) textoTitulo.text = titulo;
        if (textoPregunta) textoPregunta.text = descripcion;
    }

    void CrearTituloDorso()
    {
        // La cartela ilustrada tiene texto impreso. Conserva su borde y sus adornos.
        var placa = new GameObject("Cartela traducida", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        var rect = placa.rectTransform;
        rect.SetParent(dorso.rectTransform, false);
        rect.anchorMin = new Vector2(.18f, .453f);
        rect.anchorMax = new Vector2(.82f, .547f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        placa.color = new Color32(244, 234, 211, 255);
        placa.raycastTarget = false;

        tituloDorso = new GameObject("Título", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        var texto = tituloDorso.rectTransform;
        texto.SetParent(rect, false);
        texto.anchorMin = Vector2.zero;
        texto.anchorMax = Vector2.one;
        texto.offsetMin = new Vector2(3, 0);
        texto.offsetMax = new Vector2(-3, 0);
        if (textoTitulo) tituloDorso.font = textoTitulo.font;
        tituloDorso.color = new Color32(33, 51, 46, 255);
        tituloDorso.alignment = TextAlignmentOptions.Center;
        tituloDorso.fontStyle = FontStyles.Bold;
        tituloDorso.enableAutoSizing = true;
        tituloDorso.fontSizeMin = 16;
        tituloDorso.fontSizeMax = 52;
        tituloDorso.textWrappingMode = TextWrappingModes.NoWrap;
        tituloDorso.raycastTarget = false;
    }

    void LocalizarEspecial()
    {
        Etiqueta(btnGuardarBeneficio, Guardar);
        Etiqueta(btnDescartarBeneficio, T("Descartar", "Descartar", "Discard"));
        Etiqueta(btnAceptarPenalidad, T("Aceptar", "Aceitar", "Accept"));
        if (ayudaBeneficio) ayudaBeneficio.text = T("Guárdala para usarla al inicio de un turno.",
            "Guarda a carta para usá-la no início de um turno.", "Keep this card to use at the start of a turn.");
        if (ayudaPenalidad) ayudaPenalidad.text = T("El efecto se aplica al aceptar la carta.",
            "O efeito é aplicado ao aceitares a carta.", "The effect applies when you accept the card.");
    }

    void MostrarEfecto(string accion)
    {
        int i = accion switch { "Avanza1" => 0, "Avanza2" => 1, "Retrocede1" => 2, "Retrocede2" => 3, _ => -1 };
        if (diagramaEfecto)
        {
            diagramaEfecto.sprite = i >= 0 && i < (diagramasMovimiento?.Length ?? 0) ? diagramasMovimiento[i] : null;
            diagramaEfecto.gameObject.SetActive(diagramaEfecto.sprite != null);
        }
        if (puntosEfecto && reglas)
        {
            int puntos = modoActual == Modo.Beneficio ? reglas.PuntosBeneficio : -reglas.PuntosPenalidad;
            puntosEfecto.text = $"{puntos:+0;-0;0} {T("puntos", "pontos", "points")}";
            puntosEfecto.gameObject.SetActive(true);
        }
    }

    void PulsarJugador(int seleccion)
    {
        if (modoActual != Modo.PreguntaHumano || cartaActual == null) return;

        if (boton1) boton1.interactable = false;
        if (boton2) boton2.interactable = false;
        if (boton3) boton3.interactable = false;

        int posicionCorrecta = PosicionVisibleRespuesta(cartaActual.respuestaCorrecta);
        bool correcta = seleccion == posicionCorrecta;
        PintarSeleccion(seleccion, correcta);
        if (!correcta) PintarCorrecta(posicionCorrecta);

        StartCoroutine(CerrarTras(delayCierreJugador, correcta));
    }

    IEnumerator CerrarTras(float s, bool resultado)
    {
        yield return new WaitForSeconds(s);
        var cb = onRespondidaBool;
        Cerrar();                // limpia y cierra
        cb?.Invoke(resultado);   // GameManager decide retroceder y pasar turno
    }

    // =================== Preguntas (bot – visual) ===================
    public void MostrarCartaBot(Carta_U carta, Tile_U.Categoria categoria, int seleccion, bool esCorrecta, Action alCerrar)
    {
        Cerrar();
        modoActual = Modo.PreguntaBot;

        cartaActual = carta;

        PrepararPregunta(carta, categoria);

        // desactivar inputs para que el jugador no pueda tocar
        if (boton1) boton1.interactable = false;
        if (boton2) boton2.interactable = false;
        if (boton3) boton3.interactable = false;

        // pintar resultado del bot
        PintarSeleccion(PosicionVisibleRespuesta(seleccion), esCorrecta);
        if (!esCorrecta) PintarCorrecta(PosicionVisibleRespuesta(carta.respuestaCorrecta));

        Abrir();

        StartCoroutine(CerrarBotTras(delayCierreBot, alCerrar));
    }

    IEnumerator CerrarBotTras(float s, Action alCerrar)
    {
        yield return new WaitForSeconds(s);
        Cerrar();
        alCerrar?.Invoke();
    }

    // =================== Beneficios / Penalidades ===================
    public void MostrarBeneficio(string titulo, string descripcion, Action<bool> onDecision, string accion = null)
    {
        Cerrar();
        modoActual = Modo.Beneficio;

        AplicarTema(string.IsNullOrEmpty(titulo) ? Beneficio : titulo, descripcion, Tile_U.ColorEspecial);
        LocalizarEspecial();
        MostrarEfecto(accion);

        if (bloqueBeneficio)   bloqueBeneficio.SetActive(true);
        Abrir();
        onBeneficioDecisionCB = onDecision;
    }

    public void MostrarPenalidad(string titulo, string descripcion, Action onAceptar, string accion = null)
    {
        Cerrar();
        modoActual = Modo.Penalidad;

        AplicarTema(string.IsNullOrEmpty(titulo) ? Penalidad : titulo, descripcion, Tile_U.ColorEspecial);
        LocalizarEspecial();
        MostrarEfecto(accion);

        if (bloquePenalidad)   bloquePenalidad.SetActive(true);
        Abrir();
        onAceptarPenalidadCB = onAceptar;
    }

    // ---- versiones “auto” para BOT ----
    public void MostrarBeneficioBotAutoUsar(Carta_U carta, float delaySeg, Action onCerrado)
    {
        Cerrar();
        modoActual = Modo.Beneficio;

        AplicarTema(Beneficio, carta?.pregunta, Tile_U.ColorEspecial);
        LocalizarEspecial();
        MostrarEfecto(carta?.accion);

        if (bloqueBeneficio)   bloqueBeneficio.SetActive(true);

        Etiqueta(btnGuardarBeneficio, Usar);
        if (ayudaBeneficio) ayudaBeneficio.text = T("El bot usa la carta ahora.",
            "O bot usa a carta agora.", "The bot plays the card now.");
        if (btnGuardarBeneficio)   { btnGuardarBeneficio.interactable = false;   if (btnGuardarBeneficio.targetGraphic)   btnGuardarBeneficio.targetGraphic.color = colorResalteBot; }
        if (btnDescartarBeneficio) { btnDescartarBeneficio.interactable = false; }

        Abrir();
        StartCoroutine(AutoCerrar(delaySeg, onCerrado));
    }

    public void MostrarPenalidadBotAutoAceptar(Carta_U carta, float delaySeg, Action onCerrado)
    {
        Cerrar();
        modoActual = Modo.Penalidad;

        AplicarTema(Penalidad, carta?.pregunta, Tile_U.ColorEspecial);
        LocalizarEspecial();
        MostrarEfecto(carta?.accion);

        if (bloquePenalidad)   bloquePenalidad.SetActive(true);

        if (btnAceptarPenalidad) { btnAceptarPenalidad.interactable = false; if (btnAceptarPenalidad.targetGraphic) btnAceptarPenalidad.targetGraphic.color = colorResalteBot; }

        Abrir();
        StartCoroutine(AutoCerrar(delaySeg, onCerrado));
    }

    IEnumerator AutoCerrar(float s, Action onCerrado)
    {
        yield return new WaitForSeconds(s);
        Cerrar();
        onCerrado?.Invoke(); // GameManager avanza turno al recibir este callback
    }

    // =================== utilidades de feedback ===================
    void PintarSeleccion(int idx, bool ok)
    {
        Button b = idx == 1 ? boton1 : (idx == 2 ? boton2 : boton3);
        var c = ok ? colOK : colBAD;
        if (b && b.targetGraphic) b.targetGraphic.color = c;
    }

    void PintarCorrecta(int idx)
    {
        Button b = idx == 1 ? boton1 : (idx == 2 ? boton2 : boton3);
        if (b && b.targetGraphic) b.targetGraphic.color = colCOR;
    }
}
