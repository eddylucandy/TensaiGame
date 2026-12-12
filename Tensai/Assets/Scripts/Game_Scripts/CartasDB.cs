using System;
using System.Collections.Generic;

// ============================================
// CLASE RAÍZ: CartasDB
// ============================================

/// <summary>
/// Representa la base de datos completa de cartas del juego,
/// incluyendo tanto las cartas de trivia (historia, geografía, ciencia)
/// como las cartas especiales (beneficios y penalidades).
/// 
/// Es el modelo principal para deserializar archivos JSON como:
/// {
///   "historia": [ ... ],
///   "geografia": [ ... ],
///   "ciencia": [ ... ],
///   "benefits": [ ... ],
///   "penalty": [ ... ]
/// }
/// </summary>
[Serializable]
public class CartasDB
{
    // =============================
    // CARTAS DE TRIVIA
    // =============================

    /// <summary>
    /// Lista de cartas de la categoría Historia.
    /// </summary>
    public List<Carta> historia;

    /// <summary>
    /// Lista de cartas de la categoría Geografía.
    /// </summary>
    public List<Carta> geografia;

    /// <summary>
    /// Lista de cartas de la categoría Ciencia.
    /// </summary>
    public List<Carta> ciencia;
    public List<Carta> deportes;
    public List<Carta> artes;

    // =============================
    // CARTAS ESPECIALES
    // =============================

    /// <summary>
    /// Lista de cartas con efectos positivos o beneficiosos.
    /// Ejemplo: Avanza1, RepiteTurno, TeletransporteAdelante, etc.
    /// </summary>
    public List<Carta> benefits;

    /// <summary>
    /// Lista de cartas con efectos negativos o penalizaciones.
    /// Ejemplo: Retrocede2, PierdeTurno, IrSalida, etc.
    /// </summary>
    public List<Carta> penalty;
}

// ============================================
// CLASES COMPLEMENTARIAS: CartasEspecialesRoot y CartaData
// ============================================

/// <summary>
/// Clase envoltorio que representa la raíz del JSON de cartas especiales.
/// Estructura esperada:
/// {
///   "Cards": [
///     { "benefits": [...], "penalty": [...] },
///     { "benefits": [...], "penalty": [...] }
///   ]
/// }
/// </summary>
[Serializable]
public class CartasEspecialesRoot
{
    /// <summary>
    /// Lista de grupos de cartas especiales (beneficios + penalidades).
    /// </summary>
    public List<CartaData> Cards;
}

/// <summary>
/// Representa un grupo de cartas especiales dentro del array "Cards".
/// Cada grupo contiene listas separadas para beneficios y penalizaciones.
/// </summary>
[Serializable]
public class CartaData
{
    /// <summary>
    /// Cartas con efectos positivos.
    /// </summary>
    public List<Carta> benefits;

    /// <summary>
    /// Cartas con efectos negativos.
    /// </summary>
    public List<Carta> penalty;
}

// ============================================
// NOTAS DE DISEÑO
// ============================================
/*
 * 🔹 Esta versión unifica los sistemas de:
 *   - Cartas de trivia (CartasDB2)
 *   - Cartas especiales (CartaData / CartasEspecialesRoot)
 * 
 * 🔹 Se utiliza en:
 *   - CartaManager (gestión completa)
 *   - Lectura de archivos JSON en Resources o asignados por Inspector
 * 
 * 🔹 Ventajas:
 *   - Una sola estructura de datos para todo el sistema de cartas
 *   - Compatible con JsonUtility de Unity
 *   - Soporte para expansión: se pueden añadir más categorías fácilmente
 * 
 * 🔹 Uso típico:
 *   CartasDB db = JsonUtility.FromJson<CartasDB>(json);
 *   var carta = db.historia[0]; // Acceder a una carta de historia
 *   var beneficio = db.benefits[0]; // Acceder a una carta de beneficio
 */
