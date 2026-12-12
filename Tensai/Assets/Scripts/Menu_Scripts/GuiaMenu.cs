using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class GuiaMenu : MonoBehaviour
{
    [SerializeField] Image ilustracion;
    [SerializeField] Sprite[] imagenes;
    [SerializeField] TMP_Text contador, titulo, descripcion, accion;
    [SerializeField] GameObject portada, lectura;
    [SerializeField] Button abrir, anterior, siguiente;
    int paso;

    void Awake()
    {
        abrir.onClick.AddListener(Leer);
        anterior.onClick.AddListener(Retroceder);
        siguiente.onClick.AddListener(Avanzar);
    }

    public void Abrir()
    {
        lectura.SetActive(false);
        portada.SetActive(true);
    }

    void Leer()
    {
        portada.SetActive(false);
        lectura.SetActive(true);
        Mostrar(0);
        Enfocar(siguiente);
    }

    void Avanzar()
    {
        if (paso < imagenes.Length - 1) Mostrar(paso + 1);
        else Cerrar();
    }

    void Retroceder() => Anterior();

    void Cerrar()
    {
        Abrir();
        Enfocar(abrir);
    }

    static void Enfocar(Button boton)
    {
        if (EventSystem.current && !EventSystem.current.alreadySelecting) boton.Select();
    }

    public bool Anterior()
    {
        if (!lectura.activeSelf) return false;
        if (paso > 0) Mostrar(paso - 1);
        else Cerrar();
        return true;
    }

    void Mostrar(int indice)
    {
        paso = indice;
        ilustracion.sprite = imagenes[paso];
        contador.text = $"{paso + 1} / 3";
        (titulo.text, descripcion.text) = paso switch
        {
            0 => (Idioma.T("Elige tu ficha", "Escolhe a tua peça", "Choose your piece"),
                Idioma.T("Pueden jugar de una a cuatro personas en el mismo dispositivo. Los bots ocupan los asientos libres.",
                    "Podem jogar de uma a quatro pessoas no mesmo dispositivo. Os bots ocupam os lugares livres.",
                    "One to four people can share this device. Bots take the remaining seats.")),
            1 => (Idioma.T("Tira los dados", "Lança os dados", "Roll the dice"),
                Idioma.T("En tu turno, tira los dados y avanza el número de casillas que indiquen.",
                    "No teu turno, lança os dados e avança o número de casas indicado.",
                    "On your turn, roll the dice and move the number of spaces shown.")),
            _ => (Idioma.T("Completa la vuelta", "Completa a volta", "Complete a lap"),
                Idioma.T("Responde a las cartas del tablero. Gana la primera ficha que complete la vuelta y regrese a la salida.",
                    "Responde às cartas do tabuleiro. Ganha a primeira peça a completar a volta e regressar à partida.",
                    "Answer the cards on the board. The first piece to complete a lap and return to the start wins."))
        };
        accion.text = paso == imagenes.Length - 1 ? Idioma.T("Terminar", "Terminar", "Finish") : Idioma.T("Siguiente", "Seguinte", "Next");
    }
}
