namespace LOGAPI_CON.Services;

/// <summary>
/// Reloj de negocio. Los instantes se guardan siempre en UTC; los días operativos (fecha de ruta,
/// fecha programada, reagendado, "hoy") se calculan en la zona horaria de la operación
/// (America/Merida, UTC-6 sin horario de verano), sin depender de la zona del servidor.
/// </summary>
public interface IBusinessClock
{
    TimeZoneInfo TimeZone { get; }

    DateTime UtcNow { get; }

    /// <summary>Fecha y hora actual en la zona de negocio (Kind = Unspecified).</summary>
    DateTime Now { get; }

    /// <summary>Día actual en la zona de negocio (00:00, Kind = Unspecified).</summary>
    DateTime Today { get; }

    /// <summary>
    /// Día de calendario de negocio para un valor recibido del cliente: un instante UTC/local se
    /// convierte a la zona de negocio; un valor sin zona ("2026-11-08" / "2026-11-08T00:00:00")
    /// ya es un día de calendario y solo se trunca.
    /// </summary>
    DateTime ToBusinessDate(DateTime value);
}

public sealed class BusinessClock : IBusinessClock
{
    public const string DefaultTimeZoneId = "America/Merida";
    private const string WindowsTimeZoneId = "Central Standard Time (Mexico)";

    private readonly TimeProvider _time;

    public BusinessClock(IConfiguration configuration, TimeProvider time, ILogger<BusinessClock> logger)
    {
        _time = time;
        TimeZone = Resolve(configuration["Business:TimeZone"], logger);
    }

    public TimeZoneInfo TimeZone { get; }

    public DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

    public DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(UtcNow, TimeZone);

    public DateTime Today => Now.Date;

    public DateTime ToBusinessDate(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => TimeZoneInfo.ConvertTimeFromUtc(value, TimeZone).Date,
        DateTimeKind.Local => TimeZoneInfo.ConvertTimeFromUtc(value.ToUniversalTime(), TimeZone).Date,
        _ => DateTime.SpecifyKind(value.Date, DateTimeKind.Unspecified)
    };

    private static TimeZoneInfo Resolve(string? configuredId, ILogger logger)
    {
        // .NET resuelve ids IANA también en Windows (ICU); el id de Windows es respaldo.
        foreach (var id in new[] { configuredId, DefaultTimeZoneId, WindowsTimeZoneId })
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id.Trim());
            }
            catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                logger.LogWarning("Zona horaria {TimeZoneId} no disponible en el servidor.", id);
            }
        }

        // Mérida no usa horario de verano desde 2022: UTC-6 fijo es equivalente.
        logger.LogWarning("Se usará UTC-06 fijo como zona horaria de negocio.");
        return TimeZoneInfo.CreateCustomTimeZone("UTC-06 Construpac", TimeSpan.FromHours(-6), "UTC-06", "UTC-06");
    }
}
