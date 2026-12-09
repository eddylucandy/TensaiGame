using UnityEngine;

/// <summary>Representa en el centro del tablero las caras que ya resolvió el juego.</summary>
public sealed class LanzamientoDados_U : MonoBehaviour
{
    [SerializeField] GameObject modelo;
    [SerializeField] Sprite sombra;
    [SerializeField] CameraSwitcher_U vistas;

    const float Lado = .94f;
    const float Separacion = 1.68f;
    internal const float FinDelRebote = .74f;
    // Ejes locales del modelo de Blender, en orden de uno a seis.
    static readonly Vector3[] Caras = { Vector3.up, Vector3.forward, Vector3.left, Vector3.right, Vector3.back, Vector3.down };

    sealed class Dado
    {
        public Transform cuerpo;
        public SpriteRenderer contacto;
        public Vector3 salida, llegada, eje;
        public Quaternion reposo;
        public float vueltas, giroVertical, elevacion;
    }

    readonly Dado[] dados = new Dado[3];
    int activos;

    Dado CrearDado(int indice)
    {
        var cuerpo = Instantiate(modelo, transform).transform;
        cuerpo.name = $"Dado {indice + 1}";
        cuerpo.localScale = Vector3.one * Lado;

        var contacto = new GameObject($"Sombra del dado {indice + 1}").AddComponent<SpriteRenderer>();
        contacto.transform.SetParent(transform, false);
        contacto.transform.localRotation = Quaternion.Euler(90, 0, 0);
        contacto.sprite = sombra;
        return new Dado { cuerpo = cuerpo, contacto = contacto };
    }

    internal void Lanzar(int[] caras)
    {
        if (!modelo || caras.Length == 0) return;
        activos = caras.Length;
        for (int i = 0; i < activos; i++)
        {
            var dado = dados[i] ??= CrearDado(i);
            float calle = (i - (activos - 1) * .5f) * Separacion;
            dado.llegada = new Vector3(calle, .055f, (i % 2 == 0 ? .14f : -.14f) + Random.Range(-.05f, .05f));
            dado.salida = dado.llegada + new Vector3(-.38f, 0, Random.Range(-1.45f, -1.18f));
            float rumbo = Random.Range(-20f, 20f) + 90f * Random.Range(0, 4);
            dado.reposo = Quaternion.AngleAxis(rumbo, Vector3.up) * Quaternion.FromToRotation(Caras[caras[i] - 1], Vector3.up);
            dado.eje = new Vector3(.88f, .12f, Random.Range(-.52f, .27f)).normalized;
            dado.vueltas = Random.Range(390f, 515f);
            dado.giroVertical = Random.Range(-116f, 120f);
            dado.elevacion = Random.Range(.78f, 1.03f);
            dado.cuerpo.gameObject.SetActive(true);
            dado.contacto.gameObject.SetActive(true);
        }
        if (vistas) vistas.EncuadrarDados(transform.position, (activos - 1) * Separacion * .5f + 1.30f);
        Animar(0f);
    }

    internal void Animar(float progreso)
    {
        for (int i = 0; i < activos; i++)
        {
            var dado = dados[i];
            float desfase = .018f * i;
            float t = Mathf.Clamp01((progreso - desfase) / (FinDelRebote - desfase));
            float freno = (1 - t) * (1 - t);
            var giro = Quaternion.AngleAxis(-dado.vueltas * freno, dado.eje)
                     * Quaternion.AngleAxis(dado.giroVertical * freno, Vector3.up) * dado.reposo;
            float vuelo = Altura(t, dado.elevacion);
            Vector3 apoyo = Vector3.Lerp(dado.salida, dado.llegada, 1 - freno);

            // Altura de apoyo de un cubo biselado, también cuando aterriza sobre una arista.
            Vector3 vertical = Quaternion.Inverse(giro) * Vector3.up;
            float radio = Lado * (.045f + .455f * (Mathf.Abs(vertical.x) + Mathf.Abs(vertical.y) + Mathf.Abs(vertical.z)));
            dado.cuerpo.SetLocalPositionAndRotation(apoyo + Vector3.up * (radio + vuelo), giro);
            dado.contacto.transform.localPosition = apoyo;
            dado.contacto.transform.localScale = Vector3.one * (Lado * (1.23f + .26f * vuelo));
            dado.contacto.color = new Color(.12f, .105f, .08f, .33f / (1 + 2f * vuelo));
        }
    }

    internal int SumaVisible()
    {
        int total = 0;
        for (int i = 0; i < activos; i++)
        {
            Vector3 arriba = Quaternion.Inverse(dados[i].cuerpo.localRotation) * Vector3.up;
            int mejor = 0;
            for (int j = 1; j < Caras.Length; j++)
                if (Vector3.Dot(arriba, Caras[j]) > Vector3.Dot(arriba, Caras[mejor])) mejor = j;
            total += mejor + 1;
        }
        return total;
    }

    static float Altura(float t, float elevacion)
    {
        if (t < .49f)
        {
            float f = t / .49f;
            return .51f * (1 - f) + 4 * elevacion * f * (1 - f);
        }
        if (t < .79f)
        {
            float f = (t - .49f) / .30f;
            return 1.22f * f * (1 - f);
        }
        float ultimo = (t - .79f) / .21f;
        return .33f * ultimo * (1 - ultimo);
    }

    internal void Recoger()
    {
        if (activos == 0) return;
        for (int i = 0; i < activos; i++)
        {
            dados[i].cuerpo.gameObject.SetActive(false);
            dados[i].contacto.gameObject.SetActive(false);
        }
        activos = 0;
        if (vistas) vistas.VolverDeLaTirada();
    }

    void OnDisable() => Recoger();
}
