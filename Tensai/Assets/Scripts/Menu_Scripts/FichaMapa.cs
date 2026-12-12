using UnityEngine;

/// <summary>La posición de esta ficha en el carrusel determina la ilustración, el título y el tablero de destino.</summary>
public sealed class FichaMapa : MonoBehaviour
{
    [SerializeField] string espanol, portugues, ingles;
    [SerializeField] bool disponible;
    [SerializeField] TableroDestino tablero;
    public string Nombre => Idioma.T(espanol, portugues, ingles);
    public bool Disponible => disponible;
    public TableroDestino Tablero => tablero;
}
