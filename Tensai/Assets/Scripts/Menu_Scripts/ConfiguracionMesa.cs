using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Cuatro ajustes locales en la lista desplazable del panel de Figma.</summary>
public sealed class ConfiguracionMesa : MonoBehaviour
{
    [SerializeField] Toggle ayuda, dosDados;
    [SerializeField] Button jugadores, nivel;
    [SerializeField] TMP_Text textoJugadores, textoNivel;
    [SerializeField] RectTransform puntoJugadores, puntoNivel;
    [SerializeField] CanvasGroup filaNivel;

    int humanos = 1;
    GameManager.DificultadBot dificultad = GameManager.DificultadBot.Medio;

    void Awake()
    {
        jugadores.onClick.AddListener(CambiarJugadores);
        nivel.onClick.AddListener(CambiarDificultad);
    }

    void OnEnable() => Actualizar();

    void CambiarJugadores()
    {
        humanos = humanos % 4 + 1;
        Actualizar();
    }

    void CambiarDificultad()
    {
        dificultad = (GameManager.DificultadBot)(((int)dificultad + 1) % 3);
        Actualizar();
    }

    public OpcionesPartidaLocal Leer(TableroDestino tablero = null) => new(Idioma.Actual, humanos, dosDados.isOn ? 2 : 1, dificultad, ayuda.isOn, tablero);

    public void Restaurar(OpcionesPartidaLocal opciones)
    {
        humanos = Mathf.Clamp(opciones.Humanos, 1, 4);
        dificultad = opciones.Dificultad;
        dosDados.isOn = opciones.Dados == 2;
        ayuda.isOn = opciones.Ayuda;
        Actualizar();
    }

    void Actualizar()
    {
        textoJugadores.text = Idioma.T($"Jugadores · {humanos}", $"Jogadores · {humanos}", $"Players · {humanos}");
        string nombre = dificultad switch
        {
            GameManager.DificultadBot.Facil => Idioma.T("Fácil", "Fácil", "Easy"),
            GameManager.DificultadBot.Dificil => Idioma.T("Difícil", "Difícil", "Hard"),
            _ => Idioma.T("Media", "Média", "Medium")
        };
        textoNivel.text = Idioma.T($"Dificultad · {nombre}", $"Dificuldade · {nombre}", $"Difficulty · {nombre}");
        puntoJugadores.anchoredPosition = new Vector2(Mathf.Lerp(-15.4f, 15.4f, (humanos - 1) / 3f), 0);
        puntoNivel.anchoredPosition = new Vector2(((int)dificultad - 1) * 15.4f, 0);
        nivel.interactable = humanos < 4;
        filaNivel.alpha = humanos < 4 ? 1f : .5f;
    }
}
