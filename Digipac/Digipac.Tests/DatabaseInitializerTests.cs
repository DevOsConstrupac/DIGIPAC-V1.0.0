using System.Data.Common;
using Digipac.Data;
using Digipac.Models;
using Digipac.Security;
using Digipac.Tests.TestSupport;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests;

public sealed class DatabaseInitializerTests : IDisposable
{
    private readonly TestHarness _harness = new();
    private readonly PasswordHasher<AuthUser> _hasher = new();

    public void Dispose() => _harness.Dispose();

    private Task<bool> SeedAsync(BootstrapUserOptions options) =>
        DataSeeder.SeedAsync(_harness.Db, _hasher, options, NullLogger.Instance, TestHarness.NowUtc, TestHarness.Ct);

    private static BootstrapUserOptions Options(string password = "Una-Clave-Larga-1", string username = "it@digipac.com") =>
        new(username, username.Contains('@') ? username : null, password, PasswordIsDefault: false);

    [Fact]
    public async Task Running_the_seeder_twice_creates_a_single_IT_user()
    {
        Assert.True(await SeedAsync(Options()));
        Assert.False(await SeedAsync(Options()));

        var users = await _harness.Db.AuthUsers.AsNoTracking().ToListAsync(TestHarness.Ct);
        var user = Assert.Single(users);
        Assert.Equal("it@digipac.com", user.Username);
        Assert.Equal("it@digipac.com", user.Email);
        Assert.Equal(AppRoles.IT, user.Role);
        Assert.True(user.IsActive);
        Assert.Equal(PasswordVerificationResult.Success, _hasher.VerifyHashedPassword(user, user.PasswordHash, "Una-Clave-Larga-1"));
    }

    [Fact]
    public async Task A_restart_never_overwrites_a_password_that_was_already_changed()
    {
        await SeedAsync(Options("Clave-Original-2026"));

        var user = await _harness.Db.AuthUsers.SingleAsync(TestHarness.Ct);
        user.PasswordHash = _hasher.HashPassword(user, "Clave-Cambiada-Por-IT");
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        Assert.False(await SeedAsync(Options("Otra-Clave-Configurada")));

        var reloaded = await _harness.Db.AuthUsers.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.Equal(PasswordVerificationResult.Success, _hasher.VerifyHashedPassword(reloaded, reloaded.PasswordHash, "Clave-Cambiada-Por-IT"));
    }

    [Fact]
    public async Task A_deactivated_bootstrap_account_is_not_recreated_nor_reactivated()
    {
        await SeedAsync(Options());
        var user = await _harness.Db.AuthUsers.SingleAsync(TestHarness.Ct);
        user.IsActive = false;
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        _harness.Db.ChangeTracker.Clear();

        Assert.False(await SeedAsync(Options()));

        var reloaded = await _harness.Db.AuthUsers.AsNoTracking().SingleAsync(TestHarness.Ct);
        Assert.False(reloaded.IsActive);
    }

    [Fact]
    public async Task No_bootstrap_user_when_an_active_IT_account_already_exists()
    {
        _harness.Db.AuthUsers.Add(new AuthUser { Id = "existing", Username = "jefe.sistemas", Role = AppRoles.IT, IsActive = true, PasswordHash = "x" });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        Assert.False(await SeedAsync(Options()));
        Assert.Equal(1, await _harness.Db.AuthUsers.CountAsync(TestHarness.Ct));
    }

    [Theory]
    [InlineData(AppRoles.Administrator)]
    [InlineData(AppRoles.Direction)]
    public async Task Bootstrap_IT_user_is_created_when_only_read_only_executives_exist(string role)
    {
        _harness.Db.AuthUsers.Add(new AuthUser { Id = "existing", Username = "gerencia", Role = role, IsActive = true, PasswordHash = "x" });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        Assert.True(await SeedAsync(Options()));
        Assert.False(await SeedAsync(Options()));
        Assert.Equal(1, await _harness.Db.AuthUsers.CountAsync(item => item.Role == AppRoles.IT, TestHarness.Ct));
    }

    [Fact]
    public async Task Bootstrap_user_is_created_when_only_operational_users_exist()
    {
        _harness.Db.AuthUsers.Add(new AuthUser { Id = "seller", Username = "vendedor1", Role = AppRoles.Sales, IsActive = true, PasswordHash = "x" });
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);

        Assert.True(await SeedAsync(Options()));
        Assert.False(await SeedAsync(Options()));
        Assert.Equal(1, await _harness.Db.AuthUsers.CountAsync(item => item.Role == AppRoles.IT, TestHarness.Ct));
    }

    [Fact]
    public void Bootstrap_options_fall_back_to_the_documented_defaults()
    {
        var options = BootstrapUserOptions.FromConfiguration(new ConfigurationBuilder().Build());

        Assert.Equal(BootstrapUserOptions.DefaultUsername, options.Username);
        Assert.Equal(BootstrapUserOptions.DefaultUsername, options.Email);
        Assert.Equal(BootstrapUserOptions.DefaultPassword, options.Password);
        Assert.True(options.PasswordIsDefault);
        Assert.True(options.Password.Length >= Digipac.Services.PasswordResetService.MinPasswordLength);
    }

    [Fact]
    public void Bootstrap_options_come_from_configuration_or_environment()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Auth:BootstrapUser:Username"] = "  soporte  ",
            ["Auth:BootstrapUser:Email"] = "soporte@construpac.com",
            ["Auth:BootstrapUser:Password"] = "Clave-Desde-Variable"
        }).Build();

        var options = BootstrapUserOptions.FromConfiguration(configuration);

        Assert.Equal("soporte", options.Username);
        Assert.Equal("soporte@construpac.com", options.Email);
        Assert.Equal("Clave-Desde-Variable", options.Password);
        Assert.False(options.PasswordIsDefault);
    }

    [Fact]
    public async Task Startup_retries_connection_errors_until_the_database_answers()
    {
        var attempts = 0;
        var result = await DatabaseInitializer.RetryAsync(_ =>
        {
            attempts++;
            return attempts < 3 ? throw new FakeDbException() : Task.FromResult("ok");
        }, new DatabaseInitializer.StartupRetryOptions(5, TimeSpan.FromMilliseconds(1)), NullLogger.Instance, TestHarness.Ct);

        Assert.Equal("ok", result);
        Assert.Equal(3, attempts);
    }

    [Fact]
    public async Task Startup_gives_up_after_the_configured_attempts()
    {
        var attempts = 0;
        await Assert.ThrowsAsync<FakeDbException>(() => DatabaseInitializer.RetryAsync(_ =>
        {
            attempts++;
            throw new FakeDbException();
        }, new DatabaseInitializer.StartupRetryOptions(3, TimeSpan.FromMilliseconds(1)), NullLogger.Instance, TestHarness.Ct));

        Assert.Equal(3, attempts);
    }

    [Fact]
    public async Task Startup_does_not_retry_errors_that_are_not_about_the_connection()
    {
        var attempts = 0;
        await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseInitializer.RetryAsync(_ =>
        {
            attempts++;
            throw new InvalidOperationException("Migración inválida");
        }, new DatabaseInitializer.StartupRetryOptions(5, TimeSpan.FromMilliseconds(1)), NullLogger.Instance, TestHarness.Ct));

        Assert.Equal(1, attempts);
        Assert.True(DatabaseInitializer.IsTransient(new InvalidOperationException("envoltura", new FakeDbException())));
    }

    private sealed class FakeDbException() : DbException("SQL Server aún no acepta conexiones");
}
