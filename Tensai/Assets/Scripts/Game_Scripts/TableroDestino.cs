using UnityEngine;

/// <summary>Recorrido, marcas y preguntas de una edición local adicional de Tensai.</summary>
public sealed class TableroDestino : MonoBehaviour
{
    [SerializeField] string espanol, portugues, ingles;
    [SerializeField] Tile[] recorrido;
    [SerializeField] GameObject numeros, simbolos;
    [SerializeField] TextAsset preguntasES, preguntasPT, preguntasEN;
    public string Nombre => Idioma.T(espanol, portugues, ingles);

    public void Preparar(GameManager juego, CameraSwitcher camaras)
    {
        var tablero = Instantiate(this);
        juego.recorrido = tablero.recorrido;
        juego.jugador.ConfigurarRecorrido(tablero.recorrido, juego);
        camaras.numeros = tablero.numeros;
        camaras.simbolos = tablero.simbolos;
        camaras.ActualizarEtiquetas();
    }

    public TextAsset Preguntas(IdiomaJuego idioma) => idioma switch
    {
        IdiomaJuego.Ingles => preguntasEN,
        IdiomaJuego.PortuguesAngola => preguntasPT,
        _ => preguntasES
    };
}
