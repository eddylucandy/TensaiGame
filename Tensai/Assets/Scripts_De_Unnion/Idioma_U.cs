public enum IdiomaJuego { Espanol, PortuguesAngola, Ingles }

public static class Idioma_U
{
    public static IdiomaJuego Actual { get; private set; }

    public static void Seleccionar(IdiomaJuego idioma) => Actual = idioma;

    public static string T(string es, string pt, string en) => Actual switch
    {
        IdiomaJuego.PortuguesAngola => pt,
        IdiomaJuego.Ingles => en,
        _ => es
    };

    public static void Etiqueta(UnityEngine.UI.Button boton, string texto)
    {
        if (boton && boton.GetComponentInChildren<TMPro.TMP_Text>(true) is { } etiqueta)
            etiqueta.text = texto;
    }

    public static string Jugador(int numero) => T($"Jugador {numero}", $"Jogador {numero}", $"Player {numero}");
    public static string Beneficio => T("Beneficio", "Benefício", "Benefit");
    public static string Penalidad => T("Penalidad", "Penalização", "Penalty");
    public static string Puntos => T("Puntos", "Pontos", "Points");
    public static string Guardar => T("Guardar", "Guardar", "Keep");
    public static string Cerrar => T("Cerrar", "Fechar", "Close");
    public static string Usar => T("Usar", "Usar", "Use");
}
