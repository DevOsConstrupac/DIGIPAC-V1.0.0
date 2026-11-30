namespace Digipac.Services;

/// <summary>
/// Configuración SMTP efectiva. Se lee de <c>Email:Smtp</c> y, clave por clave, de <c>Smtp</c> (nombre que se usaba en
/// algunas guías). Un valor vacío cuenta como no configurado. Nunca expone la contraseña.
/// </summary>
public sealed record SmtpSettings(
    string? Host,
    int Port,
    bool EnableSsl,
    string? User,
    string? Password,
    string? From,
    string? PickupDirectory,
    IReadOnlyList<string> Problems,
    IReadOnlyList<string> Hints)
{
    public const string Section = "Email:Smtp";
    public const string LegacySection = "Smtp";
    public const int DefaultPort = 587;

    public bool HasHost => Host is not null;
    public bool HasCredentials => User is not null && Password is not null;

    /// <summary>Hay servidor y nada impide intentar el envío (los problemas bloqueantes van en <see cref="Problems"/>).</summary>
    public bool CanSendReal => HasHost && Problems.Count == 0;

    public bool IsGmail => Host is { } host && host.EndsWith("gmail.com", StringComparison.OrdinalIgnoreCase);

    /// <summary>Remitente efectivo: From o, si falta, el usuario autenticado.</summary>
    public string? EffectiveFrom => From ?? User;

    public static SmtpSettings Load(IConfiguration configuration)
    {
        var primary = configuration.GetSection(Section);
        var legacy = configuration.GetSection(LegacySection);
        string? Read(string key) => Clean(primary[key]) ?? Clean(legacy[key]);

        var host = Read("Host");
        var portText = Read("Port");
        var sslText = Read("EnableSsl");
        var user = Read("User");
        var password = Read("Password");
        var from = Read("From");
        var problems = new List<string>();
        var hints = new List<string>();

        var port = DefaultPort;
        if (portText is not null && (!int.TryParse(portText, out port) || port is < 1 or > 65535))
        {
            problems.Add($"Email:Smtp:Port «{portText}» no es un puerto válido.");
            port = DefaultPort;
        }

        var ssl = true;
        if (sslText is not null && !bool.TryParse(sslText, out ssl))
        {
            problems.Add($"Email:Smtp:EnableSsl «{sslText}» debe ser true o false.");
            ssl = true;
        }

        // Gmail muestra la contraseña de aplicación en bloques («abcd efgh ijkl mnop»); con espacios el login falla.
        var gmail = host?.EndsWith("gmail.com", StringComparison.OrdinalIgnoreCase) == true;
        if (gmail && password is not null && password.Contains(' '))
        {
            password = password.Replace(" ", string.Empty);
            hints.Add("Se quitaron los espacios de la contraseña de aplicación de Gmail.");
        }

        if (host is not null)
        {
            if (port == 465)
            {
                problems.Add("El puerto 465 (SSL implícito) no es compatible con el cliente SMTP de .NET: usa 587 con EnableSsl=true (STARTTLS).");
            }

            if (user is not null && password is null)
            {
                problems.Add("Falta Email:Smtp:Password (con Gmail, una contraseña de aplicación de 16 caracteres).");
            }

            if (user is null && password is not null)
            {
                problems.Add("Falta Email:Smtp:User: la contraseña no sirve sin el usuario.");
            }

            if (from is null && user is null)
            {
                problems.Add("Falta Email:Smtp:From (o Email:Smtp:User) para el remitente.");
            }

            if (gmail)
            {
                if (user is null) problems.Add("Gmail exige autenticación: indica Email:Smtp:User con la cuenta de Gmail.");
                if (!ssl) problems.Add("Gmail exige STARTTLS: EnableSsl debe ser true con el puerto 587.");
                if (password is not null && password.Length != 16)
                {
                    hints.Add("Gmail rechaza la contraseña normal de la cuenta: genera una contraseña de aplicación (16 letras) con la verificación en dos pasos activa.");
                }

                if (from is not null && user is not null && !string.Equals(from, user, StringComparison.OrdinalIgnoreCase))
                {
                    hints.Add("Gmail reescribe el remitente si From no es la cuenta autenticada o un alias verificado.");
                }
            }
        }
        else if (user is not null || password is not null || from is not null)
        {
            problems.Add("Hay usuario, contraseña o remitente SMTP pero falta Email:Smtp:Host: no se enviará ningún correo real.");
        }

        return new SmtpSettings(host, port, ssl, user, password, from, Read("PickupDirectory"), problems, hints);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Usuario enmascarado para diagnósticos (j***@gmail.com).</summary>
    public static string? Mask(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        var at = email.IndexOf('@');
        return at <= 1 ? "***" + (at >= 0 ? email[at..] : string.Empty) : email[0] + "***" + email[at..];
    }
}

/// <summary>
/// En desarrollo con <c>dotnet run</c> el <c>.env</c> de la raíz no se leía (solo docker-compose lo pasa como variables),
/// así que llenar SMTP_HOST, SMTP_USER… ahí no tenía efecto. Esto toma únicamente las claves SMTP_* de ese archivo y solo
/// para los valores que la configuración tiene vacíos: appsettings, user-secrets y variables de entorno siguen ganando.
/// </summary>
public static class DotEnvSmtp
{
    public static readonly IReadOnlyDictionary<string, string> KeyMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["SMTP_HOST"] = "Email:Smtp:Host",
        ["SMTP_PORT"] = "Email:Smtp:Port",
        ["SMTP_ENABLE_SSL"] = "Email:Smtp:EnableSsl",
        ["SMTP_USER"] = "Email:Smtp:User",
        ["SMTP_PASSWORD"] = "Email:Smtp:Password",
        ["SMTP_FROM"] = "Email:Smtp:From",
    };

    /// <summary>Busca el .env subiendo hasta 4 carpetas desde <paramref name="startDirectory"/>.</summary>
    public static string? Find(string startDirectory)
    {
        var directory = new DirectoryInfo(startDirectory);
        for (var depth = 0; directory is not null && depth <= 4; depth++, directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, ".env");
            if (File.Exists(candidate)) return candidate;
        }

        return null;
    }

    /// <summary>Claves de configuración que se completan desde el .env (nunca sobrescribe un valor ya presente).</summary>
    public static Dictionary<string, string?> Values(IEnumerable<string> lines, IConfiguration current)
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            if (line.StartsWith("export ", StringComparison.Ordinal)) line = line[7..].TrimStart();
            var equals = line.IndexOf('=');
            if (equals <= 0) continue;

            var key = line[..equals].Trim();
            if (!KeyMap.TryGetValue(key, out var target)) continue;
            var value = line[(equals + 1)..].Trim();
            if (value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[^1] == value[0]) value = value[1..^1];
            if (value.Length == 0 || !string.IsNullOrWhiteSpace(current[target])) continue;
            values[target] = value;
        }

        return values;
    }
}
