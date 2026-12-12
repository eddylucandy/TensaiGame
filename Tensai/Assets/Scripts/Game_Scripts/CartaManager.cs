using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Gestor central de cartas: trivia + especiales (beneficios/penalidades).
/// - Muestra UI con CartaUI.
/// - Para efectos que mueven al peón, usa "modo silencioso" (no dispara nuevas cartas):
///   envuelve el movimiento con ignoreLandingEffects en MovePlayer.
/// - Los bots aplican las cartas especiales cuando las reciben.
/// </summary>
public class CartaManager : MonoBehaviour
{
    // =========================
    // 1) Trivia (JSON)
    // =========================
    [Header("Barajas por idioma")]
    [SerializeField] private TextAsset cartasEspanol, cartasPortugues, cartasIngles;

    [Header("Game flow")]
    public GameManager gameManager;

    [Header("UI Trivia")]
    public CartaUI cartaUI;

    private readonly Dictionary<Tile.Categoria, List<Carta>> preguntas = new();
    private readonly Dictionary<Tile.Categoria, List<Carta>> barajas = new();

    // =========================
    // 2) Especiales (JSON)
    // =========================
    [Header("Cartas especiales - Beneficios")]
    public List<Carta> benefits = new();

    [Header("Cartas especiales - Penalidades")]
    public List<Carta> penalty = new();

    [Header("UI y Controladores")]
    public DiceController dadoController;
    public BonusUI bonusUI;
    public ReplacementUI replacementUI;

    // =========================
    // 3) Inventario
    // =========================
    [Header("Inventario del jugador")]
    public List<Carta> storage = new();
    public int maxStorage = 3;
    private MovePlayer propietario;
    private bool manoHumana;
    private bool usandoCarta;

    public void VincularInventario(MovePlayer peon, List<Carta> mano, bool esHumano)
    {
        propietario = peon;
        storage = mano;
        manoHumana = esHumano;
        if (!bonusUI) return;

        if (esHumano)
        {
            bonusUI.SetUsoHabilitado(false);
            bonusUI.MostrarPropietario(peon, gameManager.AsientoActivo + 1);
            ActualizarUIStorage();
        }
        else
        {
            bonusUI.OcultarMano();
        }
    }

    public static CartaManager instancia;

    [Header("Tiempos BOT")]
    [Tooltip("Tiempo que se muestra la UI de especial para bots antes de cerrar.")]
    public float botSpecialDelay = 1.5f;

    // =========================
    // 4) Ciclo de vida
    // =========================
    void Awake()
    {
        instancia = this;
        if (gameManager == null) gameManager = FindObjectOfType<GameManager>();
        CargarMazo(IdiomaJuego.Espanol);
    }

    void Start()
    {
        ActualizarUIStorage();
    }

    // =========================
    // 5) Carga de JSON
    // =========================
    public bool CargarMazo(IdiomaJuego idioma, TableroDestino destino = null)
    {
        TextAsset archivo = idioma switch
        {
            IdiomaJuego.PortuguesAngola => cartasPortugues,
            IdiomaJuego.Ingles => cartasIngles,
            _ => cartasEspanol
        };

        try
        {
            var db = archivo ? JsonUtility.FromJson<CartasDB>(archivo.text) : null;
            var trivia = destino ? JsonUtility.FromJson<CartasDB>(destino.Preguntas(idioma).text) : db;
            if (trivia == null || trivia.historia == null || trivia.geografia == null || trivia.ciencia == null ||
                trivia.deportes == null || trivia.artes == null || db?.benefits == null || db.penalty == null)
            {
                Debug.LogError($"Mazo incompleto o sin asignar: {idioma}");
                return false;
            }

            barajas.Clear();
            preguntas[Tile.Categoria.Historia] = trivia.historia;
            preguntas[Tile.Categoria.Geografia] = trivia.geografia;
            preguntas[Tile.Categoria.Ciencia] = trivia.ciencia;
            preguntas[Tile.Categoria.Deportes] = trivia.deportes;
            preguntas[Tile.Categoria.Artes] = trivia.artes;
            benefits = db.benefits;
            penalty = db.penalty;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"Error al cargar el mazo {idioma}: {e.Message}");
            return false;
        }
    }

    // =========================
    // 6) Trivia
    // =========================
    Carta SacarCarta(Tile.Categoria cat)
    {
        if (!preguntas.TryGetValue(cat, out var cartas) || cartas.Count == 0) return null;
        if (!barajas.TryGetValue(cat, out var baraja))
            barajas[cat] = baraja = new List<Carta>();
        if (baraja.Count == 0)
            baraja.AddRange(cartas);

        int idx = UnityEngine.Random.Range(0, baraja.Count);
        var carta = baraja[idx];
        baraja.RemoveAt(idx);
        return carta;
    }

    public void HacerPregunta(Tile.Categoria categoria, bool esHumano, float probAciertoBot, Action<bool?> onRespondida)
    {
        var carta = SacarCarta(categoria);
        if (carta == null)
        {
            onRespondida?.Invoke(null);
            return;
        }

        if (cartaUI == null)
        {
            onRespondida?.Invoke(esHumano ? null : UnityEngine.Random.value < probAciertoBot);
            return;
        }

        if (esHumano)
        {
            cartaUI.MostrarCartaJugador(carta, categoria, correcta => onRespondida?.Invoke(correcta));
        }
        else
        {
            bool correcta  = UnityEngine.Random.value < probAciertoBot;
            int  seleccion = correcta ? carta.respuestaCorrecta : OpcionAleatoriaDistintaDe(carta.respuestaCorrecta);
            cartaUI.MostrarCartaBot(carta, categoria, seleccion, correcta, () => onRespondida?.Invoke(correcta));
        }
    }

    int OpcionAleatoriaDistintaDe(int correcta)
    {
        int pick;
        do { pick = UnityEngine.Random.Range(1, 4); } while (pick == correcta);
        return pick;
    }

    // =========================
    // 7) Especiales (para GameManager)
    // =========================
    public IEnumerator EjecutarBeneficioCasilla(MovePlayer pj, bool esHumano)
    {
        var carta = ObtenerCartaBeneficioAleatoria();
        if (carta == null) yield break;

        if (esHumano)
        {
            if (cartaUI == null) yield break;

            bool? guardar = null;
            cartaUI.MostrarBeneficio(
                Idioma.Beneficio,
                carta.pregunta,
                decision => guardar = decision, carta.accion);

            while (!guardar.HasValue) yield return null;

            if (guardar.Value)
            {
                bool completado = false;
                IntentarAgregarCarta(carta, () => completado = true);
                while (!completado) yield return null;
            }

        }
        else
        {
            if (cartaUI != null)
            {
                bool cerrado = false;
                cartaUI.MostrarBeneficioBotAutoUsar(carta, botSpecialDelay, () => cerrado = true);
                while (!cerrado) yield return null;
            }

            yield return EjecutarBeneficioAplicando(pj, carta);
        }
    }


    public IEnumerator EjecutarPenalidadCasilla(MovePlayer pj, bool esHumano)
    {
        var carta = ObtenerCartaPenalidadAleatoria();
        if (carta == null) yield break;

        if (cartaUI == null)
        {
            yield return StartCoroutine(EjecutarPenalidadAplicando(pj, carta));
            yield break;
        }

        if (esHumano)
        {
            bool acepto = false;
            cartaUI.MostrarPenalidad(
                Idioma.Penalidad,
                carta.pregunta,
                () => acepto = true, carta.accion);

            while (!acepto) yield return null;
        }
        else
        {
            // BOT: SIEMPRE aceptar con feedback + delay
            bool fin = false;
            cartaUI.MostrarPenalidadBotAutoAceptar(carta, botSpecialDelay, () => fin = true);
            while (!fin) yield return null;
        }
        yield return StartCoroutine(EjecutarPenalidadAplicando(pj, carta));
    }

    // =========================
    // 8) Aplicación real de efectos
    //     (moviendo en modo silencioso)
    // =========================
    public void EjecutarBeneficio(Carta carta, MovePlayer jugador)
    {
        // Método legacy usado por BonusUI -> UsarCartaDelStorage
        instancia.StartCoroutine(instancia.EjecutarBeneficioAplicando(jugador, carta));
    }

    public void EjecutarPenalidad(Carta carta, MovePlayer jugador)
    {
        // Método legacy usado por BonusUI -> UsarCartaDelStorage
        instancia.StartCoroutine(instancia.EjecutarPenalidadAplicando(jugador, carta));
    }

    public IEnumerator EjecutarBeneficioAplicando(MovePlayer j, Carta carta, Action onDone = null)
    {
        if (j == null || carta == null) { onDone?.Invoke(); yield break; }

        switch (carta.accion)
        {
            case "Avanza1": yield return StartCoroutine(MoverSinEfectos(j, j.JumpMultipleTimes(1))); break;
            case "Avanza2": yield return StartCoroutine(MoverSinEfectos(j, j.JumpMultipleTimes(2))); break;
            case "Avanza3": yield return StartCoroutine(MoverSinEfectos(j, j.JumpMultipleTimes(3))); break;

            case "TeletransporteAdelante":
                yield return StartCoroutine(MoverSinEfectos(j, j.JumpMultipleTimes(UnityEngine.Random.Range(5, 10))));
                break;

            case "RepiteTurno":
                if (gameManager) gameManager.MarcarRepetirTirada(j);
                break;

            // Añade aquí otros efectos no-movimiento si los tienes.
            default:
                if (gameManager) yield return gameManager.AplicarEspecialDelMazo(j, carta.accion);
                break;
        }

        onDone?.Invoke();
    }

    IEnumerator EjecutarPenalidadAplicando(MovePlayer j, Carta carta, Action onDone = null)
    {
        if (j == null || carta == null) { onDone?.Invoke(); yield break; }

        switch (carta.accion)
        {
            case "Retrocede1": yield return StartCoroutine(MoverSinEfectos(j, j.Retroceder(1))); break;
            case "Retrocede2": yield return StartCoroutine(MoverSinEfectos(j, j.Retroceder(2))); break;
            case "Retrocede3": yield return StartCoroutine(MoverSinEfectos(j, j.Retroceder(3))); break;

            case "IrSalida":   yield return StartCoroutine(MoverSinEfectos(j, j.IrACasilla(0))); break;

            case "PierdeTurno":
                if (gameManager) gameManager.AplicarSaltarTurnos(j, 1);
                break;

            default:
                if (gameManager) yield return gameManager.AplicarEspecialDelMazo(j, carta.accion);
                break;
        }

        onDone?.Invoke();
    }

    /// Envuelve cualquier movimiento para que NO dispare cartas al aterrizar.
    IEnumerator MoverSinEfectos(MovePlayer j, IEnumerator movimiento)
    {
        if (j == null || movimiento == null) yield break;
        j.ignoreLandingEffects = true;    // <- tu MovePlayer debe tener este flag
        yield return StartCoroutine(movimiento);
        j.ignoreLandingEffects = false;
        if (gameManager) gameManager.ArrangeAllTiles();
    }

    // =========================
    // 9) Inventario
    // =========================
    public bool IntentarAgregarCarta(Carta nuevaCarta, Action alCompletar = null)
    {
        if (nuevaCarta == null)
        {
            alCompletar?.Invoke();
            return false;
        }

        if (storage.Count < maxStorage)
        {
            storage.Add(nuevaCarta);
            ActualizarUIStorage();
            Debug.Log($"💾 Carta guardada: {nuevaCarta.accion}");
            alCompletar?.Invoke();
            return true;
        }

        if (replacementUI != null)
        {
            replacementUI.MostrarPanelReemplazo(storage, nuevaCarta, alCompletar);
        }
        else
        {
            Debug.LogWarning("⚠️ Inventario lleno y no hay UI de reemplazo");
            alCompletar?.Invoke();
        }

        return false;
    }

    public void ReemplazarCartaEnStorage(int index, Carta nuevaCarta)
    {
        if (index >= 0 && index < storage.Count)
        {
            storage[index] = nuevaCarta;
            ActualizarUIStorage();
        }
    }

    public void UsarCartaDelStorage(int index, MovePlayer jugador)
    {
        if (usandoCarta || jugador != propietario || !gameManager ||
            !gameManager.EsperaTiradaDe(jugador) || dadoController.EstaBloqueado ||
            index < 0 || index >= storage.Count) return;

        var carta = storage[index];
        storage.RemoveAt(index);
        ActualizarUIStorage();
        StartCoroutine(AplicarCartaGuardada(jugador, carta));
    }

    IEnumerator AplicarCartaGuardada(MovePlayer peon, Carta carta)
    {
        usandoCarta = true;
        dadoController.BloquearDado(true);
        if (bonusUI) bonusUI.SetUsoHabilitado(false);
        bool esPenalidad = carta.accion is "Retrocede1" or "Retrocede2" or "Retrocede3" or "IrSalida" or "PierdeTurno";
        yield return esPenalidad ? EjecutarPenalidadAplicando(peon, carta) : EjecutarBeneficioAplicando(peon, carta);
        usandoCarta = false;
        if (gameManager.EsperaTiradaDe(peon))
        {
            dadoController.BloquearDado(false);
            if (bonusUI) bonusUI.SetUsoHabilitado(true);
        }
    }

    public void ActualizarUIStorage()
    {
        if (bonusUI && manoHumana) bonusUI.ActualizarUI(storage);
    }

    // =========================
    // 10) Utilidades
    // =========================
    public Carta ObtenerCartaBeneficioAleatoria()
    {
        if (benefits.Count == 0) return null;
        return benefits[UnityEngine.Random.Range(0, benefits.Count)];
    }

    public Carta ObtenerCartaPenalidadAleatoria()
    {
        if (penalty.Count == 0) return null;
        return penalty[UnityEngine.Random.Range(0, penalty.Count)];
    }
}
