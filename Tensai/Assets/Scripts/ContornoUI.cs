using UnityEngine;
using UnityEngine.UI;

/// <summary>Dibuja un único contorno antialias sobre un Image y conserva sus estados de uGUI.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(Image))]
public sealed class ContornoUI : BaseMeshEffect
{
    public enum Forma { Superficie, Aro, Flecha }

    [SerializeField] Forma forma;
    [Tooltip("Con cero se usa la mitad del lado menor para dibujar un círculo o una cápsula.")]
    [SerializeField, Min(0)] float radio;
    [SerializeField, Min(0)] float grosor = 1.35f;
    [SerializeField] Color tinta = new Color32(132, 143, 149, 255);

    public void Configurar(float radio, float grosor, Color tinta, Forma forma = Forma.Superficie)
    {
        this.radio = radio;
        this.grosor = grosor;
        this.tinta = tinta;
        this.forma = forma;
        graphic.SetVerticesDirty();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        PrepararLienzo();
    }

    protected override void OnCanvasHierarchyChanged()
    {
        base.OnCanvasHierarchyChanged();
        PrepararLienzo();
    }

    void PrepararLienzo()
    {
        var lienzo = graphic ? graphic.canvas : null;
        const AdditionalCanvasShaderChannels canales = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
        if (lienzo && (lienzo.additionalShaderChannels & canales) != canales)
            lienzo.additionalShaderChannels |= canales;
    }

    public override void ModifyMesh(VertexHelper malla)
    {
        if (!IsActive()) return;
        var rect = graphic.GetPixelAdjustedRect();
        var vertice = UIVertex.simpleVert;
        if (malla.currentVertCount > 0) malla.PopulateUIVertex(ref vertice, 0);
        else vertice.color = graphic.color;
        malla.Clear();
        if (rect.width <= 0 || rect.height <= 0) return;

        var mitad = rect.size * .5f;
        float maximo = Mathf.Min(mitad.x, mitad.y);
        vertice.uv1 = new Vector4(mitad.x, mitad.y, radio > 0 ? Mathf.Min(radio, maximo) : maximo, grosor);
        vertice.uv2 = QualitySettings.activeColorSpace == ColorSpace.Linear ? tinta.linear : tinta;

        // El quad incluye el píxel de cobertura exterior incluso al reducir el lienzo.
        var extremo = mitad + Vector2.one * 3f;
        void Esquina(float x, float y)
        {
            vertice.position = rect.center + new Vector2(x, y);
            vertice.uv0 = new Vector4(x, y, (int)forma, 0);
            malla.AddVert(vertice);
        }
        Esquina(-extremo.x, -extremo.y);
        Esquina(-extremo.x, extremo.y);
        Esquina(extremo.x, extremo.y);
        Esquina(extremo.x, -extremo.y);
        malla.AddTriangle(0, 1, 2);
        malla.AddTriangle(2, 3, 0);
    }
}
