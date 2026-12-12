// ============================================
// GameManager.cs (Unificado y Corregido)
// ============================================
// Control principal del flujo del juego por turnos.
// Gestiona:
// - Jugador y bots (IA básica con dificultad ajustable)
// - Tiradas de dado (manual o automática)
// - Resolución de casillas: Pregunta, Beneficio, Penalidad, Neutral
// - Inventario de cartas (beneficios) con límite y efectos.
// ============================================

using static Idioma;
using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public partial class GameManager : MonoBehaviour
{
    // ============================================
    // SECCIÓN 1: CONFIGURACIÓN GENERAL
    // ============================================
    public BonusUI bonusUI;

    public enum DificultadBot { Facil, Medio, Dificil }

    [Header("Referencias Principales")]
    public CartaManager cartaManager;
    public DiceController dadoUI;
    public ThirdPersonCameraHybrid thirdPersonCam;

    [Header("Jugador y Bots")]
    public MovePlayer jugador;
    public Tile[] recorrido;
    public TMP_Text textoTurno;
    public TMP_Text textoResultado;
    public int PuntosBeneficio => puntosBeneficio;
    public int PuntosPenalidad => puntosPenalidad;
    public UnityEngine.UI.Image retratoTurno;
    public Sprite[] retratos;
    [Range(0, 3)] public int numeroBots = 0;
    public GameObject[] prefabsBots;
    public DificultadBot dificultadBots = DificultadBot.Medio;

    [Header("Cámara")]
    public float camTravelSpeed = 10f;
    public bool allowOrbitDuringBot = true;

    [Header("Delays de Bots")]
    public float botPreRollDelay = 0.6f;
    public float botPostRollDelay = 0.35f;

    public int maxInventario => 3;

    [Header("Distribución en Casilla")]
    public float tileSeparationRadius = 0.35f;

    [Header("Puntuación")]
    [SerializeField, Min(0)] private int puntosAcierto = 10;
    [SerializeField, Min(0)] private int puntosError = 10;
    [SerializeField, Min(0)] private int puntosBeneficio = 5;
    [SerializeField, Min(0)] private int puntosPenalidad = 5;
    [SerializeField] private TMP_Text textoPuntuacion;

    // ============================================
    // SECCIÓN 2: VARIABLES DE JUEGO
    // ============================================

    private readonly List<MovePlayer> turnOrder = new();
    private int turnoIndex = 0;
    private bool turnoEnCurso = false;

    private readonly Dictionary<MovePlayer, int> turnosSaltados = new();
    private readonly HashSet<MovePlayer> repetirTirada = new();
    private readonly Dictionary<MovePlayer, List<Carta>> inventario = new();
    private readonly Dictionary<MovePlayer, int> puntuaciones = new();

    private int[] fichasPorAsiento;
    private bool esperandoTirada;

    [SerializeField, Min(1)] private float segundosParaTurnoAutomatico = 30f;
    private float inactividad;
    private bool turnoAutomatico;
    private Button[] botonesPregunta;
    public int CantidadDados { get; private set; } = 1;
    public int NumeroHumanos { get; private set; }
    public MovePlayer Ganador { get; private set; }
    public bool PartidaTerminada => Ganador != null;
    static string ClavePartidas => PerfilLocal.ClavePartidas;
    public static int PartidasCompletadas => PlayerPrefs.GetInt(ClavePartidas, 0);
    public int AsientoActivo => turnOrder.Count == 0 ? -1 : turnoIndex;
    public MovePlayer PeonActivo => AsientoActivo < 0 ? null : turnOrder[turnoIndex];
    public IReadOnlyList<MovePlayer> Peones => turnOrder;
    public int PuntosDe(MovePlayer peon) => peon && puntuaciones.TryGetValue(peon, out int puntos) ? puntos : 0;
    public bool EsperaTiradaDe(MovePlayer peon) =>
        !PartidaTerminada && esperandoTirada && turnoIndex < NumeroHumanos && PeonActivo == peon;

    void Awake()
    {
        if (dadoUI) dadoUI.BloquearDado(true);
    }

    internal void LocalizarHudInicial()
    {
        if (dadoUI) dadoUI.ReiniciarVisor(CantidadDados);
        if (textoTurno) textoTurno.text = T("Tu turno", "O teu turno", "Your turn");
        if (textoPuntuacion) textoPuntuacion.text = $"{Puntos}  0";
    }

    public bool IniciarPartida(int humanos, int[] seleccion, int cantidadDados = 1)
    {
        if (cantidadDados < 1 || cantidadDados > 2 || turnOrder.Count != 0 || humanos < 1 || humanos > 4 || seleccion == null || seleccion.Length != 4)
            return false;
        var elegidas = new HashSet<int>(seleccion);
        if (!elegidas.SetEquals(new[] { 0, 1, 2, 3 })) return false;
        if (!jugador || !dadoUI || !cartaManager || prefabsBots == null || prefabsBots.Length < 3)
            return false;
        for (int i = 0; i < 3; i++)
            if (!prefabsBots[i] || !prefabsBots[i].GetComponent<MovePlayer>()) return false;

        // La miniatura del Pensador ya vive en la escena. Las otras tres se crean una sola vez.
        var piezas = new MovePlayer[4];
        piezas[0] = jugador;
        for (int i = 1; i < piezas.Length; i++)
        {
            GameObject copia = Instantiate(prefabsBots[i - 1]);
            copia.name = prefabsBots[i - 1].name;
            piezas[i] = copia.GetComponent<MovePlayer>();
        }

        var cartaUI = cartaManager.cartaUI;
        if (cartaUI) botonesPregunta = new[] { cartaUI.boton1, cartaUI.boton2, cartaUI.boton3 };

        NumeroHumanos = humanos;
        CantidadDados = cantidadDados;
        dadoUI.ReiniciarVisor(CantidadDados);
        dadoUI.PrepararCaras = PrepararCarasDelTurno;
        numeroBots = 4 - humanos;
        fichasPorAsiento = (int[])seleccion.Clone();
        foreach (int id in fichasPorAsiento)
        {
            var peon = piezas[id];
            peon.dado = dadoUI;
            peon.ConfigurarRecorrido(recorrido, this);
            turnOrder.Add(peon);
            inventario.Add(peon, new List<Carta>(maxInventario));
            puntuaciones.Add(peon, 0);
        }

        jugador = turnOrder[0];
        cartaManager.dadoController = dadoUI;
        cartaManager.maxStorage = maxInventario;
        dadoUI.OnRollStarted = DeshabilitarUsoDeCartas;
        dadoUI.OnRolled = null;
        dadoUI.BloquearDado(true);
        if (thirdPersonCam) thirdPersonCam.SetTarget(jugador.transform, smooth: false);
        ArrangeAllTiles(animar: false);
        StartCoroutine(LoopTurnos());
        return true;
    }

    // ============================================
    // SECCIÓN 4: BUCLE DE TURNOS PRINCIPAL
    // ============================================
    IEnumerator LoopTurnos()
    {
        while (!PartidaTerminada)
        {
            if (turnoEnCurso) { yield return null; continue; }

            var actual = PeonActivo;
            bool esHumano = turnoIndex < NumeroHumanos;

            // Si el jugador debe saltar turno
            if (turnosSaltados.TryGetValue(actual, out int restan) && restan > 0)
            {
                turnosSaltados[actual] = restan - 1;
                Debug.Log($"⏭️ {Nombre(actual)} salta turno. Restan: {turnosSaltados[actual]}");
                AvanzarTurno();
                continue;
            }

            cartaManager.VincularInventario(actual, inventario[actual], esHumano);
            if (textoTurno) textoTurno.text = NombreDeAsiento(turnoIndex) + " · " + Nombre(actual);
            if (textoPuntuacion) textoPuntuacion.text = $"{Puntos}  {PuntosDe(actual)}";
            int ficha = fichasPorAsiento[turnoIndex];
            if (retratoTurno && retratos != null && ficha < retratos.Length)
                retratoTurno.sprite = retratos[ficha];

            // Movimiento de cámara al jugador activo
            if (thirdPersonCam != null)
            {
                thirdPersonCam.SetUserControl(false);
                yield return StartCoroutine(thirdPersonCam.FocusTo(actual.transform, camTravelSpeed, true));
                bool enableUser = esHumano || allowOrbitDuringBot;
                thirdPersonCam.SetUserControl(enableUser);
            }

            if (PartidaTerminada) yield break;
            turnoEnCurso = true;

            // Turno del jugador humano
            if (esHumano)
            {
                if (bonusUI != null) bonusUI.SetUsoHabilitado(true);
                esperandoTirada = true;
                dadoUI.OnRolled = OnJugadorTiroDado;
                dadoUI.BloquearDado(false);
                Debug.Log("🎲 Turno del JUGADOR. Lanza el dado.");
            }
            else // Turno del bot
            {
                if (bonusUI != null) bonusUI.SetUsoHabilitado(false);
                dadoUI.OnRolled = null;
                dadoUI.BloquearDado(true);
                StartCoroutine(TurnoBot(actual));
            }

            yield return null;
        }
    }

    string NombreDeAsiento(int asiento) => asiento < NumeroHumanos ? Jugador(asiento + 1) : $"Bot{asiento - NumeroHumanos + 1}";

    void LateUpdate()
    {
        if (!Application.isFocused || Time.timeScale <= 0)
        {
            inactividad = 0;
            return;
        }

        bool huboEntrada = Input.anyKey || Input.touchCount > 0 || Input.mouseScrollDelta.sqrMagnitude > 0;
        ActualizarTurnoAutomatico(Time.unscaledDeltaTime, huboEntrada);
    }

    void OnApplicationFocus(bool enfocado) => inactividad = 0;
    void OnApplicationPause(bool pausa) => inactividad = 0;

    private void ActualizarTurnoAutomatico(float delta, bool huboEntrada)
    {
        if (!turnoEnCurso || PartidaTerminada || AsientoActivo < 0 || turnoIndex >= NumeroHumanos)
            return;

        var opcion = DecisionDelTurno(turnoAutomatico);
        if (!turnoAutomatico)
        {
            if (!opcion || huboEntrada)
            {
                inactividad = 0;
                return;
            }

            inactividad += delta;
            if (inactividad < segundosParaTurnoAutomatico) return;

            turnoAutomatico = true;
            if (textoResultado) textoResultado.text = T("Turno automático", "Turno automático", "Automatic turn");
            opcion = DecisionDelTurno(true);
        }

        if (opcion) opcion.onClick.Invoke();
    }

    private Button DecisionDelTurno(bool alAzar)
    {
        var reemplazo = cartaManager.replacementUI;
        if (reemplazo)
        {
            if (Abierto(reemplazo.confirmationCanvas)) return Disponible(reemplazo.noButton);
            if (Abierto(reemplazo.selectionCanvas)) return Disponible(reemplazo.cancelButton);
        }

        if (Abierto(panelEleccionEspecial)) return ElegirBoton(opcionesEspeciales, alAzar);

        var cartas = cartaManager.cartaUI;
        if (cartas && Abierto(cartas.panel))
        {
            if (cartas.dorso && cartas.dorso.isActiveAndEnabled) return null;
            if (Abierto(cartas.bloqueRespuestas)) return ElegirBoton(botonesPregunta, alAzar);
            if (Abierto(cartas.bloqueBeneficio))
            {
                bool hayEspacio = inventario[PeonActivo].Count < maxInventario;
                return Disponible(hayEspacio ? cartas.btnGuardarBeneficio : cartas.btnDescartarBeneficio);
            }
            if (Abierto(cartas.bloquePenalidad)) return Disponible(cartas.btnAceptarPenalidad);
            return null;
        }

        if (bonusUI && Abierto(bonusUI.cardExplaining)) return Disponible(bonusUI.btnCerrarPanel);
        return EsperaTiradaDe(PeonActivo) && !dadoUI.EstaBloqueado ? Disponible(dadoUI.diceButton) : null;
    }

    private static bool Abierto(GameObject panel) => panel && panel.activeInHierarchy;

    private static Button Disponible(Button boton) =>
        boton && boton.isActiveAndEnabled && boton.IsInteractable() ? boton : null;

    private static Button ElegirBoton(Button[] opciones, bool alAzar)
    {
        if (opciones == null) return null;

        Button elegido = null;
        int disponibles = 0;
        foreach (var opcion in opciones)
        {
            if (!Disponible(opcion)) continue;
            if (!alAzar) return opcion;
            if (Random.Range(0, ++disponibles) == 0) elegido = opcion;
        }
        return elegido;
    }

    // ============================================
    // SECCIÓN 5: RESOLUCIÓN DE TURNOS
    // ============================================

    void OnJugadorTiroDado(int numero)
    {
        if (PartidaTerminada) return;
        esperandoTirada = false;
        if (bonusUI != null) bonusUI.SetUsoHabilitado(false);
        dadoUI.OnRolled = null;
        dadoUI.BloquearDado(true);
        StartCoroutine(ResolverTurno(PeonActivo, numero, true));
    }

    void DeshabilitarUsoDeCartas()
    {
        esperandoTirada = false;
        if (bonusUI != null) bonusUI.SetUsoHabilitado(false);
    }

    IEnumerator TurnoBot(MovePlayer bot)
    {
        float pre = botPreRollDelay, post = botPostRollDelay;
        int? numero = null;

        if (dadoUI != null)
        {
            yield return StartCoroutine(dadoUI.RollForBot(bot.transform, pre, post, n => numero = n));
        }
        else
        {
            yield return new WaitForSeconds(pre);
            numero = Random.Range(1, 7);
            yield return new WaitForSeconds(post);
        }

        while (numero == null) yield return null;
        Debug.Log($"🤖 BOT {Nombre(bot)} tira {numero.Value}");
        yield return StartCoroutine(ResolverTurno(bot, numero.Value, false));
    }

    IEnumerator ResolverTurno(MovePlayer peon, int pasos, bool esHumano)
    {
        if (dadoUI != null) dadoUI.BloquearDado(true);

        pasos = AjustarTirada(peon, pasos);
        yield return StartCoroutine(peon.JumpMultipleTimes(pasos));
        if (PartidaTerminada) yield break;
        ArrangeAllTiles();
        yield return new WaitForSeconds(0.25f);

        Tile tile = peon.GetCurrentTile();
        int cambio = 0;
        string motivo = T("Casilla neutral", "Casa neutra", "Neutral space");
        if (tile == null)
        {
            Debug.LogWarning("⚠️ No se encontró Tile bajo el peón.");
            motivo = T("Sin casilla", "Sem casa", "No space");
        }
        else
        {
            switch (tile.tipo)
            {
                case Tile.TipoCasilla.Pregunta:
                    bool respondida = false;
                    bool? resultado = null;
                    cartaManager.HacerPregunta(tile.categoria, esHumano, ProbAciertoBots(), correcta =>
                    {
                        resultado = correcta;
                        respondida = true;
                    });
                    while (!respondida) yield return null;

                    motivo = T("Sin pregunta", "Sem pergunta", "No question");
                    if (resultado.HasValue)
                    {
                        motivo = resultado.Value ? T("Acierto", "Acerto", "Correct") : T("Error", "Erro", "Incorrect");
                        cambio = resultado.Value ? puntosAcierto : -puntosError;
                        if (!resultado.Value)
                            yield return StartCoroutine(peon.Retroceder(pasos));
                    }
                    break;

                case Tile.TipoCasilla.Beneficio:
                    cambio = puntosBeneficio;
                    motivo = Beneficio;
                    yield return StartCoroutine(cartaManager.EjecutarBeneficioCasilla(peon, esHumano));
                    break;

                case Tile.TipoCasilla.Penalidad:
                    if (ConsumirInmunidad(peon)) { motivo = T("Inmunidad", "Imunidade", "Immunity"); break; }
                    cambio = -puntosPenalidad;
                    motivo = Penalidad;
                    yield return StartCoroutine(cartaManager.EjecutarPenalidadCasilla(peon, esHumano));
                    break;
            }
        }

        if (PartidaTerminada) yield break;
        ArrangeAllTiles();
        RegistrarPuntos(peon, cambio, motivo);
        TerminarTurnoORepetir(peon);
    }

    internal void CompletarVuelta(MovePlayer peon)
    {
        int asiento = turnOrder.IndexOf(peon);
        if (PartidaTerminada || asiento < 0 || peon.currentIndex != 0) return;
        Ganador = peon;
        PlayerPrefs.SetInt(ClavePartidas, PartidasCompletadas + 1);
        PlayerPrefs.Save();
        turnoIndex = asiento;
        turnoEnCurso = true;
        esperandoTirada = false;
        dadoUI.OnRolled = null;
        dadoUI.OnRollStarted = null;
        dadoUI.BloquearDado(true);
        dadoUI.ReiniciarVisor(CantidadDados);
        if (bonusUI) bonusUI.OcultarMano();
        string nombre = NombreDeAsiento(asiento);
        int puntos = PuntosDe(peon);
        int ficha = fichasPorAsiento[asiento];
        if (textoTurno) textoTurno.text = $"{T("Ganador", "Vencedor", "Winner")} · {nombre} · {Nombre(peon)}";
        if (textoResultado) textoResultado.text = T("Vuelta completa", "Volta completa", "Lap complete");
        if (textoPuntuacion) textoPuntuacion.text = $"{Puntos}  {puntos}";
        if (retratoTurno && retratos != null && ficha < retratos.Length) retratoTurno.sprite = retratos[ficha];
        ArrangeAllTiles();
        var panel = GetComponent<PreparacionLocal>();
        if (panel) panel.MostrarGanador(nombre, ficha, puntos);
    }

    void RegistrarPuntos(MovePlayer peon, int cambio, string motivo)
    {
        puntuaciones[peon] += cambio;
        if (textoPuntuacion == null) return;

        string nombre = NombreDeAsiento(turnoIndex);
        string color = cambio > 0 ? "#A9F5BA" : cambio < 0 ? "#FFB1B1" : "#FFFFFF";
        string variacion = cambio.ToString("+0;-0;0");
        if (textoResultado)
        {
            textoPuntuacion.text = $"{Puntos}  {puntuaciones[peon]}";
            textoResultado.text = $"{nombre} · {motivo}  <color={color}>{variacion} pts</color>";
            return;
        }
        textoPuntuacion.text = $"{Puntos}  {puntuaciones[peon]}\n" +
                               $"<size=80%>{nombre} · {motivo}  <color={color}>{variacion} pts</color></size>";
    }

    // ============================================
    // SECCIÓN 6: CONTROL DE TURNO
    // ============================================

    void TerminarTurnoORepetir(MovePlayer peon)
    {
        if (repetirTirada.Contains(peon))
        {
            repetirTirada.Remove(peon);
            Debug.Log($"🔁 {Nombre(peon)} repite tirada.");

            if (dadoUI) dadoUI.ReiniciarVisor(CantidadDadosDelTurno(peon));
            turnoEnCurso = false;
            return;
        }

        AvanzarTurno();
        turnoEnCurso = false;
    }

    void AvanzarTurno()
    {
        if (bonusUI) bonusUI.OcultarMano();
        inactividad = 0;
        turnoAutomatico = false;
        turnoIndex = (turnoIndex + 1) % turnOrder.Count;
        if (dadoUI) dadoUI.ReiniciarVisor(CantidadDadosDelTurno(PeonActivo));
    }

    // ============================================
    // SECCIÓN 7: EFECTOS DE BENEFICIOS Y PENALIDADES
    // ============================================

    float ProbAciertoBots() => dificultadBots switch
    {
        DificultadBot.Facil => 0.40f,
        DificultadBot.Medio => 0.65f,
        DificultadBot.Dificil => 0.85f,
        _ => 0.65f
    };

    public void MarcarRepetirTirada(MovePlayer peon) => repetirTirada.Add(peon);

    public void AplicarSaltarTurnos(MovePlayer peon, int turnos)
    {
        if (!turnosSaltados.ContainsKey(peon)) turnosSaltados[peon] = 0;
        turnosSaltados[peon] += Mathf.Max(1, turnos);
        Debug.Log($"⏳ {Nombre(peon)} perderá {turnosSaltados[peon]} turno(s).");
    }

    // ============================================
    // SECCIÓN 8: INVENTARIO
    // ============================================

    public bool TryStoreBenefit(Carta carta)
    {
        if (PartidaTerminada || carta == null || !PeonActivo) return false;
        var mano = inventario[PeonActivo];
        if (mano.Count >= maxInventario) return false;
        mano.Add(carta);
        cartaManager.ActualizarUIStorage();
        return true;
    }

    // ============================================
    // SECCIÓN 9: POSICIONAMIENTO EN CASILLAS
    // ============================================

    public void ArrangeAllTiles(bool animar = true)
    {
        var byTile = new Dictionary<Tile, List<MovePlayer>>();
        foreach (var p in turnOrder)
        {
            if (p == null || p.EnElAire) continue;
            var t = p.GetCurrentTile();
            if (t == null) continue;
            if (!byTile.TryGetValue(t, out var list))
            {
                list = new List<MovePlayer>();
                byTile[t] = list;
            }
            list.Add(p);
        }

        foreach (var kv in byTile)
            ArrangeTile(kv.Key, kv.Value, animar);
    }

    internal MovePlayer PeonEnCasilla(Tile tile)
    {
        if (!tile) return null;
        foreach (var p in turnOrder)
            if (p && !p.EnElAire && p.GetCurrentTile() == tile) return p;
        return null;
    }

    internal Vector3 ReordenarCasilla(Tile tile, MovePlayer entrante = null)
    {
        if (!tile) return default;
        var peones = new List<MovePlayer>(turnOrder.Count);
        foreach (var p in turnOrder)
            if (p && p != entrante && !p.EnElAire && p.GetCurrentTile() == tile) peones.Add(p);
        if (entrante) peones.Add(entrante);
        return ArrangeTile(tile, peones, true, entrante);
    }

    Vector3 ArrangeTile(Tile tile, List<MovePlayer> peones, bool animar, MovePlayer entrante = null)
    {
        if (peones.Count == 0) return tile.transform.position;
        peones.Sort((a, b) => a.GetEntityId().CompareTo(b.GetEntityId()));

        // El radio inscrito de cada casilla permite compartir los tramos más estrechos.
        float radio = tile.radioDisponible;
        float factor = peones.Count == 1 ? 1f : peones.Count == 2 ? .50f : .40f;
        float separacion = radio > 0f ? radio * (peones.Count == 4 ? .40f : .53f) : tileSeparationRadius;
        Vector2[] pattern = ComputeOffsets(peones.Count, separacion);
        Vector3 center = tile.transform.position;
        Vector3 right = tile.transform.right;
        Vector3 forward = tile.transform.forward;
        Vector3 aterrizaje = center;

        for (int i = 0; i < peones.Count && i < pattern.Length; i++)
        {
            var p = peones[i];
            p.AjustarModelo(factor, animar);
            Vector2 o = pattern[i];
            Vector3 targetPos = center + right * o.x + forward * o.y;
            if (p == entrante) aterrizaje = targetPos;
            else
            {
                targetPos.y = p.transform.position.y;
                p.transform.position = targetPos;
                p.OrientarAlSiguiente();
            }
        }
        return aterrizaje;
    }

    Vector2[] ComputeOffsets(int count, float r)
    {
        switch (count)
        {
            case 1: return new[] { Vector2.zero };
            case 2: return new[] { new Vector2(-r, 0f), new Vector2(r, 0f) };
            case 3:
                float a = r, h = a * 0.5f, s = a * 0.8660254f;
                return new[] { new Vector2(0f, a), new Vector2(-s, -h), new Vector2(s, -h) };
            default:
                var list = new List<Vector2>
                {
                    new Vector2(-r, -r),
                    new Vector2(r, -r),
                    new Vector2(-r, r),
                    new Vector2(r, r)
                };
                for (int i = 4; i < count; i++)
                {
                    float ang = (i - 4) * Mathf.PI * 2f / 8f;
                    list.Add(new Vector2(Mathf.Cos(ang) * (r * 1.8f), Mathf.Sin(ang) * (r * 1.8f)));
                }
                return list.ToArray();
        }
    }

    // ============================================
    // SECCIÓN 10: UTILIDADES
    // ============================================

    string Nombre(MovePlayer p) => p != null ? p.gameObject.name : "Peon";
}
