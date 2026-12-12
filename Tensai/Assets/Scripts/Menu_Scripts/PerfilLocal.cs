using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>El perfil activo sólo dura esta sesión. Las partidas de invitados conservan su clave original.</summary>
public static class PerfilLocal
{
    const string Prefijo = "Tensai.Perfiles.";
    const int Iteraciones = 120000;
    public static string Nombre { get; private set; }
    static string id;
    public static string ClavePartidas => id == null ? "Tensai.Local.PartidasCompletadas" : Prefijo + id + ".Partidas";

    [Serializable]
    sealed class Registro { public string nombre, sal, verificador; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void EntrarComoInvitado()
    {
        Nombre = null;
        id = null;
    }

    public static bool NombreValido(string nombre)
    {
        if (nombre.Length < 2 || nombre.Length > 20) return false;
        foreach (char c in nombre)
            if (!char.IsLetterOrDigit(c) && c != ' ' && c != '-' && c != '_') return false;
        return true;
    }

    public static bool PinValido(string pin)
    {
        if (pin.Length < 4 || pin.Length > 8) return false;
        foreach (char c in pin) if (c < '0' || c > '9') return false;
        return true;
    }

    public enum Resultado { Correcto, YaExiste, CredencialesIncorrectas, Cancelado }

    public static async Task<Resultado> Acceder(string nombre, string pin, bool crear, Func<bool> sigueAbierto)
    {
        using var sha = SHA256.Create();
        string clave = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(nombre.ToUpperInvariant())));
        string registroPrevio = PlayerPrefs.GetString(Prefijo + clave, "");
        if (crear && registroPrevio.Length > 0) return Resultado.YaExiste;
        if (!crear && registroPrevio.Length == 0) return Resultado.CredencialesIncorrectas;

        var registro = crear ? new Registro { nombre = nombre } : JsonUtility.FromJson<Registro>(registroPrevio);
        if (registro == null) return Resultado.CredencialesIncorrectas;
        byte[] sal;
        if (crear)
        {
            sal = new byte[16];
            using var azar = RandomNumberGenerator.Create();
            azar.GetBytes(sal);
            registro.sal = Convert.ToBase64String(sal);
        }
        else sal = Convert.FromBase64String(registro.sal);

        byte[] Derivar()
        {
            using var derivador = new Rfc2898DeriveBytes(pin, sal, Iteraciones, HashAlgorithmName.SHA256);
            return derivador.GetBytes(32);
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        byte[] firma = Derivar();
#else
        byte[] firma = await Task.Run(Derivar);
#endif
        if (!sigueAbierto()) return Resultado.Cancelado;
        if (crear)
        {
            registro.verificador = Convert.ToBase64String(firma);
            PlayerPrefs.SetString(Prefijo + clave, JsonUtility.ToJson(registro));
            PlayerPrefs.Save();
        }
        else if (!CryptographicOperations.FixedTimeEquals(firma, Convert.FromBase64String(registro.verificador)))
            return Resultado.CredencialesIncorrectas;

        id = clave;
        Nombre = registro.nombre;
        return Resultado.Correcto;
    }
}
