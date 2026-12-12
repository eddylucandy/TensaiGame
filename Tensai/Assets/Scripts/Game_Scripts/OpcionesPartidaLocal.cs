public readonly struct OpcionesPartidaLocal
{
    public readonly IdiomaJuego Idioma;
    public readonly int Humanos, Dados;
    public readonly GameManager.DificultadBot Dificultad;
    public readonly bool Ayuda;
    public readonly TableroDestino Tablero;

    public OpcionesPartidaLocal(IdiomaJuego idioma, int humanos, int dados, GameManager.DificultadBot dificultad, bool ayuda, TableroDestino tablero = null)
    {
        Idioma = idioma;
        Humanos = humanos;
        Dados = dados;
        Dificultad = dificultad;
        Ayuda = ayuda;
        Tablero = tablero;
    }
}
