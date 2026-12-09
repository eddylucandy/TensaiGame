using static Idioma_U;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Alterna las dos cámaras de la misma escena entre la pantalla y la miniatura interactiva.</summary>
[RequireComponent(typeof(GraphicRaycaster))]
public class CameraSwitcher_U : MonoBehaviour, IPointerClickHandler
{
    public Camera mainCamera;
    public Camera minimapCamera;
    public RawImage minimapImage;
    public RenderTexture mainCameraTexture;
    public RenderTexture minimapTexture;

    public GameObject numeros, simbolos;
    public TMPro.TMP_Text textoVista, textoMarcas, textoDetalle;
    public ThirdPersonCameraHybrid_U orbita;
    public Vector2 dimensionesTablero;

    DiscoMinimapa_U mascaraMiniatura;

    Vector3 centroDados, posicionCenitalPrevia;
    float semianchoDados;
    internal bool MostrandoTirada => semianchoDados > 0f;

    internal void EncuadrarDados(Vector3 centro, float semiancho)
    {
        centroDados = centro;
        semianchoDados = semiancho;
        if (minimapCamera) posicionCenitalPrevia = minimapCamera.transform.position;
        if (orbita) orbita.EncuadrarDados(centro, semiancho);
    }

    internal void VolverDeLaTirada()
    {
        if (MostrandoTirada && minimapCamera) minimapCamera.transform.position = posicionCenitalPrevia;
        semianchoDados = 0f;
        if (orbita) orbita.VolverDeLaTirada();
    }

    public bool VistaSuperior { get; private set; }
    public Camera CamaraEnPantalla => VistaSuperior ? minimapCamera : mainCamera;

    void Awake()
    {
        if (minimapImage)
        {
            minimapImage.raycastTarget = true;
            mascaraMiniatura = minimapImage.GetComponentInParent<DiscoMinimapa_U>();
            // UGUI omite los filtros de gráficos padres que no reciben raycasts.
            if (mascaraMiniatura) mascaraMiniatura.raycastTarget = true;
        }
        if (dimensionesTablero == Vector2.zero && orbita && orbita.centroTablero)
            dimensionesTablero = orbita.limitesTablero;
        SetFullView(false);
    }

    void LateUpdate()
    {
        if (minimapCamera && dimensionesTablero.x > 0f && dimensionesTablero.y > 0f)
        {
            float ancho = dimensionesTablero.x / Mathf.Max(.01f, minimapCamera.aspect);
            float alto = VistaSuperior || !mascaraMiniatura
                ? Mathf.Max(dimensionesTablero.y, ancho)
                : new Vector2(ancho, dimensionesTablero.y).magnitude;
            minimapCamera.orthographicSize = alto * .555f;
            if (MostrandoTirada)
            {
                minimapCamera.transform.position = VistaSuperior
                    ? new Vector3(centroDados.x, posicionCenitalPrevia.y, centroDados.z) : posicionCenitalPrevia;
                if (VistaSuperior)
                    minimapCamera.orthographicSize = Mathf.Max(3.15f, (semianchoDados + .55f) / minimapCamera.aspect);
            }
        }
        if (textoDetalle && orbita)
            textoDetalle.SetText(VistaSuperior ? T("Ver ficha", "Ver peça", "View piece")
                : orbita.VistaCercana ? T("Alejar", "Afastar", "Zoom out") : T("Acercar ficha", "Aproximar peça", "Zoom in"));
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!minimapImage || eventData.button != PointerEventData.InputButton.Left) return;
        if (mascaraMiniatura && !mascaraMiniatura.IsRaycastLocationValid(eventData.position, eventData.enterEventCamera)) return;
        var receptor = eventData.pointerCurrentRaycast.gameObject;
        if (receptor && receptor.transform.IsChildOf(minimapImage.transform)) ToggleCameraView();
    }

    public void ToggleCameraView() => SetFullView(!VistaSuperior);

    static void MostrarEn(Camera camara, RenderTexture textura, bool enPantalla)
    {
        if (!camara) return;
        camara.targetTexture = enPantalla ? null : textura;
        camara.enabled = enPantalla || textura != null;
        if (enPantalla) camara.ResetAspect();
        else if (textura) camara.aspect = (float)textura.width / textura.height;
    }

    public void SetFullView(bool minimapFull)
    {
        VistaSuperior = minimapFull;
        MostrarEn(mainCamera, mainCameraTexture, !VistaSuperior);
        MostrarEn(minimapCamera, minimapTexture, VistaSuperior);
        if (minimapImage) minimapImage.texture = VistaSuperior ? mainCameraTexture : minimapTexture;
        ActualizarEtiquetas();
    }

    public void AlternarDetalle()
    {
        if (VistaSuperior) SetFullView(false);
        else if (orbita) orbita.AlternarDetalle();
    }

    public void AlternarMarcas()
    {
        if (!numeros || !simbolos) return;
        bool mostrarNumeros = !numeros.activeSelf;
        numeros.SetActive(mostrarNumeros);
        simbolos.SetActive(!mostrarNumeros);
        ActualizarEtiquetas();
    }

    public void ActualizarEtiquetas()
    {
        if (textoVista) textoVista.text = VistaSuperior ? T("Perspectiva", "Perspectiva", "Perspective")
            : T("Vista superior", "Vista de cima", "Top view");
        if (textoMarcas) textoMarcas.text = numeros && numeros.activeSelf ? T("Ver símbolos", "Ver símbolos", "Show symbols")
            : T("Ver números", "Ver números", "Show numbers");
    }
}
