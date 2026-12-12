using static Idioma;
using static EstiloPartida;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Configura los asientos humanos y las miniaturas antes de la primera tirada.</summary>
public sealed class PreparacionLocal : MonoBehaviour
{
    static readonly string[] Nombres = { "Pensador", "Galinha Vicuca", "Palanca Negra Gigante", "Agostinho Neto" };
    readonly int[] eleccion = { -1, -1, -1, -1 };
    readonly List<Selectable> controles = new();

    GameManager juego;
    static readonly string[] Idiomas = { "Español", "Português (Angola)", "English" };
    [SerializeField] CameraSwitcher vistas;
    [SerializeField] Material materialControles;
    [Header("Ayuda de turno")]
    [SerializeField] Sprite manoGuia;
    [SerializeField, Min(1f)] float segundosHastaAyuda = 8f;
    bool ayudaActivada = true;
    int cantidadDados = 1;
    bool idiomaElegido, falloIdioma;
    GameManager.DificultadBot dificultad;
    string ganador;
    int fichaGanadora, puntosFinales;
    CanvasScaler escala;
    RectTransform pantalla, zonaSegura, panel;
    Sprite marco;
    TMP_FontAsset serif;
    Rect ultimaZona;
    int anchoPantalla, altoPantalla, humanos = 1, asiento = -1;
    bool apaisado, terminado, falloInicio;
    float ancho, alto, margen;
    Selectable foco;

    static OpcionesPartidaLocal? opcionesPendientes;
    bool vieneDelMenu;
    [SerializeField] GameObject tableroAngola;
    TableroDestino tableroElegido;
    string Edicion => "TENSAI   /   " + (tableroElegido ? tableroElegido.Nombre.ToUpperInvariant() : "ANGOLA");

    public static void ConfigurarSiguiente(OpcionesPartidaLocal opciones) => opcionesPendientes = opciones;

    public static void ConfigurarSiguiente(IdiomaJuego idioma, bool ayuda, bool dosDados, bool botsDificiles)
    {
        ConfigurarSiguiente(new OpcionesPartidaLocal(idioma, 0, dosDados ? 2 : 1,
            botsDificiles ? GameManager.DificultadBot.Dificil : GameManager.DificultadBot.Medio, ayuda));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarOpciones() => opcionesPendientes = null;

    void Start()
    {
        if (opcionesPendientes is not { } opciones) return;
        opcionesPendientes = null;
        tableroElegido = opciones.Tablero;
        if (tableroElegido)
        {
            tableroAngola.SetActive(false);
            tableroElegido.Preparar(juego, vistas);
        }
        ayudaActivada = opciones.Ayuda;
        cantidadDados = opciones.Dados;
        dificultad = opciones.Dificultad;
        vieneDelMenu = opciones.Humanos > 0;
        if (vieneDelMenu)
        {
            humanos = Mathf.Clamp(opciones.Humanos, 1, 4);
            asiento = 0;
            Asignar(0);
        }
        ElegirIdioma(opciones.Idioma);
    }

    void Awake()
    {
        juego = GetComponent<GameManager>() ?? FindFirstObjectByType<GameManager>();
        if (!juego) { enabled = false; return; }
        dificultad = juego.dificultadBots;
        if (juego.textoTurno && juego.textoTurno.transform.parent.TryGetComponent(out Image cabecera))
            marco = cabecera.sprite;
        if (juego.cartaManager && juego.cartaManager.cartaUI && juego.cartaManager.cartaUI.textoTitulo)
            serif = juego.cartaManager.cartaUI.textoTitulo.font;

        pantalla = CrearRect("Configuración de partida", null);
        var canvas = pantalla.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        escala = pantalla.gameObject.AddComponent<CanvasScaler>();
        pantalla.gameObject.AddComponent<GraphicRaycaster>();
        var velo = CrearRect("Fondo de configuración", pantalla);
        Estirar(velo);
        Pintar(velo, new Color(.03f, .075f, .067f, .85f), false, true);
        zonaSegura = CrearRect("Área segura", pantalla);
        AjustarALaPantalla();
    }

    void OnDestroy()
    {
        if (pantalla) Destroy(pantalla.gameObject);
    }

    void Update()
    {
        if ((!terminado || ganador != null) && (Screen.width != anchoPantalla || Screen.height != altoPantalla || Screen.safeArea != ultimaZona))
            AjustarALaPantalla();
    }

    void AjustarALaPantalla()
    {
        anchoPantalla = Mathf.Max(1, Screen.width);
        altoPantalla = Mathf.Max(1, Screen.height);
        ultimaZona = Screen.safeArea;
        Rect r = ultimaZona.width > 0 && ultimaZona.height > 0 ? ultimaZona : new Rect(0, 0, anchoPantalla, altoPantalla);
        zonaSegura.anchorMin = new Vector2(r.xMin / anchoPantalla, r.yMin / altoPantalla);
        zonaSegura.anchorMax = new Vector2(r.xMax / anchoPantalla, r.yMax / altoPantalla);
        zonaSegura.offsetMin = zonaSegura.offsetMax = Vector2.zero;
        apaisado = r.width >= r.height * 1.3f;
        ancho = apaisado ? 670f : 412f;
        margen = apaisado ? 30 : 22;
        if (ganador != null) alto = 415;
        else if (!idiomaElegido) alto = falloIdioma ? 350 : 309;
        else if (asiento < 0) alto = humanos < 4 ? 636 : 553;
        else alto = (apaisado ? 364 : 502) + (falloInicio ? 36 : 0);
        escala.scaleFactor = Mathf.Max(.1f, Mathf.Min(1.42f, r.width / (ancho + 24), r.height / (alto + 24)));
        Dibujar();
    }

    void Dibujar()
    {
        if (panel) { panel.gameObject.SetActive(false); Destroy(panel.gameObject); }
        controles.Clear();
        foco = null;
        panel = CrearRect("Panel de partida local", zonaSegura);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
        panel.sizeDelta = new Vector2(ancho, alto);
        Pintar(panel, Borde);
        var papel = Caja(panel, "Superficie", 1, 1, ancho - 2, alto - 2);
        Pintar(papel, Fondo);
        if (ganador != null)
        {
            DibujarGanador();
            return;
        }

        string edicion = asiento < 0 ? Edicion : T($"PARTIDA LOCAL  /  FICHA {asiento + 1} DE {humanos}",
            $"JOGO LOCAL  /  PEÇA {asiento + 1} DE {humanos}", $"LOCAL GAME  /  PIECE {asiento + 1} OF {humanos}");
        var marca = Texto(panel, "Edición", edicion,
            margen, 19, ancho - 2 * margen, 19, 13, Oro, TextAlignmentOptions.MidlineLeft, true);
        marca.characterSpacing = 2;
        string encabezado = !idiomaElegido ? "Idioma / Língua / Language"
            : asiento < 0 ? T("Partida local", "Jogo local", "Local game")
            : T($"Jugador {asiento + 1}, elige tu ficha", $"Jogador {asiento + 1}, escolhe a tua peça", $"Player {asiento + 1}, choose your piece");
        var titulo = Texto(panel, "Título", encabezado,
            margen, 42, ancho - 2 * margen, 44, 35, Papel, TextAlignmentOptions.MidlineLeft, true);
        if (serif) titulo.font = serif;
        if (!idiomaElegido) DibujarIdiomas();
        else if (asiento < 0) DibujarCantidad();
        else DibujarFichas();
        Canvas.ForceUpdateCanvases();
        ConectarNavegacion();
        if (EventSystem.current && !EventSystem.current.alreadySelecting && foco)
            EventSystem.current.SetSelectedGameObject(foco.gameObject);
    }

    void DibujarIdiomas()
    {
        float interior = ancho - 2 * margen;
        for (int i = 0; i < Idiomas.Length; i++)
        {
            var idioma = (IdiomaJuego)i;
            Accion(Idiomas[i], margen, 101 + 60 * i, interior, idioma == Actual, () => ElegirIdioma(idioma));
            if (idioma == Actual) foco = controles[controles.Count - 1];
        }

        if (falloIdioma)
            Texto(panel, "Estado", "No se pudo cargar la baraja. / Não foi possível carregar o baralho. / Could not load the deck.",
                margen, 285, interior, 48, 16, Papel);
    }

    void ElegirIdioma(IdiomaJuego idioma)
    {
        falloIdioma = !juego.cartaManager || !juego.cartaManager.CargarMazo(idioma, tableroElegido);
        if (!falloIdioma)
        {
            Seleccionar(idioma);
            idiomaElegido = true;
            juego.LocalizarHudInicial();
            if (vistas) vistas.ActualizarEtiquetas();
        }
        AjustarALaPantalla();
    }

    void DibujarCantidad()
    {
        float interior = ancho - 2 * margen;
        float paso = Mathf.Min(interior / 4, 117);
        for (int i = 0; i < 4; i++)
            Retrato(panel, i, (ancho - paso * 4) * .5f + i * paso, 90, paso, 89);

        Texto(panel, "Pregunta", T("¿Cuántas personas van a jugar?", "Quantas pessoas vão jogar?", "How many people are playing?"), margen, 194, interior, 31, 22, Papel, TextAlignmentOptions.MidlineLeft);
        float w = (interior - 3 * 8) / 4;
        for (int i = 1; i <= 4; i++)
        {
            int n = i;
            var b = Boton(panel, "Cantidad " + i, margen + (i - 1) * (w + 8), 236, w, 48,
                i == humanos ? Oro : Casilla, () => { humanos = n; AjustarALaPantalla(); });
            Texto(b.transform, "Número", i.ToString(), 0, 0, w, 48, 23, i == humanos ? Fondo : Papel, TextAlignmentOptions.Center, true);
            if (i == humanos) foco = b;
        }
        int bots = 4 - humanos;
        string resumen = bots switch
        {
            0 => T("Los cuatro jugadores comparten este dispositivo.", "Os quatro jogadores partilham este dispositivo.", "All four players share this device."),
            1 => T("Un bot ocupará la plaza restante.", "Um bot ocupa o lugar restante.", "One bot fills the remaining seat."),
            _ => T($"{bots} bots ocuparán las plazas restantes.", $"{bots} bots ocupam os lugares restantes.", $"{bots} bots fill the remaining seats.")
        };
        Texto(panel, "Asientos", resumen, margen, 294, interior, 36, 15, Secundario, TextAlignmentOptions.MidlineLeft);
        if (bots > 0)
        {
            Texto(panel, "Dificultad", T("Dificultad de los bots", "Dificuldade dos bots", "Bot difficulty"), margen, 327, interior, 27, 18, Papel, TextAlignmentOptions.MidlineLeft, true);
            float celda = (interior - 16) / 3;
            string[] niveles = { T("Fácil", "Fácil", "Easy"), T("Media", "Média", "Medium"), T("Difícil", "Difícil", "Hard") };
            for (int i = 0; i < niveles.Length; i++)
            {
                var nivel = (GameManager.DificultadBot)i;
                bool seleccionado = dificultad == nivel;
                var boton = Boton(panel, $"Dificultad {i}", margen + i * (celda + 8), 362, celda, 43,
                    seleccionado ? Oro : Casilla, () => { dificultad = nivel; Dibujar(); });
                Texto(boton.transform, "Nivel", niveles[i], 2, 0, celda - 4, 43, 18, seleccionado ? Fondo : Papel, TextAlignmentOptions.Center, true);
            }
        }
        float yDados = alto - 217;
        Texto(panel, "Dados", T("Dados por tirada", "Dados por lançamento", "Dice per roll"),
            margen, yDados, interior, 25, 18, Papel, TextAlignmentOptions.MidlineLeft, true);
        float anchoOpcion = (interior - 8) / 2;
        for (int i = 1; i <= 2; i++)
        {
            int cantidad = i;
            bool activo = cantidadDados == cantidad;
            string nombre = cantidad == 1 ? T("Un dado", "Um dado", "One die") : T("Dos dados", "Dois dados", "Two dice");
            var b = Boton(panel, nombre, margen + (i - 1) * (anchoOpcion + 8), yDados + 29, anchoOpcion, 42,
                activo ? Oro : Casilla, () => { cantidadDados = cantidad; Dibujar(); });
            Texto(b.transform, "Opción", nombre, 2, 0, anchoOpcion - 4, 42, 18, activo ? Fondo : Papel,
                TextAlignmentOptions.Center, true);
        }
        DibujarCasillaAyuda(interior);
        const float anchoIdioma = 114;
        Accion(T("Idioma", "Língua", "Language"), margen, alto - 68, anchoIdioma, false, () =>
        {
            idiomaElegido = false;
            AjustarALaPantalla();
        });
        Accion(T("Elegir fichas", "Escolher peças", "Choose pieces"), margen + anchoIdioma + 8,
            alto - 68, interior - anchoIdioma - 8, true, () => IrA(0));
    }

    void DibujarCasillaAyuda(float interior)
    {
        var fila = Caja(panel, "Ayuda durante el turno", margen, alto - 135, interior, 54);
        var fondo = Pintar(fila, Casilla, true, true);
        var toggle = fila.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = fondo;
        toggle.toggleTransition = Toggle.ToggleTransition.None;
        controles.Add(toggle);
        var borde = Caja(fila, "Casilla", 13, 14, 26, 26);
        Pintar(borde, Oro);
        var centro = Pintar(Caja(borde, "Interior", 1.35f, 1.35f, 23.3f, 23.3f), Fondo);
        // La marca es geometría de UI para que también se lea con las fuentes del juego.
        var marca = CrearRect("Marca", borde);
        Estirar(marca);
        var trazo = Caja(marca, "Trazo corto", 5, 14, 8, 3);
        trazo.pivot = Vector2.one * .5f;
        trazo.anchoredPosition = new Vector2(8, -15);
        trazo.localRotation = Quaternion.Euler(0, 0, -44);
        Pintar(trazo, Fondo, false);
        trazo = Caja(marca, "Trazo largo", 9, 11, 14, 3);
        trazo.pivot = Vector2.one * .5f;
        trazo.anchoredPosition = new Vector2(15, -12);
        trazo.localRotation = Quaternion.Euler(0, 0, 48);
        Pintar(trazo, Fondo, false);
        Texto(fila, "Nombre", T("Ayuda durante el turno", "Ajuda durante o turno", "Turn hints"),
            52, 4, interior - 62, 25, 18, Papel, TextAlignmentOptions.MidlineLeft, true);
        string demora = segundosHastaAyuda.ToString("0.#");
        Texto(fila, "Descripción", T($"Tras {demora} s sin actividad, una mano te indica qué pulsar.",
            $"Após {demora} s sem actividade, uma mão indica onde carregar.",
            $"After {demora} s of inactivity, a hand shows what to press."),
            52, 28, interior - 62, 22, 14, Secundario, TextAlignmentOptions.MidlineLeft);
        void Mostrar(bool activa)
        {
            ayudaActivada = activa;
            centro.color = activa ? Oro : Fondo;
            marca.gameObject.SetActive(activa);
        }
        toggle.SetIsOnWithoutNotify(ayudaActivada);
        Mostrar(ayudaActivada);
        toggle.onValueChanged.AddListener(Mostrar);
    }

    void DibujarFichas()
    {
        int columnas = apaisado ? 4 : 2;
        float interior = ancho - 2 * margen, w = (interior - 8 * (columnas - 1)) / columnas;
        float h = apaisado ? 169 : 142;
        for (int i = 0; i < 4; i++)
        {
            int pieza = i;
            int propietario = Array.IndexOf(eleccion, pieza, 0, asiento);
            bool libre = propietario < 0, elegida = eleccion[asiento] == pieza;
            var b = Boton(panel, $"Ficha {i}", margen + (i % columnas) * (w + 8), 99 + (i / columnas) * (h + 8), w, h,
                elegida ? Oro : libre ? Borde : Casilla, () => Elegir(pieza));
            b.interactable = libre;
            var f = Caja(b.transform, "Tarjeta", 1.4f, 1.4f, w - 2.8f, h - 2.8f);
            Pintar(f, elegida ? new Color32(61, 73, 59, 255) : Fondo);
            var img = Retrato(b.transform, i, 6, 5, w - 12, h - 62);
            if (!libre) img.color = new Color(.62f, .66f, .60f, .8f);
            Texto(b.transform, "Nombre", Nombres[i], 7, h - 58, w - 14, 33, 18, libre ? Papel : Secundario, TextAlignmentOptions.Center, true);
            string estado = elegida ? T("Tu elección", "A tua escolha", "Your choice") : libre ? "" : Jugador(propietario + 1);
            if (estado.Length > 0) Texto(b.transform, "Asignación", estado, 5, h - 26, w - 10, 22, 13, elegida ? Oro : Secundario);
            if (elegida) foco = b;
        }
        if (falloInicio)
            Texto(panel, "Estado de inicio", T("No se pudo iniciar la partida.", "Não foi possível iniciar o jogo.", "Could not start the game."), margen,
                alto - 112, interior, 39, 15, new Color32(255, 202, 175, 255), TextAlignmentOptions.MidlineLeft);
        float atras = apaisado ? 134 : 105;
        Accion(T("Anterior", "Anterior", "Back"), margen, alto - 68, atras, false, () => IrA(asiento - 1));
        Accion(asiento + 1 == humanos ? T("Empezar partida", "Começar o jogo", "Start game")
            : T("Siguiente jugador", "Próximo jogador", "Next player"), margen + atras + 8,
            alto - 68, interior - atras - 8, true, Avanzar);
    }

    void IrA(int destino)
    {
        if (vieneDelMenu && destino < 0)
        {
            MenuPrincipal.VolverDesdePartida(new OpcionesPartidaLocal(Actual, humanos, cantidadDados, dificultad, ayudaActivada, tableroElegido));
            return;
        }
        falloInicio = false;
        asiento = destino;
        if (destino >= 0 && eleccion[destino] < 0)
        {
            for (int ficha = 0; ficha < 4; ficha++)
                if (Array.IndexOf(eleccion, ficha, 0, destino) < 0) { Asignar(ficha); break; }
        }
        AjustarALaPantalla();
    }

    void Asignar(int pieza)
    {
        int otro = Array.IndexOf(eleccion, pieza);
        if (otro >= 0 && otro != asiento) eleccion[otro] = eleccion[asiento];
        eleccion[asiento] = pieza;
    }

    void Elegir(int pieza)
    {
        if (Array.IndexOf(eleccion, pieza, 0, asiento) >= 0) return;
        Asignar(pieza);
        Dibujar();
    }

    void Avanzar()
    {
        if (terminado) return;
        if (asiento + 1 < humanos) { IrA(asiento + 1); return; }
        int[] orden = new int[4];
        Array.Copy(eleccion, orden, humanos);
        int siguiente = humanos;
        for (int pieza = 0; pieza < 4; pieza++)
            if (Array.IndexOf(orden, pieza, 0, humanos) < 0) orden[siguiente++] = pieza;
        if (humanos < 4) juego.dificultadBots = dificultad;
        if (!juego.IniciarPartida(humanos, orden, cantidadDados))
        {
            falloInicio = true;
            AjustarALaPantalla();
            return;
        }
        if (ayudaActivada && manoGuia)
            juego.gameObject.AddComponent<AyudaDeTurno>().Iniciar(juego, manoGuia, marco, segundosHastaAyuda);
        terminado = true;
        pantalla.gameObject.SetActive(false);
        enabled = false;
    }

    public void MostrarGanador(string nombre, int ficha, int puntos)
    {
        ganador = nombre;
        fichaGanadora = ficha;
        puntosFinales = puntos;
        pantalla.gameObject.name = "Resultado de partida";
        pantalla.gameObject.SetActive(true);
        enabled = true;
        AjustarALaPantalla();
    }

    void DibujarGanador()
    {
        float interior = ancho - 2 * margen;
        Texto(panel, "Edición", Edicion, margen, 19, interior, 22, 14, Oro, TextAlignmentOptions.Center, true);
        var titulo = Texto(panel, "Título", T("¡Vuelta completa!", "Volta completa!", "Lap complete!"), margen, 46, interior, 55, 38, Papel, TextAlignmentOptions.Center, true);
        if (serif) titulo.font = serif;
        Retrato(panel, fichaGanadora, (ancho - 140) * .5f, 105, 140, 132);
        Texto(panel, "Ganador", T($"{ganador} gana la partida", $"{ganador} ganha o jogo", $"{ganador} wins the game"), margen, 245, interior, 38, 27, Oro, TextAlignmentOptions.Center, true);
        Texto(panel, "Ficha y puntuación", $"{Nombres[fichaGanadora]}  ·  {puntosFinales} {T("puntos", "pontos", "points")}", margen, 287,
            interior, 29, 18, Secundario);
        float mitad = (interior - 8) * .5f;
        Accion(T("Menú principal", "Menu principal", "Main menu"), margen, alto - 68, mitad, false,
            () => MenuPrincipal.VolverDesdePartida());
        Accion(T("Nueva partida", "Novo jogo", "New game"), margen + mitad + 8, alto - 68, mitad, true, () =>
        {
            if (vieneDelMenu)
            {
                MenuPrincipal.VolverDesdePartida(new OpcionesPartidaLocal(Actual, humanos, cantidadDados, dificultad, ayudaActivada, tableroElegido));
                return;
            }
            var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            UnityEngine.SceneManagement.SceneManager.LoadScene(escena.buildIndex);
        });
        ConectarNavegacion();
        if (EventSystem.current && !EventSystem.current.alreadySelecting)
            EventSystem.current.SetSelectedGameObject(controles[1].gameObject);
    }

    void Accion(string nombre, float x, float y, float w, bool primaria, UnityEngine.Events.UnityAction accion)
    {
        var b = Boton(panel, nombre, x, y, w, 47, primaria ? Oro : Casilla, accion);
        Texto(b.transform, "Etiqueta", nombre, 3, 0, w - 6, 47, 18, primaria ? Fondo : Papel, TextAlignmentOptions.Center, true);
    }

    Image Retrato(Transform parent, int i, float x, float y, float w, float h)
    {
        var r = Caja(parent, "Retrato " + Nombres[i], x, y, w, h);
        var imagen = r.gameObject.AddComponent<Image>();
        if (juego.retratos != null && i < juego.retratos.Length) imagen.sprite = juego.retratos[i];
        imagen.enabled = imagen.sprite;
        imagen.preserveAspect = true;
        imagen.raycastTarget = false;
        return imagen;
    }

    Button Boton(Transform parent, string nombre, float x, float y, float w, float h, Color color, UnityEngine.Events.UnityAction accion)
    {
        var r = Caja(parent, nombre, x, y, w, h);
        var imagen = Pintar(r, color, true, true);
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = imagen;
        var paleta = b.colors;
        paleta.highlightedColor = new Color(1.14f,1.14f,1.1f);
        paleta.selectedColor = new Color(1.13f,1.13f,1.06f);
        paleta.pressedColor = new Color(.82f,.83f,.77f);
        b.colors = paleta;
        b.onClick.AddListener(accion);
        controles.Add(b);
        return b;
    }

    // Evita que la navegación con mando o teclado salte al HUD detrás del panel modal.
    void ConectarNavegacion()
    {
        foreach (var b in controles)
        {
            var nav = b.navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnLeft = Vecino(b, Vector2.left); nav.selectOnRight = Vecino(b, Vector2.right);
            nav.selectOnUp = Vecino(b, Vector2.up); nav.selectOnDown = Vecino(b, Vector2.down);
            b.navigation = nav;
        }
    }

    Selectable Vecino(Selectable b, Vector2 dir)
    {
        Vector2 centro = ((RectTransform)b.transform).TransformPoint(((RectTransform)b.transform).rect.center);
        Selectable mejor = null;
        float max = 0;
        foreach (var otro in controles)
        {
            if (otro == b || !otro.interactable) continue;
            var r = (RectTransform)otro.transform;
            Vector2 diferencia = (Vector2)r.TransformPoint(r.rect.center) - centro;
            float producto = Vector2.Dot(dir, diferencia.normalized);
            if (producto <= .001f) continue;
            float peso = producto * producto / Mathf.Max(diferencia.magnitude, 1);
            if (peso > max) { max = peso; mejor = otro; }
        }
        return mejor;
    }

    Image Pintar(RectTransform r, Color color, bool redondo = true, bool interactivo = false)
    {
        var img = r.gameObject.AddComponent<Image>();
        if (redondo && materialControles)
        {
            img.material = materialControles;
            var contorno = r.gameObject.AddComponent<ContornoUI>();
            contorno.Configurar(9f, interactivo ? 1.15f : 0f, Borde);
        }
        else if (redondo && marco) { img.sprite = marco; img.type = Image.Type.Sliced; }
        img.color = color; img.raycastTarget = interactivo;
        return img;
    }

    static RectTransform CrearRect(string nombre, Transform parent)
    {
        var r = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        return r;
    }

    static RectTransform Caja(Transform parent, string nombre, float x, float y, float w, float h)
    {
        var r = CrearRect(nombre, parent);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x, -y);
        return r;
    }

    static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static TMP_Text Texto(Transform parent, string nombre, string contenido, float x, float y, float w, float h,
        float tam, Color color, TextAlignmentOptions alineacion = TextAlignmentOptions.Center, bool negrita = false)
    {
        var r = Caja(parent, nombre, x, y, w, h);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = contenido; t.fontSize = tam; t.enableAutoSizing = true; t.fontSizeMax = tam; t.fontSizeMin = tam * .76f;
        t.alignment = alineacion; t.fontStyle = negrita ? FontStyles.Bold : FontStyles.Normal;
        t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Truncate;
        t.color = color; t.raycastTarget = false;
        return t;
    }
}
