using static Idioma_U;
using UnityEngine;

/// <summary>
/// Representa una casilla individual en el tablero del juego.
/// 
/// 🔹 Combina características de Tile y Tile2:
/// - Soporta tipos de casilla (Pregunta, Neutral, Beneficio, Penalidad)
/// - Integra categorías de trivia (Historia, Geografía, Ciencia)
/// - Mantiene el diseño de componente de datos (Data Component)
/// 
/// USO:
/// - Se asigna en el Inspector a cada casilla del tablero.
/// - MovePlayer detecta el tipo/categoría al caer en ella.
/// - CartaManager maneja el comportamiento según el tipo.
/// </summary>
[ExecuteAlways]
public class Tile_U : MonoBehaviour
{
    // ============================================
    // SECCIÓN 1: ENUMERACIONES DE TIPO Y CATEGORÍA
    // ============================================

    /// <summary>
    /// Tipo general de casilla.
    /// Define el comportamiento base de la casilla.
    /// </summary>
    public enum TipoCasilla
    {
        /// <summary>
        /// Casilla de pregunta: requiere responder una trivia.
        /// </summary>
        Pregunta,

        /// <summary>
        /// Casilla neutral: sin efecto, solo descanso.
        /// </summary>
        Neutral,

        /// <summary>
        /// Casilla de beneficio: aplica un efecto positivo.
        /// </summary>
        Beneficio,

        /// <summary>
        /// Casilla de penalidad: aplica un efecto negativo inmediato.
        /// </summary>
        Penalidad
    }

    /// <summary>
    /// Categorías temáticas de las preguntas.
    /// Usadas solo si el tipo es <see cref="TipoCasilla.Pregunta"/>.
    /// </summary>
    public enum Categoria
    {
        /// <summary>
        /// Preguntas de historia: personajes, eventos y fechas.
        /// </summary>
        Historia,

        /// <summary>
        /// Preguntas de geografía: países, capitales, mapas.
        /// </summary>
        Geografia,

        /// <summary>
        /// Preguntas de ciencia: física, biología, tecnología.
        /// </summary>
        Ciencia,
        Deportes,
        Artes
    }

    // ============================================
    // SECCIÓN 2: CONFIGURACIÓN DE LA CASILLA
    // ============================================

    [Header("Tipo de casilla")]
    [Tooltip("Define el tipo de casilla en el tablero.")]
    public TipoCasilla tipo = TipoCasilla.Pregunta;

    [Header("Solo si es Pregunta")]
    [Tooltip("Categoría de pregunta asociada (solo válida si tipo = Pregunta).")]
    public Categoria categoria = Categoria.Historia;

    [Min(0)] public float radioDisponible;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int LegacyColor = Shader.PropertyToID("_Color");
    private static MaterialPropertyBlock coloresCasilla;

    public static Color ColorEspecial => new Color32(144, 153, 165, 255);

    public static Color ColorCategoria(Categoria categoria) => categoria switch
    {
        Categoria.Geografia => new Color32(228, 100, 105, 255),
        Categoria.Historia => new Color32(241, 200, 71, 255),
        Categoria.Deportes => new Color32(98, 144, 240, 255),
        Categoria.Artes => new Color32(176, 125, 215, 255),
        Categoria.Ciencia => new Color32(70, 196, 200, 255),
        _ => ColorEspecial
    };

    public static string NombreCategoria(Categoria categoria) => categoria switch
    {
        Categoria.Geografia => T("Geografía", "Geografia", "Geography"),
        Categoria.Historia => T("Historia", "História", "History"),
        Categoria.Ciencia => T("Ciencia", "Ciência", "Science"),
        Categoria.Deportes => T("Deportes", "Desporto", "Sports"),
        Categoria.Artes => T("Artes", "Artes", "Arts"),
        _ => categoria.ToString()
    };

    private void OnEnable() => ActualizarColor();

    public void ActualizarColor()
    {
        if (!TryGetComponent(out Renderer renderer)) return;

        Color color = tipo switch
        {
            TipoCasilla.Pregunta => ColorCategoria(categoria),
            TipoCasilla.Neutral => new Color32(65, 171, 99, 255),
            _ => ColorEspecial
        };
        coloresCasilla ??= new MaterialPropertyBlock();
        renderer.GetPropertyBlock(coloresCasilla);
        coloresCasilla.SetColor(BaseColor, color);
        coloresCasilla.SetColor(LegacyColor, color);
        renderer.SetPropertyBlock(coloresCasilla);
    }

    // ============================================
    // SECCIÓN 3: UTILIDAD / FUNCIONAMIENTO
    // ============================================

    /// <summary>
    /// Determina si esta casilla requiere mostrar una pregunta.
    /// </summary>
    public bool EsCasillaDePregunta => tipo == TipoCasilla.Pregunta;

    /// <summary>
    /// Devuelve un texto descriptivo para depuración o UI.
    /// </summary>
    public string ObtenerDescripcion()
    {
        if (tipo == TipoCasilla.Pregunta)
            return $"Pregunta de {NombreCategoria(categoria)}";
        return tipo.ToString();
    }
}

// ============================================
// COMENTARIOS DE DISEÑO
// ============================================
/*
 * 1. DATA COMPONENT PATTERN:
 *    - Este script no ejecuta lógica de juego.
 *    - Solo almacena información estructural de cada casilla.
 *    - MovePlayer y CartaManager utilizan estos datos.
 *
 * 2. ENUMS COMBINADOS:
 *    - TipoCasilla: separa tipos funcionales (Neutral, Beneficio, Penalidad).
 *    - Categoria: detalla la temática de las preguntas.
 *
 * 3. FLUJO DE USO:
 *    A) MovePlayer detecta la casilla actual:
 *       Tile_U tile = tiles[index].GetComponent<Tile_U>();
 *    B) Si tile.tipo == Pregunta → CartaManager.MostrarCarta(tile.categoria);
 *    C) Si tile.tipo == Beneficio o Penalidad → ejecuta acción especial.
 *
 * 4. VENTAJAS:
 *    - Inspector amigable (dropdowns de enum)
 *    - Estructura extensible y clara
 *    - Compatibilidad con el sistema de casillas existente
 *
 * 5. POSIBLES EXTENSIONES:
 *    - public Color colorCasilla;
 *    - public AudioClip sonidoAlCaer;
 *    - public Sprite icono;
 *    - public bool requiereItem;
 */
