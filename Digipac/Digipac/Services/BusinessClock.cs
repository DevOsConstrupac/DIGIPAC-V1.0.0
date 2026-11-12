namespace Digipac.Services;

/// <summary>Los instantes se guardan en UTC; los días operativos se calculan en la zona de negocio (Business:TimeZone).</summary>
public interface IBusinessClock
{
    TimeZoneInfo TimeZone { get; }

    DateTime UtcNow { get; }

    DateTime Now { get; }

    DateTime Today { get; }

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
