using UnityEngine;

public partial class MovePlayer_U
{
    private Vector3 escalaModelo;
    private Quaternion giroModelo;
    private MeshRenderer[] mallasModelo;
    private Material materialEfectos;
    private float tamanoActual = 1, tamanoDestino = 1, inicioCambio = 1, progresoCambio = 1;
    private float golpe = 1, mareo = 1;
    private float girarEnVuelo;
    private Vector3 ejeGiro = Vector3.right;
    private EfectosFicha_U pajaros;

    private void PrepararEfectosFicha()
    {
        if (!modelo) return;
        escalaModelo = modelo.localScale;
        giroModelo = modelo.localRotation;
        mallasModelo = modelo.GetComponentsInChildren<MeshRenderer>();
        if (mallasModelo.Length > 0) materialEfectos = mallasModelo[0].sharedMaterial;
    }

    internal void AjustarModelo(float tamano, bool animar)
    {
        if (!modelo) return;
        if (!animar)
        {
            tamanoActual = tamanoDestino = tamano;
            progresoCambio = 1;
            modelo.localScale = escalaModelo * tamano;
            return;
        }

        if (Mathf.Approximately(tamanoDestino, tamano)) return;
        inicioCambio = tamanoActual;
        tamanoDestino = tamano;
        progresoCambio = 0;
        Vector3 cima = CimaVisible();
        var centro = Vector3.Lerp(transform.position, cima, .45f);
        float radio = Mathf.Clamp((cima.y - transform.position.y) / Mathf.Max(.4f, tamanoActual) * .45f, .17f, .24f);
        EfectosFicha_U.Bocanada(centro, materialEfectos, radio);
    }

    internal Vector3 CimaVisible()
    {
        if (mallasModelo == null || mallasModelo.Length == 0)
            return transform.position + Vector3.up * .35f;

        Bounds limites = mallasModelo[0].bounds;
        for (int i = 1; i < mallasModelo.Length; i++)
            limites.Encapsulate(mallasModelo[i].bounds);
        return new Vector3(limites.center.x, limites.max.y, limites.center.z);
    }

    private void Aterrizaje(Vector3 suelo)
    {
        golpe = 0;
        EfectosFicha_U.Impacto(suelo, materialEfectos, tamanoDestino < 1 ? .20f : .30f);
    }

    private void PrepararCapirotazo(Vector3 direccion)
    {
        Vector3 eje = Vector3.Cross(Vector3.up, direccion);
        eje = eje.sqrMagnitude > .0001f ? eje.normalized : transform.right;
        ejeGiro = modelo && modelo.parent ? modelo.parent.InverseTransformDirection(eje) : eje;
        EfectosFicha_U.Destello(CimaVisible(), materialEfectos);
    }

    private void RecibirPisoton()
    {
        golpe = 0;
        EfectosFicha_U.Destello(CimaVisible(), materialEfectos);
        EmpezarMareo();
    }

    private void EmpezarMareo()
    {
        mareo = 0;
        if (pajaros) pajaros.Reiniciar();
        else pajaros = EfectosFicha_U.Mareo(this, materialEfectos);
    }

    private void LateUpdate()
    {
        if (!modelo || (progresoCambio >= 1 && golpe >= 1 && mareo >= 1 && girarEnVuelo == 0)) return;

        progresoCambio = Mathf.Clamp01(progresoCambio + Time.deltaTime / .24f);
        golpe = Mathf.Clamp01(golpe + Time.deltaTime / .22f);
        mareo = Mathf.Clamp01(mareo + Time.deltaTime / .48f);
        tamanoActual = Mathf.Lerp(inicioCambio, tamanoDestino, Mathf.SmoothStep(0, 1, progresoCambio));
        if (progresoCambio >= 1) tamanoActual = tamanoDestino;

        float compresion = .17f * Mathf.Cos(2 * Mathf.PI * golpe) * (1 - golpe);
        modelo.localScale = Vector3.Scale(escalaModelo * tamanoActual,
            new Vector3(1 + compresion * .5f, 1 - compresion, 1 + compresion * .5f));
        float inclinacion = 16 * Mathf.Sin(mareo * 5 * Mathf.PI) * (1 - mareo);
        modelo.localRotation = Quaternion.AngleAxis(girarEnVuelo, ejeGiro) * giroModelo * Quaternion.Euler(0, 0, inclinacion);
    }
}

/// <summary>Humo, polvo y pájaros modelados con el material de las miniaturas.</summary>
internal sealed class EfectosFicha_U : MonoBehaviour
{
    private const float DosPi = 2 * Mathf.PI;
    private enum Tipo { Polvo, Destello, Humo, Aves }

    private static Mesh chispaOro, chispaMenta, mota, ave, copo;
    private static Material materialSuave;
    private static readonly Vector3[] Lobulos =
    {
        new(0, .10f, 0), new(-.64f, .20f, .05f), new(.65f, .17f, -.18f),
        new(.03f, .11f, -.61f), new(-.12f, .19f, .58f), new(-.22f, .65f, -.24f),
        new(.40f, .48f, .31f)
    };
    private Transform[] elementos;
    private MovePlayer_U ficha;
    private float edad, duracion, radio;
    private Tipo tipo;

    private static EfectosFicha_U Emision(string nombre, Tipo tipo, Vector3 posicion, float duracion, float radio, int cantidad)
    {
        var efecto = new GameObject(nombre).AddComponent<EfectosFicha_U>();
        efecto.transform.position = posicion;
        efecto.tipo = tipo;
        efecto.duracion = duracion;
        efecto.radio = radio;
        efecto.elementos = new Transform[cantidad];
        return efecto;
    }

    internal static void Destello(Vector3 centro, Material material)
    {
        if (!material) return;
        if (!chispaOro)
        {
            chispaOro = Prisma(new Color32(255, 213, 95, 255));
            chispaMenta = Prisma(new Color32(159, 250, 221, 255));
        }

        var efecto = Emision("Destello mágico", Tipo.Destello, centro, .44f, .31f, 10);
        for (int i = 0; i < efecto.elementos.Length; i++)
            efecto.elementos[i] = Figura(efecto.transform, "Chispa", i % 2 == 0 ? chispaOro : chispaMenta, material);
        efecto.AnimarDestello(0);
    }

    internal static void Impacto(Vector3 suelo, Material material, float radio)
    {
        if (!material) return;
        if (!mota) mota = CrearCopo(new Color32(167, 138, 105, 255), new Color32(241, 220, 181, 255));

        var efecto = Emision("Polvo de aterrizaje", Tipo.Polvo, suelo + Vector3.up * .012f, .39f, radio, 9);
        for (int i = 0; i < efecto.elementos.Length; i++)
            efecto.elementos[i] = Figura(efecto.transform, "Nube de polvo", mota, MaterialSuave(material));
        efecto.AnimarPolvo(0);
    }

    internal static void Bocanada(Vector3 centro, Material material, float radio)
    {
        if (!material) return;
        if (!copo) copo = CrearCopo(new Color32(218, 225, 220, 255), new Color32(255, 253, 246, 255));

        var efecto = Emision("Bocanada de humo", Tipo.Humo, centro, .46f, radio, Lobulos.Length);
        for (int i = 0; i < efecto.elementos.Length; i++)
            efecto.elementos[i] = Figura(efecto.transform, "Copo", copo, MaterialSuave(material));
        efecto.AnimarHumo(0);
    }

    private static Material MaterialSuave(Material original)
    {
        if (!materialSuave)
        {
            materialSuave = new Material(original) { name = "Humo y polvo de las fichas" };
            if (materialSuave.HasProperty("_Relieve")) materialSuave.SetFloat("_Relieve", .38f);
        }
        return materialSuave;
    }

    internal static EfectosFicha_U Mareo(MovePlayer_U objetivo, Material material)
    {
        if (!material) return null;
        if (!ave) ave = CrearAve();
        var efecto = new GameObject("Pajaritos").AddComponent<EfectosFicha_U>();
        efecto.ficha = objetivo;
        efecto.tipo = Tipo.Aves;
        efecto.duracion = 1.85f;
        efecto.elementos = new Transform[3];
        for (int i = 0; i < efecto.elementos.Length; i++)
            efecto.elementos[i] = Figura(efecto.transform, "Pajarito", ave, material);
        efecto.AnimarAves();
        return efecto;
    }

    internal void Reiniciar() => edad = 0;

    private void LateUpdate()
    {
        edad += Time.deltaTime;
        float progreso = edad / duracion;
        if (progreso >= 1 || (tipo == Tipo.Aves && !ficha))
        {
            Destroy(gameObject);
            return;
        }

        switch (tipo)
        {
            case Tipo.Aves: AnimarAves(); break;
            case Tipo.Humo: AnimarHumo(progreso); break;
            case Tipo.Polvo: AnimarPolvo(progreso); break;
            case Tipo.Destello: AnimarDestello(progreso); break;
        }
    }

    private void AnimarDestello(float progreso)
    {
        float expansion = Mathf.Sin(progreso * Mathf.PI / 2);
        for (int i = 0; i < elementos.Length; i++)
        {
            float angulo = DosPi * i / elementos.Length;
            Vector3 direccion = new(Mathf.Cos(angulo), 0, Mathf.Sin(angulo));
            float alcance = radio * (.65f + (i % 3) * .17f);
            var pieza = elementos[i];
            pieza.localPosition = direccion * Mathf.Lerp(.035f, alcance, expansion) +
                Vector3.up * (Mathf.Sin(progreso * Mathf.PI) * .18f);
            pieza.localRotation = Quaternion.Euler(angulo * Mathf.Rad2Deg, 140 * progreso, 25 + 195 * progreso);
            float tamano = .058f * Mathf.Pow(1 - progreso, .85f);
            pieza.localScale = new Vector3(tamano, tamano * 1.48f, tamano);
        }
    }

    private void AnimarPolvo(float progreso)
    {
        float abierto = Mathf.Sin(Mathf.Clamp01(progreso * 1.25f) * Mathf.PI / 2);
        for (int i = 0; i < elementos.Length; i++)
        {
            float angulo = DosPi * i / elementos.Length + (i % 3) * .12f;
            var direccion = new Vector3(Mathf.Cos(angulo), 0, Mathf.Sin(angulo));
            float distancia = radio * Mathf.Lerp(.57f, .97f + (i % 3) * .15f, abierto);
            float salida = .28f + (i % 4) * .08f;
            float desvanecer = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(salida, 1, progreso));
            float tamano = radio * (.16f + .17f * abierto) * desvanecer;
            var nube = elementos[i];
            nube.localPosition = distancia * direccion + Vector3.up * (tamano * .47f + .037f * abierto);
            nube.localRotation = Quaternion.LookRotation(direccion);
            nube.localScale = new Vector3(tamano * 1.12f, tamano * .52f, tamano);
        }
    }

    private void AnimarHumo(float progreso)
    {
        float expansion = Mathf.SmoothStep(.28f, 1.17f, Mathf.Clamp01(progreso * 3.5f));
        for (int i = 0; i < elementos.Length; i++)
        {
            float salida = .40f + .05f * (i % 4);
            float desvanecer = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(salida, .98f, progreso));
            var copo = elementos[i];
            copo.localPosition = radio * (Lobulos[i] * expansion + Vector3.up * progreso * .46f);
            float escala = radio * expansion * desvanecer * (i == 0 ? .85f : .59f + .04f * (i % 3));
            copo.localScale = new Vector3(escala, escala * .84f, escala);
            copo.localRotation = Quaternion.Euler(i * 23, i * 57 + progreso * 34, i * 18);
        }
    }

    private void AnimarAves()
    {
        transform.position = ficha.CimaVisible() + Vector3.up * .105f;
        float aparicion = Mathf.Clamp01(edad / .12f) * Mathf.Clamp01((duracion - edad) / .26f);
        for (int i = 0; i < elementos.Length; i++)
        {
            float giro = edad * 5.3f + i * DosPi / elementos.Length;
            float aleteo = Mathf.Sin(edad * 28 - i * 2);
            var pajaro = elementos[i];
            pajaro.localPosition = new Vector3(Mathf.Cos(giro) * .19f, .035f + .026f * aleteo,
                Mathf.Sin(giro) * .19f);
            var tangente = new Vector3(-Mathf.Sin(giro), 0, Mathf.Cos(giro));
            pajaro.localRotation = Quaternion.LookRotation(tangente) * Quaternion.Euler(8 * aleteo, 0, 19 * aleteo);
            pajaro.localScale = Vector3.one * (.145f * aparicion);
        }
    }

    private static Transform Figura(Transform padre, string nombre, Mesh malla, Material material)
    {
        var figura = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
        figura.transform.SetParent(padre, false);
        figura.GetComponent<MeshFilter>().sharedMesh = malla;
        var renderer = figura.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        return figura.transform;
    }

    private static Mesh Prisma(Color32 color) => Malla(new[]
    {
        Vector3.up, Vector3.down, Vector3.right * .49f, Vector3.forward * .49f,
        Vector3.left * .49f, Vector3.back * .49f
    }, new[] { 0, 3, 2, 0, 4, 3, 0, 5, 4, 0, 2, 5, 1, 2, 3, 1, 3, 4, 1, 4, 5, 1, 5, 2 },
        new[] { color, color, color, color, color, color });

    private static Mesh CrearCopo(Color32 sombra, Color32 blanco)
    {
        // Icosaedro redondeado en una sola subdivisión para conservar el acabado de baja geometría.
        const float phi = 1.618034f;
        var baseVertices = new[]
        {
            new Vector3(-1, phi, 0), new Vector3(1, phi, 0), new Vector3(-1, -phi, 0), new Vector3(1, -phi, 0),
            new Vector3(0, -1, phi), new Vector3(0, 1, phi), new Vector3(0, -1, -phi), new Vector3(0, 1, -phi),
            new Vector3(phi, 0, -1), new Vector3(phi, 0, 1), new Vector3(-phi, 0, -1), new Vector3(-phi, 0, 1)
        };
        var caras = new[]
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };
        var vertices = new Vector3[caras.Length * 4];
        var indices = new int[vertices.Length];
        var colores = new Color32[vertices.Length];
        int salida = 0;

        void Cara(Vector3 a, Vector3 b, Vector3 c)
        {
            vertices[salida] = a;
            vertices[salida + 1] = b;
            vertices[salida + 2] = c;
            for (int i = 0; i < 3; i++)
            {
                colores[salida] = Color32.Lerp(sombra, blanco, .55f + vertices[salida].y * .35f);
                indices[salida] = salida;
                salida++;
            }
        }

        for (int i = 0; i < caras.Length; i += 3)
        {
            Vector3 a = baseVertices[caras[i]].normalized;
            Vector3 b = baseVertices[caras[i + 1]].normalized;
            Vector3 c = baseVertices[caras[i + 2]].normalized;
            Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
            Cara(a, ab, ca);
            Cara(b, bc, ab);
            Cara(c, ca, bc);
            Cara(ab, bc, ca);
        }
        var malla = Malla(vertices, indices, colores);
        malla.normals = vertices;
        return malla;
    }

    private static Mesh CrearAve()
    {
        var vertices = new[]
        {
            new Vector3(0, .23f, .16f), new Vector3(.25f, 0, .03f), new Vector3(0,-.22f,.06f),
            new Vector3(-.25f, 0, .03f), new Vector3(0,.05f,-.58f), new Vector3(0,.08f,.54f),
            new Vector3(0,.07f,.77f), new Vector3(-.89f,.22f,-.35f), new Vector3(.89f,.22f,-.35f),
            new Vector3(-.38f,.11f,.21f), new Vector3(.38f,.11f,.21f)
        };
        var crema = new Color32(255, 239, 181, 255);
        var ala = new Color32(183, 248, 223, 255);
        var oro = new Color32(249, 173, 65, 255);
        var triangulos = new[]
        {
            0,5,1, 0,1,4, 0,4,3, 0,3,5, 2,1,5, 2,4,1, 2,3,4, 2,5,3,
            5,3,6, 5,6,1, 2,6,3, 2,1,6, 3,7,9, 3,9,7, 1,10,8, 1,8,10
        };
        return Malla(vertices, triangulos, new[] { crema, crema, crema, crema, ala, crema, oro, ala, ala, ala, ala });
    }

    private static Mesh Malla(Vector3[] vertices, int[] triangulos, Color32[] colores)
    {
        var malla = new Mesh { vertices = vertices, triangles = triangulos, colors32 = colores };
        malla.RecalculateNormals();
        return malla;
    }
}
