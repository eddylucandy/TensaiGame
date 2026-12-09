using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Cámara orbital del participante activo, también mientras la perspectiva se muestra en el minimapa.</summary>
[RequireComponent(typeof(Camera))]
public class ThirdPersonCameraHybrid_U : MonoBehaviour
{
    public Transform target;
    [Min(.1f)] public float distance = 3.25f;
    public float height = .24f;
    [Min(0f)] public float focusBlendTime = .12f;

    public bool allowUserOrbit = true;
    public float rotationSpeed = .2f;
    public float minPitch = 9f;
    public float maxPitch = 77f;
    public bool followHorizontalOnly = true;

    [Min(.1f)] public float targetTravelSpeed = 8f;
    [Min(.001f)] public float targetArriveThreshold = .05f;

    public Transform centroTablero;
    public Vector2 limitesTablero = new Vector2(18.56f, 20.92f);
    [Range(.55f, 1.8f)] public float zoom = 1f;

    private Camera cam;
    private Vector3 centroDados;
    private float semianchoDados;

    internal void EncuadrarDados(Vector3 centro, float semiancho)
    {
        centroDados = centro;
        semianchoDados = semiancho;
    }

    internal void VolverDeLaTirada() => semianchoDados = 0f;

    private float currentX, currentY, nivelCasilla;
    private Vector3 focusPoint;
    private Vector2 ultimaPosicion;
    private bool arrastrando;

    public bool IsTraveling { get; private set; }
    public static bool IsCameraDragging { get; private set; }
    public bool VistaCercana => zoom < .8f;

    void Awake()
    {
        cam = GetComponent<Camera>();
        currentX = transform.eulerAngles.y;
        currentY = Mathf.Clamp(Mathf.DeltaAngle(0f, transform.eulerAngles.x), minPitch, maxPitch);
        if (target) SetTarget(target, false);
    }

    void OnDisable() => TerminarArrastre();

    public void SetUserControl(bool enabled)
    {
        allowUserOrbit = enabled;
        if (!enabled) TerminarArrastre();
    }

    public void AlternarDetalle() => zoom = VistaCercana ? 1f : .55f;

    void TerminarArrastre()
    {
        arrastrando = false;
        IsCameraDragging = false;
    }

    void Update()
    {
        // La cámara continúa siguiendo el turno en la miniatura, pero sólo la vista 3D grande recibe gestos.
        if (semianchoDados > 0f || !allowUserOrbit || !cam.enabled || cam.targetTexture || !target)
        {
            TerminarArrastre();
            return;
        }

        var eventos = EventSystem.current;
        if (Input.touchCount > 1)
        {
            TerminarArrastre();
            if (Input.touchCount != 2) return;
            Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
            if (eventos && (eventos.IsPointerOverGameObject(a.fingerId) || eventos.IsPointerOverGameObject(b.fingerId))) return;
            float previa = Vector2.Distance(a.position - a.deltaPosition, b.position - b.deltaPosition);
            float actual = Vector2.Distance(a.position, b.position);
            if (previa > 1f && actual > 1f) zoom = Mathf.Clamp(zoom * previa / actual, .55f, 1.8f);
            return;
        }

        bool inicio, pulsado, sobreUI;
        Vector2 posicion;
        if (Input.touchCount == 1)
        {
            Touch t = Input.GetTouch(0);
            inicio = t.phase == TouchPhase.Began;
            pulsado = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
            sobreUI = eventos && eventos.IsPointerOverGameObject(t.fingerId);
            posicion = t.position;
        }
        else
        {
            inicio = Input.GetMouseButtonDown(0);
            pulsado = Input.GetMouseButton(0);
            sobreUI = eventos && eventos.IsPointerOverGameObject();
            posicion = Input.mousePosition;
            if (!sobreUI)
                zoom = Mathf.Clamp(zoom * Mathf.Exp(-.13f * Input.mouseScrollDelta.y), .55f, 1.8f);
        }

        if (!pulsado) { TerminarArrastre(); return; }
        if (inicio && !sobreUI)
        {
            arrastrando = true;
            ultimaPosicion = posicion;
        }
        if (!arrastrando) return;
        Vector2 delta = posicion - ultimaPosicion;
        ultimaPosicion = posicion;
        IsCameraDragging = true;
        currentX = Mathf.Repeat(currentX + delta.x * rotationSpeed, 360f);
        currentY = Mathf.Clamp(currentY - delta.y * rotationSpeed, minPitch, maxPitch);
    }

    Vector3 PuntoDeMira(Transform ficha, bool horizontal)
    {
        Vector3 punto = ficha.position;
        if (horizontal) punto.y = nivelCasilla;
        return punto;
    }

    void LateUpdate()
    {
        if (semianchoDados > 0f && !cam.targetTexture)
        {
            var angulo = Quaternion.Euler(47f, 15f, 0f);
            float anchoVisible = Mathf.Tan(.5f * cam.fieldOfView * Mathf.Deg2Rad) * cam.aspect;
            float distancia = Mathf.Max(6.25f, (semianchoDados + .65f) / Mathf.Max(.05f, anchoVisible));
            Vector3 mirada = centroDados + Vector3.up * .64f;
            transform.SetPositionAndRotation(mirada - angulo * Vector3.forward * distancia, angulo);
            return;
        }
        if (!target) return;
        if (!IsTraveling)
        {
            Vector3 destino = PuntoDeMira(target, followHorizontalOnly);
            float mezcla = focusBlendTime > 0f ? 1f - Mathf.Exp(-Time.deltaTime / focusBlendTime) : 1f;
            focusPoint = Vector3.Lerp(focusPoint, destino, mezcla);
        }

        Quaternion rotacion = Quaternion.Euler(currentY, currentX, 0f);
        if (centroTablero)
        {
            Vector3 mirada = focusPoint + Vector3.up * height;
            transform.SetPositionAndRotation(mirada - (rotacion * Vector3.forward) * (distance * zoom), rotacion);
        }
        else
        {
            transform.position = focusPoint + rotacion * new Vector3(0f, height, -distance * zoom);
            transform.LookAt(focusPoint + Vector3.up * 1.5f);
        }
    }

    public void SetTarget(Transform newTarget, bool smooth = true)
    {
        if (!newTarget) return;
        target = newTarget;
        nivelCasilla = newTarget.position.y;
        if (!smooth) focusPoint = newTarget.position;
    }

    public IEnumerator FocusTo(Transform newTarget, float? travelSpeedOverride = null, bool? keepHorizontalOnly = null)
    {
        if (!newTarget) yield break;
        SetTarget(newTarget);
        IsTraveling = true;
        bool horizontal = keepHorizontalOnly ?? followHorizontalOnly;
        float velocidad = Mathf.Max(.1f, travelSpeedOverride ?? targetTravelSpeed);
        while (newTarget && target == newTarget)
        {
            Vector3 destino = PuntoDeMira(newTarget, horizontal);
            focusPoint = Vector3.MoveTowards(focusPoint, destino, velocidad * Time.deltaTime);
            if ((focusPoint - destino).sqrMagnitude <= targetArriveThreshold * targetArriveThreshold)
            {
                focusPoint = destino;
                break;
            }
            yield return null;
        }
        IsTraveling = false;
    }
}
