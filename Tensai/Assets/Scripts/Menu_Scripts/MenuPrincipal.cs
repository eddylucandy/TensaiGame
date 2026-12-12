using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MenuPrincipal : MonoBehaviour
{
    public enum Pagina { Portada, Policy, Login, Inicio, Perfil, Amigos, Buscar, Mensajes, Ajustes, Trofeos, Tutorial, Mapas, Opciones, Privacidad }

    [Serializable]
    struct Vista
    {
        public GameObject panel;
        public Selectable focoInicial;
    }

    [Serializable]
    struct Traduccion
    {
        public TMP_Text etiqueta;
        [TextArea] public string ingles, espanol, portugues;
    }

    const string Prefijo = "Tensai.Menu.";
    [SerializeField] Vista[] vistas;
    [SerializeField] Traduccion[] traducciones;
    [SerializeField] Slider edad;
    [SerializeField] TMP_Text valorEdad, aviso, porcentajeInicio, progresoTrofeos, trofeosPerfil;
    [SerializeField] RectTransform barraInicio, barraTrofeos, pistaInicio, pistaTrofeos, marcaCinco, marcaDiez;
    [SerializeField] ConfiguracionMesa mesa;
    [SerializeField] GuiaMenu guia;
    [SerializeField] TMP_InputField busqueda, mensaje;
    [SerializeField] Toggle vibracion, sonido, musica;
    [SerializeField] AudioSource musicaDelMenu;
    [SerializeField] CarruselMapas mapas;
    [SerializeField] Button elegirMapa, cerrarMapas;
    [SerializeField] TMP_Text tituloMapa, textoElegirMapa;
    [SerializeField] TMP_Text nombreMapa, posicionMapa, mapaMesa, perfil;
    [SerializeField] Button mapaAnterior, mapaSiguiente;
    [SerializeField] AccesoLocal acceso;
    const int VersionPrivacidad = 1;
    Pagina origenPrivacidad, origenCuenta = Pagina.Portada;
    [SerializeField] string escenaJuego = "Game_Scene";

    Pagina actual;
    static Pagina? destinoAlVolver;
    static OpcionesPartidaLocal? opcionesAlVolver;
    float ocultarAviso;
    bool cargando;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarRetorno()
    {
        destinoAlVolver = null;
        opcionesAlVolver = null;
    }

    public static void VolverDesdePartida(OpcionesPartidaLocal? opciones = null)
    {
        destinoAlVolver = opciones.HasValue ? Pagina.Opciones : Pagina.Inicio;
        opcionesAlVolver = opciones;
        SceneManager.LoadScene("Menu_Scene");
    }

    void Awake()
    {
        var idiomaSistema = Application.systemLanguage switch
        {
            SystemLanguage.Spanish => IdiomaJuego.Espanol,
            SystemLanguage.Portuguese => IdiomaJuego.PortuguesAngola,
            _ => IdiomaJuego.Ingles
        };
        if (!destinoAlVolver.HasValue)
            Idioma.Seleccionar((IdiomaJuego)Mathf.Clamp(PlayerPrefs.GetInt(Prefijo + "Idioma", (int)idiomaSistema), 0, 2));
        vibracion.isOn = Preferencia("Vibracion");
        sonido.isOn = Preferencia("Sonido");
        musica.isOn = Preferencia("Musica") && musicaDelMenu && musicaDelMenu.clip;
        musica.interactable = musicaDelMenu && musicaDelMenu.clip;
        AplicarAudio();
        vibracion.onValueChanged.AddListener(CambiarVibracion);
        sonido.onValueChanged.AddListener(CambiarSonido);
        musica.onValueChanged.AddListener(CambiarMusica);
        mapas.AlElegir += ActualizarMapa;
        edad.onValueChanged.AddListener(MostrarEdad);
        busqueda.onSubmit.AddListener(_ => BuscarAmigo());
        mensaje.onSubmit.AddListener(_ => EnviarMensaje());
        MostrarEdad(edad.value);
        Traducir();
        Mostrar(destinoAlVolver ?? Pagina.Portada);
        if (opcionesAlVolver is { } opciones)
        {
            mesa.Restaurar(opciones);
            for (int i = 0; i < mapas.Cantidad; i++)
                if (mapas.Ficha(i).Disponible && mapas.Ficha(i).Tablero == opciones.Tablero) { mapas.Elegir(i); break; }
        }
        ReiniciarRetorno();
    }

    void Start() => Enfocar();

    void Update()
    {
        if (aviso.gameObject.activeInHierarchy && Time.unscaledTime >= ocultarAviso)
            aviso.transform.parent.gameObject.SetActive(false);
        if (cargando || busqueda.isFocused || mensaje.isFocused || (actual == Pagina.Login && acceso.Editando)) return;
        var teclado = Keyboard.current;
        var mando = Gamepad.current;
        if (teclado?.escapeKey.wasPressedThisFrame == true || mando?.buttonEast.wasPressedThisFrame == true)
            Volver();
        else if (actual == Pagina.Mapas)
        {
            if (teclado?.rightArrowKey.wasPressedThisFrame == true || mando?.dpad.right.wasPressedThisFrame == true) mapas.Siguiente();
            if (teclado?.leftArrowKey.wasPressedThisFrame == true || mando?.dpad.left.wasPressedThisFrame == true) mapas.Anterior();
        }
    }

    public void Abrir(int pagina)
    {
        if (cargando || pagina < 0 || pagina >= vistas.Length) return;
        if ((Pagina)pagina == Pagina.Opciones && !mapas.Ficha(mapas.Indice).Disponible) return;
        Mostrar((Pagina)pagina);
    }

    bool PoliticaAceptada => PlayerPrefs.GetInt(Prefijo + "Privacidad", 0) == VersionPrivacidad;

    public void ContinuarPortada()
    {
        origenCuenta = Pagina.Portada;
        Mostrar(PoliticaAceptada ? Pagina.Login : Pagina.Policy);
    }

    public void AceptarPolitica()
    {
        PlayerPrefs.SetInt(Prefijo + "Privacidad", VersionPrivacidad);
        PlayerPrefs.Save();
        Mostrar(Pagina.Login);
    }

    public void VerPrivacidad()
    {
        origenPrivacidad = actual;
        Mostrar(Pagina.Privacidad);
    }

    public void CambiarPerfil()
    {
        origenCuenta = actual;
        Mostrar(PoliticaAceptada ? Pagina.Login : Pagina.Policy);
    }

    public void EntrarConPerfil()
    {
        Traducir();
        Mostrar(Pagina.Inicio);
    }

    public void EntrarComoInvitado()
    {
        PerfilLocal.EntrarComoInvitado();
        EntrarConPerfil();
    }

    void Mostrar(Pagina pagina)
    {
        if (pagina == Pagina.Login && actual != Pagina.Privacidad) acceso.Preparar();
        actual = pagina;
        aviso.transform.parent.gameObject.SetActive(false);
        for (int i = 0; i < vistas.Length; i++) vistas[i].panel.SetActive(i == (int)pagina);
        if (pagina == Pagina.Mapas)
        {
            Canvas.ForceUpdateCanvases();
            mapas.Elegir(mapas.Indice);
        }
        if (pagina == Pagina.Tutorial) guia.Abrir();
        Enfocar();
    }

    void Enfocar()
    {
        Selectable foco = actual == Pagina.Mapas && !elegirMapa.interactable ? cerrarMapas : vistas[(int)actual].focoInicial;
        if (!foco || !EventSystem.current || EventSystem.current.alreadySelecting) return;
        EventSystem.current.SetSelectedGameObject(foco.gameObject);
        if (foco.transition == Selectable.Transition.ColorTint && foco.targetGraphic &&
            Keyboard.current?.anyKey.isPressed != true && Gamepad.current?.buttonSouth.isPressed != true)
            foco.targetGraphic.CrossFadeColor(foco.colors.normalColor, 0f, true, true);
    }

    public void Volver()
    {
        if (cargando || actual == Pagina.Portada) return;
        if (actual == Pagina.Tutorial && guia.Anterior()) return;
        Mostrar(actual switch
        {
            Pagina.Inicio => Pagina.Portada,
            Pagina.Policy or Pagina.Login => origenCuenta,
            Pagina.Privacidad => origenPrivacidad,
            Pagina.Opciones => Pagina.Mapas,
            Pagina.Buscar => Pagina.Amigos,
            Pagina.Amigos => Pagina.Perfil,
            _ => Pagina.Inicio
        });
    }

    void MostrarEdad(float valor) => valorEdad.text = valor >= 99 ? "99+" : Mathf.RoundToInt(valor).ToString();

    public void CambiarIdioma()
    {
        Idioma.Seleccionar((IdiomaJuego)(((int)Idioma.Actual + 1) % 3));
        PlayerPrefs.SetInt(Prefijo + "Idioma", (int)Idioma.Actual);
        PlayerPrefs.Save();
        Traducir();
        Avisar(Idioma.T("Español", "Português (Angola)", "English"));
    }

    void Traducir()
    {
        foreach (Traduccion t in traducciones) t.etiqueta.text = Idioma.T(t.espanol, t.portugues, t.ingles);
        perfil.text = PerfilLocal.Nombre ?? Idioma.T("Invitado", "Convidado", "Guest");
        ActualizarMapa(mapas.Indice);
        if (acceso.isActiveAndEnabled) acceso.Traducir();
        int partidas = GameManager.PartidasCompletadas;
        float fraccion = Mathf.Clamp01(partidas / 10f);
        porcentajeInicio.text = Mathf.RoundToInt(fraccion * 100) + "%";
        progresoTrofeos.text = Idioma.T($"Partidas completadas · {partidas}", $"Jogos concluídos · {partidas}", $"Completed games · {partidas}");
        trofeosPerfil.text = ((partidas >= 5 ? 1 : 0) + (partidas >= 10 ? 1 : 0)).ToString();
        Llenar(barraInicio, pistaInicio, fraccion);
        float inicio = pistaTrofeos.anchoredPosition.x;
        float hastaCinco = marcaCinco.anchoredPosition.x - inicio;
        float hastaDiez = marcaDiez.anchoredPosition.x - inicio;
        float longitud = partidas < 5 ? hastaCinco * partidas / 5f :
            Mathf.Lerp(hastaCinco, hastaDiez, (partidas - 5) / 5f);
        Llenar(barraTrofeos, pistaTrofeos, longitud / pistaTrofeos.rect.width);
    }

    static void Llenar(RectTransform barra, RectTransform pista, float fraccion)
    {
        barra.gameObject.SetActive(fraccion > 0);
        barra.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, pista.rect.width * fraccion);
    }

    static bool Preferencia(string clave, bool inicial = true) => PlayerPrefs.GetInt(Prefijo + clave, inicial ? 1 : 0) != 0;

    static void Guardar(string clave, bool valor)
    {
        PlayerPrefs.SetInt(Prefijo + clave, valor ? 1 : 0);
        PlayerPrefs.Save();
    }

    void CambiarVibracion(bool activar)
    {
        Guardar("Vibracion", activar);
#if UNITY_ANDROID || UNITY_IOS
        if (activar && Application.isMobilePlatform) Handheld.Vibrate();
#endif
    }

    void CambiarSonido(bool activar)
    {
        Guardar("Sonido", activar);
        AplicarAudio();
    }

    void CambiarMusica(bool activar)
    {
        Guardar("Musica", activar);
        AplicarAudio();
    }

    void AplicarAudio()
    {
        AudioListener.volume = sonido.isOn ? 1f : 0f;
        if (musicaDelMenu) musicaDelMenu.mute = !musica.isOn;
    }

    public void BuscarAmigo()
    {
        if (!string.IsNullOrWhiteSpace(busqueda.text)) Avisar(Idioma.T("La búsqueda de amigos requiere una cuenta en línea.",
            "A pesquisa de amigos requer uma conta online.", "Friend search requires an online account."));
    }

    public void EnviarMensaje()
    {
        if (!string.IsNullOrWhiteSpace(mensaje.text)) Avisar(Idioma.T("El envío de mensajes requiere una cuenta en línea.",
            "O envio de mensagens requer uma conta online.", "Sending messages requires an online account."));
    }

    public void VerContactoDeEjemplo() => Avisar(Idioma.T("Contacto de muestra. Las amistades requieren una cuenta en línea.",
        "Contacto de exemplo. As amizades requerem uma conta online.", "Sample contact. Friends require an online account."));

    void ActualizarMapa(int indice)
    {
        var ficha = mapas.Ficha(indice);
        tituloMapa.text = Idioma.T("Elige el mapa en el que quieres jugar", "Escolhe o mapa em que queres jogar", "Choose the map you want to play");
        nombreMapa.text = ficha.Nombre;
        mapaMesa.text = ficha.Nombre;
        posicionMapa.text = $"{indice + 1} / {mapas.Cantidad}";
        textoElegirMapa.text = ficha.Disponible ? Idioma.T("Elegir", "Escolher", "Choose") : Idioma.T("Próximamente", "Em breve", "Coming soon");
        elegirMapa.interactable = ficha.Disponible;
        mapaAnterior.interactable = indice > 0;
        mapaSiguiente.interactable = indice + 1 < mapas.Cantidad;
        mapaAnterior.GetComponent<CanvasGroup>().alpha = mapaAnterior.interactable ? 1f : .38f;
        mapaSiguiente.GetComponent<CanvasGroup>().alpha = mapaSiguiente.interactable ? 1f : .38f;
        if (actual == Pagina.Mapas && EventSystem.current && !EventSystem.current.alreadySelecting)
        {
            var foco = EventSystem.current.currentSelectedGameObject;
            if (foco && foco.TryGetComponent<Selectable>(out var control) && !control.IsInteractable())
                (ficha.Disponible ? elegirMapa : mapaAnterior).Select();
        }
    }

    public void IniciarPartida()
    {
        var ficha = mapas.Ficha(mapas.Indice);
        if (cargando || !ficha.Disponible) return;
        if (!Application.CanStreamedLevelBeLoaded(escenaJuego))
        {
            Avisar(Idioma.T("No se pudo abrir el tablero.", "Não foi possível abrir o tabuleiro.", "The board could not be opened."));
            return;
        }
        cargando = true;
        PreparacionLocal.ConfigurarSiguiente(mesa.Leer(ficha.Tablero));
        SceneManager.LoadSceneAsync(escenaJuego);
    }

    void Avisar(string texto)
    {
        aviso.text = texto;
        aviso.transform.parent.gameObject.SetActive(true);
        ocultarAviso = Time.unscaledTime + 4f;
    }
}
