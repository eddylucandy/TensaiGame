using UnityEngine;
using System.Collections;
using System.Text.RegularExpressions;

/// <summary>
/// Controla el movimiento del jugador o bot en el tablero.
/// SOLO mueve. NO resuelve casillas. La resolución la hace GameManager_U
/// después de un movimiento por dado.
/// </summary>
public partial class MovePlayer_U : MonoBehaviour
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
    internal bool EnElAire => isMoving;

    /// <summary>
    /// Si true, al aterrizar NO debe resolverse la casilla (lo usa CartaManager
    /// para movimientos provocados por beneficios/penalidades).
    /// </summary>
    [HideInInspector] public bool ignoreLandingEffects = false;

    [Min(0)] public float alturaBase = 1f;
    public Transform modelo;
    [Tooltip("Ángulo del frente de la escultura, medido desde +Z en sus ejes locales.")]
    public float yawFrenteModelo;
    void Awake() => PrepararEfectosFicha();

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
            int destino = (currentIndex + 1) % tiles.Length;
            yield return JumpTo(destino, i == cantidad - 1 || (destino == 0 && AvanceNeto + 1 >= tiles.Length));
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

        int destino = (currentIndex - pasos % tiles.Length + tiles.Length) % tiles.Length;
        yield return IrACasilla(destino, pasos);
    }

    // Los retrocesos y el regreso a la salida se resuelven en un solo vuelo.
    public IEnumerator IrACasilla(int indiceCasilla, int pasosHaciaAtras = 0)
    {
        if (Finalizada || isMoving || tiles == null || tiles.Length == 0) yield break;

        bool dadoEstabaBloqueado = dado != null && dado.EstaBloqueado;
        if (dado != null) dado.BloquearDado(true);

        int destino = Mathf.Clamp(indiceCasilla, 0, tiles.Length - 1);
        yield return JumpTo(destino, parada: true, despedida: true);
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

    IEnumerator JumpTo(int indice, bool parada, bool despedida = false)
    {
        bool desdePisoton = isMoving;
        Tile_U salida = GetCurrentTile();
        Transform destino = tiles[indice];
        Tile_U llegada = destino.GetComponent<Tile_U>();
        isMoving = true;
        if (partida && !desdePisoton) partida.ReordenarCasilla(salida);

        Vector3 inicio = transform.position;
        var objetivoPisoton = !parada && partida ? partida.PeonEnCasilla(llegada) : null;
        Vector3 centro = objetivoPisoton
            ? objetivoPisoton.CimaVisible() + Vector3.up * .025f
            : destino.position + Vector3.up * alturaBase;
        Vector3 final = centro;

        Vector3 direccion = centro - inicio;
        MirarDireccion(despedida ? -direccion : direccion);

        const float prepararAterrizaje = .69f;
        float altura = desdePisoton ? jumpHeight * .78f : jumpHeight;
        float duracion = Mathf.Max(.05f, moveDuration * (objetivoPisoton ? .84f : 1f));
        if (despedida)
        {
            float distancia = new Vector2(direccion.x, direccion.z).magnitude;
            altura = Mathf.Clamp(.49f + distancia * .20f, .65f, 1.85f);
            duracion = Mathf.Clamp(.47f + distancia * .10f, .58f, 1.1f);
            PrepararCapirotazo(direccion);
        }
        float tiempo = 0;
        bool despego = false, aterrizajePreparado = false;
        while (true)
        {
            float progreso = Mathf.Clamp01(tiempo / duracion);
            if (parada && !aterrizajePreparado && progreso >= prepararAterrizaje)
            {
                aterrizajePreparado = true;
                if (partida && llegada)
                    final = partida.ReordenarCasilla(llegada, this) + Vector3.up * alturaBase;
            }

            float ajuste = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(prepararAterrizaje, 1, progreso));
            float avance = progreso;
            if (despedida)
            {
                avance += .38f * progreso * (1 - progreso);
                girarEnVuelo = Mathf.SmoothStep(0, 360, Mathf.InverseLerp(0, .88f, progreso));
            }
            transform.position = Arco(inicio, centro, avance, altura) + (final - centro) * ajuste;
            if (!despego && progreso >= .16f && !aterrizajePreparado)
            {
                despego = true;
                AjustarModelo(1, animar: true);
            }
            if (progreso >= 1) break;
            yield return null;
            tiempo += Time.deltaTime;
        }

        currentIndex = indice;
        transform.position = final;
        if (objetivoPisoton)
        {
            // El siguiente salto comienza desde la cabeza, manteniendo la ficha en el aire.
            objetivoPisoton.RecibirPisoton();
            yield break;
        }

        OrientarAlSiguiente();
        isMoving = false;
        Aterrizaje(new Vector3(final.x, destino.position.y, final.z));
        if (despedida)
        {
            girarEnVuelo = 0;
            EmpezarMareo();
        }
    }

    private static Vector3 Arco(Vector3 a, Vector3 b, float progreso, float altura) =>
        Vector3.Lerp(a, b, progreso) + Vector3.up * (Mathf.Sin(progreso * Mathf.PI) * altura);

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
