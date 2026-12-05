using UnityEngine;
using System.Collections;
using System.Text.RegularExpressions;

/// <summary>
/// Controla el movimiento del jugador o bot en el tablero.
/// SOLO mueve. NO resuelve casillas. La resolución la hace GameManager_U
/// después de un movimiento por dado.
/// </summary>
public class MovePlayer_U : MonoBehaviour
{
    [Header("Referencias (opcional)")]
    public DiceController_U dado;

    [Header("Animación")]
    public float jumpHeight = 1.5f;
    public float moveDuration = 0.5f;

    [Header("Estado")]
    public int currentIndex = 0;

    public int AvanceNeto { get; private set; }
    private GameManager_U partida;
    private bool Finalizada => partida && partida.PartidaTerminada;
    private Transform[] tiles;
    private bool isMoving = false;

    /// <summary>
    /// Si true, al aterrizar NO debe resolverse la casilla (lo usa CartaManager
    /// para movimientos provocados por beneficios/penalidades).
    /// </summary>
    [HideInInspector] public bool ignoreLandingEffects = false;

    [Min(0)] public float alturaBase = 1f;
    public Transform modelo;
    [Tooltip("Ángulo del frente de la escultura, medido desde +Z en sus ejes locales.")]
    public float yawFrenteModelo;
    private Vector3 escalaModelo;

    void Awake()
    {
        if (modelo) escalaModelo = modelo.localScale;
    }

    void Start()
    {
        if (tiles == null) ConfigurarRecorrido(null);
    }

    public void ConfigurarRecorrido(Tile_U[] recorrido, GameManager_U director = null)
    {
        partida = director;
        AvanceNeto = 0;
        if (recorrido == null || recorrido.Length == 0)
        {
            var tablero = GameObject.Find("Board");
            recorrido = tablero ? tablero.GetComponentsInChildren<Tile_U>() : System.Array.Empty<Tile_U>();
            System.Array.Sort(recorrido, (a, b) => Numero(a.name).CompareTo(Numero(b.name)));
        }
        tiles = System.Array.ConvertAll(recorrido, casilla => casilla.transform);
        TeleportAIndiceSeguro(currentIndex);
    }

    private static int Numero(string nombre) =>
        int.TryParse(Regex.Match(nombre, @"\d+").Value, out int n) ? n : 0;

    public void AjustarModelo(float escala)
    {
        if (modelo) modelo.localScale = escalaModelo * escala;
    }

    // --------------------------
    // Mover hacia adelante N
    // --------------------------
    public IEnumerator JumpMultipleTimes(int cantidad)
    {

        if (Finalizada || isMoving || tiles == null || tiles.Length == 0 || cantidad <= 0) yield break;

        bool dadoEstabaBloqueado = dado != null && dado.EstaBloqueado;
        if (dado != null) dado.BloquearDado(true);

        for (int i = 0; i < cantidad; i++)
        {
            currentIndex = (currentIndex + 1) % tiles.Length;
            yield return JumpTo(tiles[currentIndex].position);
            AvanceNeto++;
            if (currentIndex == 0 && AvanceNeto >= tiles.Length && partida)
            {
                partida.CompletarVuelta(this);
                if (Finalizada) yield break;
            }
        }

        if (!Finalizada && dado != null) dado.BloquearDado(dadoEstabaBloqueado);
    }

    // --------------------------
    // Retroceder N
    // --------------------------
    public IEnumerator Retroceder(int pasos)
    {
        if (Finalizada || isMoving || tiles == null || tiles.Length == 0 || pasos <= 0) yield break;

        bool dadoEstabaBloqueado = dado != null && dado.EstaBloqueado;
        if (dado != null) dado.BloquearDado(true);

        for (int i = 0; i < pasos; i++)
        {
            currentIndex = (currentIndex - 1 + tiles.Length) % tiles.Length;
            yield return JumpTo(tiles[currentIndex].position, haciaAtras: true);
            AvanceNeto--;
        }

        if (!Finalizada && dado != null) dado.BloquearDado(dadoEstabaBloqueado);
    }

    // --------------------------
    // Teletransporte animado
    // --------------------------
    public IEnumerator IrACasilla(int indiceCasilla, int pasosHaciaAtras = 0)
    {
        if (Finalizada || isMoving || tiles == null || tiles.Length == 0) yield break;

        bool dadoEstabaBloqueado = dado != null && dado.EstaBloqueado;
        if (dado != null) dado.BloquearDado(true);

        int destino = Mathf.Clamp(indiceCasilla, 0, tiles.Length - 1);
        currentIndex = destino;
        yield return JumpTo(tiles[currentIndex].position);
        if (pasosHaciaAtras > 0) AvanceNeto -= pasosHaciaAtras;
        else if (destino == 0) AvanceNeto = 0;

        if (!Finalizada && dado != null) dado.BloquearDado(dadoEstabaBloqueado);
    }

    // Un intercambio cambia el lugar de la ficha, pero conserva la distancia que ha recorrido.
    public void TeleportAIndiceSeguro(int indice)
    {
        if (Finalizada || tiles == null || tiles.Length == 0) return;
        currentIndex = Mathf.Clamp(indice, 0, tiles.Length - 1);
        transform.position = tiles[currentIndex].position + Vector3.up * alturaBase;
        OrientarAlSiguiente();
    }

    // --------------------------
    // Helpers
    // --------------------------
    public void OrientarAlSiguiente()
    {
        if (tiles == null || tiles.Length < 2) return;
        MirarDireccion(tiles[(currentIndex + 1) % tiles.Length].position - transform.position);
    }

    void MirarDireccion(Vector3 direccion)
    {
        direccion.y = 0f;
        if (direccion.sqrMagnitude < .000001f) return;
        transform.rotation = Quaternion.LookRotation(direccion) * Quaternion.Euler(0f, -yawFrenteModelo, 0f);
    }

    IEnumerator JumpTo(Vector3 destino, bool haciaAtras = false)
    {
        isMoving = true;

        Vector3 start = transform.position;
        Vector3 end = destino + Vector3.up * alturaBase;

        MirarDireccion(haciaAtras ? tiles[(currentIndex + 1) % tiles.Length].position - destino : end - start);

        float t = 0f;
        while (t < moveDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / moveDuration);

            Vector3 horizontal = Vector3.Lerp(start, end, k);
            float vertical = Mathf.Sin(k * Mathf.PI) * jumpHeight;

            transform.position = horizontal + Vector3.up * vertical;
            yield return null;
        }

        transform.position = end;
        OrientarAlSiguiente();
        isMoving = false;
    }

    public Tile_U GetCurrentTile()
    {
        if (tiles == null || tiles.Length == 0) return null;
        var t = tiles[currentIndex];
        return t ? t.GetComponent<Tile_U>() : null;
    }

    public Tile_U.Categoria CategoriaActual()
    {
        var tile = GetCurrentTile();
        return tile != null ? tile.categoria : Tile_U.Categoria.Historia;
    }
}
