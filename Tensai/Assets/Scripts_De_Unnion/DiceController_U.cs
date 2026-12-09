using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;
using System;

/// <summary>
/// Controlador unificado del dado para jugador y bots.
/// Gestiona la animación de tirada, el resultado aleatorio, 
/// el movimiento del jugador y la tirada visual de los bots.
/// Compatible con sistemas de bloqueo externos (como CartaManager_U).
/// </summary>
public class DiceController_U : MonoBehaviour
{
    // ============================================
    // SECCIÓN 1: ELEMENTOS DE LA INTERFAZ
    // ============================================

    [Header("UI Jugador")]
    [Tooltip("Texto que muestra el número del dado durante y después de la tirada.")]
    public TextMeshProUGUI diceText;

    [Tooltip("Botón que el jugador presiona para tirar el dado.")]
    public Button diceButton;

    [Header("Referencia del jugador (para movimiento automático opcional)")]
    public MovePlayer_U player;

    // ============================================
    // SECCIÓN 2: CONFIGURACIÓN DEL DADO
    // ============================================

    [Header("Parámetros de tirada")]
    [Tooltip("Valor mínimo del dado.")]
    public int minNumber = 1;

    [Tooltip("Valor máximo del dado.")]
    public int maxNumber = 6;

    [SerializeField] LanzamientoDados_U lanzamiento;

    [Tooltip("Duración de la animación de tirada (jugador y bot)")]
    public float rollDuration = 1f;

    [Tooltip("Intervalo entre cambios de número (más pequeño = animación más rápida)")]
    public float interval = 0.05f;

    // ============================================
    // SECCIÓN 3: CONFIGURACIÓN VISUAL DEL BOT
    // ============================================

    [Header("Visual del dado del bot")]
    [Min(12)] public float botDiceFontSize = 28f;

    // ============================================
    // SECCIÓN 4: VARIABLES DE ESTADO
    // ============================================

    private bool isRolling = false;
    private bool dadoBloqueado = false;

    /// <summary>
    /// Evento disparado cuando el dado termina de girar (devuelve el número final).
    /// </summary>
    public Action<int> OnRolled;
    public Action OnRollStarted;
    public bool EstaBloqueado => dadoBloqueado || isRolling;
    internal Func<int[]> PrepararCaras;
    TextMeshProUGUI indicadorBot;

    // ============================================
    // SECCIÓN 5: INICIALIZACIÓN
    // ============================================

    void Start()
    {
        if (diceButton != null)
            diceButton.onClick.AddListener(RollDice);
    }

    internal void MostrarAccionDeTirar(int cantidad)
    {
        Idioma_U.Etiqueta(diceButton, cantidad == 1
            ? Idioma_U.T("Tirar dado", "Lançar o dado", "Roll die")
            : Idioma_U.T("Tirar dados", "Lançar os dados", "Roll dice"));
    }

    internal void MostrarAvanceLimitado()
    {
        Idioma_U.Etiqueta(diceButton, Idioma_U.T("Avance limitado", "Avanço limitado", "Limited move"));
        if (diceText) diceText.text = "1";
    }

    internal int[] GenerarCaras(int cantidad, int caraElegida = 0)
    {
        int minimo = Mathf.Clamp(minNumber, 1, 6);
        int maximo = Mathf.Clamp(maxNumber, minimo, 6);
        var caras = new int[cantidad];
        for (int i = 0; i < caras.Length; i++)
            caras[i] = i == 0 && caraElegida > 0 ? caraElegida : UnityEngine.Random.Range(minimo, maximo + 1);
        return caras;
    }

    void RollDice()
    {
        if (!EstaBloqueado) StartCoroutine(RollDiceCoroutineUI());
    }

    IEnumerator RollDiceCoroutineUI()
    {
        isRolling = true;
        if (diceButton) diceButton.interactable = false;
        OnRollStarted?.Invoke();
        int[] caras = PrepararCaras?.Invoke() ?? GenerarCaras(1);
        yield return Presentar(caras);
        int total = Suma(caras);
        // El gestor de turnos bloquea la siguiente tirada en el callback.
        isRolling = false;
        OnRolled?.Invoke(total);
        if (player) yield return StartCoroutine(player.JumpMultipleTimes(total));
    }

    public IEnumerator RollForBot(Transform anchor, float preDelay, float postDelay, Action<int> onRolled)
    {
        if (!anchor || isRolling) yield break;
        isRolling = true;
        try
        {
            if (preDelay > 0f) yield return new WaitForSeconds(preDelay);
            Canvas canvas = diceText ? diceText.canvas : GetComponentInParent<Canvas>();
            if (canvas) indicadorBot = CrearIndicadorBot(anchor, canvas.rootCanvas);
            int[] caras = PrepararCaras?.Invoke() ?? GenerarCaras(1);
            yield return Presentar(caras);
            if (postDelay > 0f) yield return new WaitForSeconds(postDelay);
            onRolled?.Invoke(Suma(caras));
        }
        finally
        {
            QuitarIndicadorBot();
            isRolling = false;
        }
    }

    static int Suma(int[] caras)
    {
        int total = 0;
        foreach (int cara in caras) total += cara;
        return total;
    }

    void MostrarNumero(string valor)
    {
        if (diceText) diceText.text = valor;
        if (indicadorBot) indicadorBot.text = valor;
    }

    IEnumerator Presentar(int[] caras)
    {
        float duracion = Mathf.Max(0, rollDuration);
        float siguiente = 0f;
        bool leido = false;
        int total = Suma(caras);
        if (lanzamiento) lanzamiento.Lanzar(caras);
        try
        {
            for (float tiempo = 0f; tiempo < duracion; tiempo += Time.deltaTime)
            {
                float progreso = tiempo / duracion;
                if (lanzamiento) lanzamiento.Animar(progreso);
                if (progreso < LanzamientoDados_U.FinDelRebote && tiempo >= siguiente)
                {
                    siguiente = tiempo + Mathf.Max(.025f, interval);
                    int visible = lanzamiento ? lanzamiento.SumaVisible() : 0;
                    MostrarNumero(visible > 0 ? visible.ToString() : "…");
                }
                if (!leido && progreso >= LanzamientoDados_U.FinDelRebote)
                {
                    MostrarResultado(caras, total);
                    leido = true;
                }
                yield return null;
            }
            if (!leido) MostrarResultado(caras, total);
        }
        finally
        {
            if (lanzamiento) lanzamiento.Recoger();
        }
    }

    void MostrarResultado(int[] caras, int total)
    {
        MostrarNumero(total.ToString());
        if (caras.Length > 1) Idioma_U.Etiqueta(diceButton, string.Join(" + ", caras) + " =");
    }

    void QuitarIndicadorBot()
    {
        if (indicadorBot) Destroy(indicadorBot.transform.parent.gameObject);
        indicadorBot = null;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        if (lanzamiento) lanzamiento.Recoger();
        QuitarIndicadorBot();
        isRolling = false;
    }

    private TextMeshProUGUI CrearIndicadorBot(Transform ficha, Canvas canvas)
    {
        var fondo = new GameObject("Dado del bot", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        var rect = fondo.rectTransform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.sizeDelta = Vector2.one * (botDiceFontSize + 16);
        fondo.color = new Color32(27, 43, 41, 247);
        fondo.raycastTarget = false;

        var texto = new GameObject("Resultado", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        texto.rectTransform.SetParent(rect, false);
        texto.rectTransform.anchorMin = Vector2.zero;
        texto.rectTransform.anchorMax = Vector2.one;
        texto.rectTransform.offsetMin = texto.rectTransform.offsetMax = Vector2.zero;
        if (diceText) texto.font = diceText.font;
        texto.text = "–";
        texto.fontSize = botDiceFontSize;
        texto.fontStyle = FontStyles.Bold;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = new Color32(255, 244, 219, 255);
        texto.raycastTarget = false;

        fondo.gameObject.AddComponent<IndicadorDadoBot_U>().Configurar(ficha, canvas);
        return texto;
    }

    // ============================================
    // SECCIÓN 8: BLOQUEO DEL DADO
    // ============================================

    /// <summary>
    /// Bloquea o desbloquea el dado para prevenir tiradas.
    /// </summary>
    public void BloquearDado(bool bloquear)
    {
        dadoBloqueado = bloquear;
        if (diceButton != null)
            diceButton.interactable = !EstaBloqueado;
    }
}

[DefaultExecutionOrder(100)]
internal sealed class IndicadorDadoBot_U : MonoBehaviour
{
    private Transform ficha;
    private Canvas canvas;
    private CameraSwitcher_U vistas;
    private Camera camaraPrincipal;
    private Vector3 cimaLocal;
    private CanvasGroup visibilidad;

    public void Configurar(Transform objetivo, Canvas lienzo)
    {
        visibilidad = gameObject.AddComponent<CanvasGroup>();
        visibilidad.blocksRaycasts = false;
        ficha = objetivo;
        canvas = lienzo;
        vistas = canvas.GetComponent<CameraSwitcher_U>();
        camaraPrincipal = Camera.main;

        var mallas = ficha.GetComponentsInChildren<MeshRenderer>();
        if (mallas.Length == 0) return;
        Bounds limites = mallas[0].bounds;
        foreach (var malla in mallas)
            limites.Encapsulate(malla.bounds);
        cimaLocal = ficha.InverseTransformPoint(new Vector3(limites.center.x, limites.max.y, limites.center.z));
    }

    private void LateUpdate()
    {
        if (!ficha)
        {
            Destroy(gameObject);
            return;
        }
        var camara = vistas ? vistas.CamaraEnPantalla : camaraPrincipal;
        if (!camara) return;

        Vector3 proyectada = camara.WorldToScreenPoint(ficha.TransformPoint(cimaLocal));
        bool fuera = proyectada.z <= camara.nearClipPlane || !camara.pixelRect.Contains(proyectada);
        visibilidad.alpha = vistas && vistas.MostrandoTirada && fuera ? 0f : 1f;
        if (proyectada.z <= camara.nearClipPlane)
            proyectada = camara.WorldToScreenPoint(ficha.position);
        if (proyectada.z <= camara.nearClipPlane)
            proyectada = camara.pixelRect.center;

        var lienzo = (RectTransform)canvas.transform;
        var rect = (RectTransform)transform;
        Camera camaraUI = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(lienzo, proyectada, camaraUI, out var punto))
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(lienzo, Screen.safeArea.min, camaraUI, out var minimo);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(lienzo, Screen.safeArea.max, camaraUI, out var maximo);
        Vector2 margen = rect.rect.size * .5f + Vector2.one * 6;
        punto.y += margen.y;
        punto.x = Mathf.Clamp(punto.x, minimo.x + margen.x, maximo.x - margen.x);
        punto.y = Mathf.Clamp(punto.y, minimo.y + margen.y, maximo.y - margen.y);
        rect.anchoredPosition = punto - lienzo.rect.center;
    }
}
