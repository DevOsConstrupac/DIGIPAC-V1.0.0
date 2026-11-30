namespace Digipac.DTOs
{
    public sealed class LoginResponse
    {
        public required string AccessToken { get; init; }
        public required string TokenType { get; init; }
        public required DateTime ExpiresAtUtc  { get; init; }
        public required string Username { get; init; }
        public required string Role { get; init; }

        /// <summary>Vida del token, aviso previo y límite de jornada de la sesión (el cliente renueva con actividad).</summary>
        public SessionPolicyResponse? Session { get; init; }

        /// <summary>Latidos del reloj checador.</summary>
        public TimeClockClientPolicy? TimeClock { get; init; }
    }
}
