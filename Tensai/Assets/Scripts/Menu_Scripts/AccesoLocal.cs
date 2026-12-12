using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Idioma;

public sealed class AccesoLocal : MonoBehaviour
{
    [SerializeField] MenuPrincipal menu;
    [SerializeField] TMP_InputField nombre, pin;
    [SerializeField] TMP_Text titulo, textoEntrar, textoAlternar, estado;
    [SerializeField] Button confirmar;
    bool registro, ocupado;
    int apertura;

    public bool Editando => nombre.isFocused || pin.isFocused;

    void Awake()
    {
        nombre.onSubmit.AddListener(_ => pin.ActivateInputField());
        pin.onSubmit.AddListener(_ => Confirmar());
    }

    public void Preparar()
    {
        registro = false;
        nombre.text = PerfilLocal.Nombre ?? "";
    }

    void OnEnable()
    {
        ocupado = false;
        pin.text = "";
        Traducir();
    }

    void OnDisable()
    {
        apertura++;
        pin.text = "";
    }

    public void Alternar()
    {
        if (ocupado) return;
        registro = !registro;
        pin.text = "";
        Traducir();
    }

    public void Traducir()
    {
        titulo.text = registro ? T("Crear perfil local", "Criar perfil local", "Create a local profile")
            : T("Iniciar sesión", "Iniciar sessão", "Sign in");
        textoEntrar.text = registro ? T("Crear perfil", "Criar perfil", "Create profile") : T("Entrar", "Entrar", "Sign in");
        textoAlternar.text = registro ? T("Ya tengo un perfil", "Já tenho um perfil", "I have a profile")
            : T("Crear un perfil", "Criar um perfil", "Create a profile");
        estado.text = T("Tu perfil y tus partidas se guardan en este dispositivo.",
            "O teu perfil e os teus jogos ficam neste dispositivo.", "Your profile and games are saved on this device.");
        confirmar.interactable = !ocupado;
    }

    public async void Confirmar()
    {
        if (ocupado) return;
        string alias = nombre.text.Trim().Normalize(), codigo = pin.text;
        if (!PerfilLocal.NombreValido(alias))
        {
            estado.text = T("Usa de 2 a 20 letras, números, espacios, guiones o guiones bajos.",
                "Usa 2 a 20 letras, números, espaços, hífenes ou sublinhados.", "Use 2–20 letters, numbers, spaces, hyphens or underscores.");
            nombre.ActivateInputField();
            return;
        }
        if (!PerfilLocal.PinValido(codigo))
        {
            estado.text = T("El PIN debe tener de 4 a 8 dígitos.", "O PIN deve ter 4 a 8 dígitos.", "Enter a PIN of 4–8 digits.");
            pin.ActivateInputField();
            return;
        }
        int intento = apertura;
        bool Visible() => this && isActiveAndEnabled && intento == apertura;
        ocupado = true;
        confirmar.interactable = false;
        estado.text = T("Un momento…", "Um momento…", "One moment…");
        try
        {
            var resultado = await PerfilLocal.Acceder(alias, codigo, registro, Visible);
            if (!Visible()) return;
            pin.text = "";
            if (resultado == PerfilLocal.Resultado.Correcto) menu.EntrarConPerfil();
            else estado.text = resultado == PerfilLocal.Resultado.YaExiste
                ? T("Ese nombre ya tiene un perfil.", "Esse nome já tem um perfil.", "A profile already uses this name.")
                : T("Revisa el nombre y el PIN.", "Confirma o nome e o PIN.", "Check the name and PIN.");
        }
        catch (Exception e)
        {
            if (Visible()) estado.text = T("No se pudo abrir el perfil local.", "Não foi possível abrir o perfil local.", "Could not open the local profile.");
            Debug.LogWarning("Perfil local: " + e.GetType().Name);
        }
        finally
        {
            if (Visible()) { ocupado = false; confirmar.interactable = true; }
        }
    }
}
