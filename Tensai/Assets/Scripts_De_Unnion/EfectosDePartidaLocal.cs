using static Idioma_U;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class GameManager_U
{
    [Header("Elecciones de cartas especiales")]
    [SerializeField] private GameObject panelEleccionEspecial;
    [SerializeField] private TMP_Text tituloEleccionEspecial;
    [SerializeField] private Button[] opcionesEspeciales;

    internal Button[] OpcionesDeEfecto => opcionesEspeciales;

    private readonly HashSet<MovePlayer_U> dobleDado = new();
    private readonly HashSet<MovePlayer_U> proteccion = new();
    private readonly Dictionary<MovePlayer_U, int> dadoElegido = new();
    private readonly Dictionary<MovePlayer_U, int> movimientoLimitado = new();
    private MovePlayer_U protegidoEnEstaTirada;

    public IEnumerator AplicarEspecialDelMazo(MovePlayer_U peon, string accion)
    {
        switch (accion)
        {
            case "DobleDado":
                dobleDado.Add(peon);
                if (dadoUI && EsperaTiradaDe(peon))
                    dadoUI.ReiniciarVisor(CantidadDadosDelTurno(peon));
                break;
            case "ElegirDado":
                var caras = new string[6];
                for (int i = 0; i < caras.Length; ++i) caras[i] = (i + 1).ToString();
                yield return ElegirOpcion(peon, T("Elige una cara del dado", "Escolhe uma face do dado", "Choose a die face"), caras,
                    i => dadoElegido[peon] = i + 1);
                break;
            case "Inmunidad":
                proteccion.Add(peon);
                break;
            case "BloquearDados":
                AplicarSaltarTurnos(peon, 2);
                break;
            case "MovimientoLimitado":
                movimientoLimitado[peon] = 3;
                break;
            case "TeletransporteAtras":
                int pasos = UnityEngine.Random.Range(5, 10);
                int destino = (peon.currentIndex - pasos % recorrido.Length + recorrido.Length) % recorrido.Length;
                yield return peon.IrACasilla(destino, pasos);
                break;
            case "PerderCartas":
                inventario[peon].Clear();
                cartaManager.ActualizarUIStorage();
                break;
            case "Intercambia":
            case "IntercambiaUltimo":
            case "RobarCarta":
                yield return EfectoEntrePeones(peon, accion);
                break;
            default:
                Debug.LogWarning($"Acción de carta desconocida: {accion}");
                break;
        }
        ArrangeAllTiles();
    }

    private IEnumerator EfectoEntrePeones(MovePlayer_U peon, string accion)
    {
        bool robo = accion == "RobarCarta";
        var candidatos = turnOrder.FindAll(p => p != peon && (!robo || inventario[p].Count > 0));
        bool esHumano = turnOrder.IndexOf(peon) < NumeroHumanos;
        if (candidatos.Count == 0 || (robo && esHumano && inventario[peon].Count >= maxInventario)) yield break;
        MovePlayer_U otro = candidatos[0];
        if (accion == "IntercambiaUltimo")
        {
            foreach (var p in candidatos) if (p.currentIndex < otro.currentIndex) otro = p;
        }
        else if (candidatos.Count > 1)
        {
            yield return ElegirOpcion(peon, robo ? T("¿A quién le robas una carta?", "A quem queres roubar uma carta?", "Whose card do you want to steal?")
                    : T("¿Con quién intercambias posición?", "Com quem queres trocar de posição?", "Whose place do you want to take?"),
                candidatos.ConvertAll(p => NombreDeAsiento(turnOrder.IndexOf(p)) + " · " + Nombre(p)), i => otro = candidatos[i]);
        }
        if (robo)
        {
            var cartas = inventario[otro];
            int indice = UnityEngine.Random.Range(0, cartas.Count);
            var carta = cartas[indice];
            cartas.RemoveAt(indice);
            if (esHumano)
            {
                inventario[peon].Add(carta);
                cartaManager.ActualizarUIStorage();
            }
            else
            {
                yield return cartaManager.EjecutarBeneficioAplicando(peon, carta);
            }
        }
        else
        {
            int anterior = peon.currentIndex;
            peon.TeleportAIndiceSeguro(otro.currentIndex);
            otro.TeleportAIndiceSeguro(anterior);
        }
    }

    private IEnumerator ElegirOpcion(MovePlayer_U peon, string titulo, IList<string> opciones, Action<int> aplicar)
    {
        if (turnOrder.IndexOf(peon) >= NumeroHumanos)
        {
            aplicar(UnityEngine.Random.Range(0, opciones.Count));
            yield break;
        }
        tituloEleccionEspecial.text = titulo;
        int elegida = -1;
        for (int i = 0; i < opcionesEspeciales.Length; i++)
        {
            var boton = opcionesEspeciales[i];
            boton.gameObject.SetActive(i < opciones.Count);
            if (i >= opciones.Count) continue;
            int indice = i;
            boton.GetComponentInChildren<TMP_Text>().text = opciones[i];
            boton.onClick.RemoveAllListeners();
            boton.onClick.AddListener(() => elegida = indice);
        }
        panelEleccionEspecial.SetActive(true);
        while (elegida < 0) yield return null;
        panelEleccionEspecial.SetActive(false);
        aplicar(elegida);
    }

    private int CantidadDadosDelTurno(MovePlayer_U peon) => CantidadDados + (dobleDado.Contains(peon) ? 1 : 0);

    private int[] PrepararCarasDelTurno()
    {
        var peon = PeonActivo;
        int cantidad = CantidadDadosDelTurno(peon);
        dobleDado.Remove(peon);
        dadoElegido.Remove(peon, out int caraElegida);
        return dadoUI.GenerarCaras(cantidad, caraElegida);
    }

    private int AjustarTirada(MovePlayer_U peon, int pasos)
    {
        protegidoEnEstaTirada = proteccion.Remove(peon) ? peon : null;
        if (movimientoLimitado.TryGetValue(peon, out int restantes))
        {
            pasos = 1;
            if (dadoUI) dadoUI.MostrarAvanceLimitado();
            if (restantes == 1) movimientoLimitado.Remove(peon);
            else movimientoLimitado[peon] = restantes - 1;
        }
        return pasos;
    }

    private bool ConsumirInmunidad(MovePlayer_U peon) => protegidoEnEstaTirada == peon;
}
