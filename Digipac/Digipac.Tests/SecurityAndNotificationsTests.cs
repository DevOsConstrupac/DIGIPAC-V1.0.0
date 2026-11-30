using System.Reflection;
using System.Security.Claims;
using Digipac.Controllers;
using Digipac.Errors;
using Digipac.Models;
using Digipac.Notifications;
using Digipac.Security;
using Digipac.Services;
using Digipac.Tests.TestSupport;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Digipac.Tests;

public sealed class PasswordRecoveryTests : IDisposable
{
    private const string OldPassword = "Construpac-2026-old";
    private readonly TestHarness _harness = new();
    private readonly PasswordHasher<AuthUser> _hasher = new();
    private readonly CapturingSender _sender = new();

    public void Dispose() => _harness.Dispose();

    private PasswordResetService Service(IBusinessClock? clock = null) => new(
        _harness.Db, _hasher, _sender, clock ?? _harness.Clock,
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Auth:PasswordReset:ResetUrl"] = "https://logistica.construpac.com/reset-password",
            ["Auth:PasswordReset:TokenMinutes"] = "30",
        }).Build(),
        NullLogger<PasswordResetService>.Instance);

    private async Task<AuthUser> AddUserAsync(string username, string? email, bool active = true)
    {
        var user = new AuthUser { Id = $"id-{username}", Username = username, Role = AppRoles.Sales, Email = email, IsActive = active };
        user.PasswordHash = _hasher.HashPassword(user, OldPassword);
        _harness.Db.AuthUsers.Add(user);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return user;
    }

    private static string TokenOf(string link) => link[(link.IndexOf("#token=", StringComparison.Ordinal) + 7)..];

    [Fact]
    public async Task Emailed_link_resets_the_password_once_and_only_its_hash_is_stored()
    {
        var user = await AddUserAsync("vendedor1", "vendedor1@construpac.com");

        await Service().RequestAsync(" VENDEDOR1@construpac.com ", "10.0.0.5", TestHarness.Ct);

        var (to, link, expires) = Assert.Single(_sender.Sent);
        Assert.Equal(user.Username, to);
        Assert.StartsWith("https://logistica.construpac.com/reset-password#token=", link);
        Assert.Equal(TestHarness.NowUtc.AddMinutes(30), expires);

        var token = TokenOf(link);
        Assert.True(token.Length >= 43); // 32 bytes en Base64Url
        var stored = Assert.Single(_harness.Db.PasswordResetTokens);
        Assert.Equal(PasswordResetService.HashToken(token), stored.TokenHash);
        Assert.NotEqual(token, stored.TokenHash);

        var info = await Service().ValidateAsync(token, TestHarness.Ct);
        Assert.Equal("vendedor1", info.Username);

        await Service().ResetAsync(token, "NuevaClave-2026x", TestHarness.Ct);

        var saved = await _harness.Db.AuthUsers.SingleAsync(item => item.Id == user.Id, TestHarness.Ct);
        Assert.NotEqual(PasswordVerificationResult.Failed, _hasher.VerifyHashedPassword(saved, saved.PasswordHash, "NuevaClave-2026x"));
        Assert.Equal(PasswordVerificationResult.Failed, _hasher.VerifyHashedPassword(saved, saved.PasswordHash, OldPassword));

        var reused = await Assert.ThrowsAsync<BadRequestException>(() => Service().ResetAsync(token, "OtraClave-2026yy", TestHarness.Ct));
        Assert.Equal("auth.reset_invalid_token", reused.ErrorCode);
    }

    [Fact]
    public async Task Unknown_or_inactive_accounts_get_no_email_no_token_and_no_ticket()
    {
        await AddUserAsync("baja", "baja@construpac.com", active: false);

        await Service().RequestAsync("no-existe", null, TestHarness.Ct);
        await Service().RequestAsync("baja", null, TestHarness.Ct);

        Assert.Empty(_sender.Sent);
        Assert.Empty(_harness.Db.PasswordResetTokens);
        Assert.Empty(_harness.Db.Tickets);
    }

    [Fact]
    public async Task Accounts_without_email_open_a_single_access_ticket_for_IT()
    {
        var user = await AddUserAsync("chofer7", email: null);

        await Service().RequestAsync("chofer7", "10.0.0.9", TestHarness.Ct);
        await Service().RequestAsync("chofer7", "10.0.0.9", TestHarness.Ct);

        var ticket = Assert.Single(_harness.Db.Tickets);
        Assert.Equal(PasswordResetService.TicketTitlePrefix + "chofer7", ticket.Title);
        Assert.Equal(TicketCategories.Access, ticket.Category);
        Assert.Equal(user.Id, ticket.ReportedByUserId);
        Assert.Equal(2, ticket.OccurrenceCount);
        Assert.StartsWith("TK-", ticket.TicketCode);
        Assert.Empty(_harness.Db.PasswordResetTokens);
        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public async Task A_new_link_invalidates_the_previous_one_and_links_expire()
    {
        var user = await AddUserAsync("almacen2", email: null);
        var first = await Service().IssueLinkAsync(user, "it-1", TestHarness.Ct);
        var second = await Service().IssueLinkAsync(user, "it-1", TestHarness.Ct);

        await Assert.ThrowsAsync<BadRequestException>(() => Service().ValidateAsync(TokenOf(first.Link), TestHarness.Ct));
        Assert.Equal("almacen2", (await Service().ValidateAsync(TokenOf(second.Link), TestHarness.Ct)).Username);

        var later = new BusinessClock(new ConfigurationBuilder().Build(),
            new FixedTimeProvider(TestHarness.NowUtc.AddMinutes(31)), NullLogger<BusinessClock>.Instance);
        await Assert.ThrowsAsync<BadRequestException>(() => Service(later).ResetAsync(TokenOf(second.Link), "NuevaClave-2026x", TestHarness.Ct));
    }

    [Theory]
    [InlineData("corta1", "auth.reset_weak_password")] // menos de 12
    [InlineData("SoloLetrasSinNumeros", "auth.reset_weak_password")] // sin dígitos
    [InlineData("almacen2-clave-2026", "auth.reset_weak_password")] // contiene el usuario
    [InlineData(OldPassword, "auth.reset_same_password")] // igual a la actual
    public async Task Rejects_weak_passwords_without_consuming_the_link(string password, string code)
    {
        var user = await AddUserAsync("almacen2", email: null);
        var link = await Service().IssueLinkAsync(user, "it-1", TestHarness.Ct);

        var error = await Assert.ThrowsAsync<BadRequestException>(() => Service().ResetAsync(TokenOf(link.Link), password, TestHarness.Ct));

        Assert.Equal(code, error.ErrorCode);
        Assert.Equal("almacen2", (await Service().ValidateAsync(TokenOf(link.Link), TestHarness.Ct)).Username);
    }

    [Fact]
    public async Task Repeated_self_requests_within_two_minutes_send_a_single_email()
    {
        await AddUserAsync("ventas9", "ventas9@construpac.com");

        await Service().RequestAsync("ventas9", null, TestHarness.Ct);
        await Service().RequestAsync("ventas9", null, TestHarness.Ct);

        Assert.Single(_sender.Sent);
    }

    [Fact]
    public async Task Email_delivery_failure_falls_back_to_an_IT_ticket()
    {
        await AddUserAsync("ventas3", "ventas3@construpac.com");
        _sender.Fail = true;

        await Service().RequestAsync("ventas3", null, TestHarness.Ct);

        Assert.Single(_harness.Db.Tickets);
    }

    private sealed class CapturingSender : IPasswordResetSender
    {
        public List<(string Username, string Link, DateTime ExpiresAtUtc)> Sent { get; } = [];
        public bool Fail { get; set; }

        public bool CanDeliver(AuthUser user) => !string.IsNullOrWhiteSpace(user.Email);

        public Task SendAsync(AuthUser user, string link, DateTime expiresAtUtc, CancellationToken cancellationToken)
        {
            if (Fail)
                throw new InvalidOperationException("SMTP caído");

            Sent.Add((user.Username, link, expiresAtUtc));
            return Task.CompletedTask;
        }
    }
}

public sealed class RbacPolicyTests
{
    private static readonly AuthorizationOptions Options = Build();

    private static AuthorizationOptions Build()
    {
        var options = new AuthorizationOptions();
        AppPolicies.Configure(options);
        return options;
    }

    private static IEnumerable<string> RolesOf(string policy) =>
        Options.GetPolicy(policy)!.Requirements.OfType<RolesAuthorizationRequirement>().Single().AllowedRoles;

    private static bool HasPolicy(MemberInfo member, string policy) =>
        member.GetCustomAttributes<AuthorizeAttribute>().Any(attribute => attribute.Policy == policy);

    [Theory]
    [InlineData(AppRoles.Sales, AppPolicies.SalesModule, true)]
    [InlineData(AppRoles.Sales, AppPolicies.SalesHistory, true)]
    [InlineData(AppRoles.Sales, AppPolicies.MaterialCatalogRead, true)]
    [InlineData(AppRoles.Sales, AppPolicies.InventoryRead, true)]
    [InlineData(AppRoles.Sales, AppPolicies.PriceListRead, true)]
    [InlineData(AppRoles.Sales, AppPolicies.PriceListWrite, false)]
    [InlineData(AppRoles.Sales, AppPolicies.InventoryWrite, false)]
    [InlineData(AppRoles.Sales, AppPolicies.LogisticsBoard, false)]
    [InlineData(AppRoles.Sales, AppPolicies.ItSupport, false)]
    [InlineData(AppRoles.Supervisor, AppPolicies.LogisticsBoard, true)]
    [InlineData(AppRoles.Supervisor, AppPolicies.CanPlanRoutes, true)]
    [InlineData(AppRoles.Supervisor, AppPolicies.SalesModule, false)]
    [InlineData(AppRoles.Supervisor, AppPolicies.SalesHistory, false)]
    [InlineData(AppRoles.Supervisor, AppPolicies.InventoryRead, false)]
    [InlineData(AppRoles.Inventory, AppPolicies.InventoryRead, true)]
    [InlineData(AppRoles.Inventory, AppPolicies.InventoryWrite, false)]
    [InlineData(AppRoles.Warehouse, AppPolicies.InventoryWrite, false)]
    [InlineData(AppRoles.Warehouse, AppPolicies.MaterialCatalogRead, true)]
    [InlineData(AppRoles.Purchasing, AppPolicies.InventoryWrite, false)]
    [InlineData(AppRoles.Driver, AppPolicies.LogisticsBoard, false)]
    [InlineData(AppRoles.Administrator, AppPolicies.ItSupport, true)]
    [InlineData(AppRoles.Administrator, AppPolicies.CanManageUsers, true)]
    [InlineData(AppRoles.Administrator, AppPolicies.ItSupportManage, false)]
    [InlineData(AppRoles.Administrator, AppPolicies.CanCreateUsers, false)]
    [InlineData(AppRoles.Direction, AppPolicies.ItSupport, false)]
    [InlineData(AppRoles.Direction, AppPolicies.CanManageUsers, false)]
    public void Role_matrix(string role, string policy, bool allowed) => Assert.Equal(allowed, RolesOf(policy).Contains(role));

    private static readonly string[] ReadPolicies =
    [
        AppPolicies.SalesModule, AppPolicies.SalesHistory, AppPolicies.InventoryRead, AppPolicies.MaterialCatalogRead,
        AppPolicies.LogisticsBoard, AppPolicies.PurchasingModule, AppPolicies.PriceListRead,
    ];

    private static readonly string[] WritePolicies =
    [
        AppPolicies.InventoryWrite, AppPolicies.PriceListWrite, AppPolicies.WorkflowBulkActions, AppPolicies.ItSupportManage,
        AppPolicies.CanCreateUsers, AppPolicies.CanChangeUserRoles, AppPolicies.CanChangeUserStatus, AppPolicies.CanResetPasswords,
    ];

    [Fact]
    public void IT_has_every_policy()
    {
        // Excepciones: autorizar líneas de crédito y facturas de proveedor de excepción es del dueño (Dirección) o
        // Administración, nunca de IT.
        string[] ownerApprovals = [AppPolicies.CreditLineApproval, AppPolicies.PayablesApproval];
        foreach (var policy in AppPolicies.Roles.Keys.Where(policy => !ownerApprovals.Contains(policy)))
        {
            Assert.True(RolesOf(policy).Contains(AppRoles.IT), $"IT sin acceso a {policy}");
        }

        foreach (var policy in ownerApprovals)
        {
            Assert.Equal([AppRoles.Administrator, AppRoles.Direction], RolesOf(policy));
        }
    }

    [Theory]
    [InlineData(AppRoles.Administrator)]
    [InlineData(AppRoles.Direction)]
    public void Executive_roles_see_every_operational_and_commercial_module_but_hold_no_write_policy(string role)
    {
        foreach (var policy in ReadPolicies)
        {
            Assert.True(RolesOf(policy).Contains(role), $"{role} sin visibilidad en {policy}");
        }

        foreach (var policy in WritePolicies)
        {
            Assert.False(RolesOf(policy).Contains(role), $"{role} no debe tener {policy}");
        }
    }

    [Fact]
    public void Write_policies_are_exclusive_to_IT()
    {
        foreach (var policy in WritePolicies)
        {
            Assert.Equal([AppRoles.IT], RolesOf(policy));
        }
    }

    [Fact]
    public void Stock_writes_stay_with_IT_and_the_material_catalog_is_edited_by_IT_and_Inventory()
    {
        Assert.Equal([AppRoles.IT], RolesOf(AppPolicies.InventoryWrite));
        Assert.True(HasPolicy(typeof(InventoryController).GetMethod(nameof(InventoryController.Adjust))!, AppPolicies.InventoryWrite));
        Assert.True(HasPolicy(typeof(MaterialImportController), AppPolicies.InventoryWrite));

        Assert.Equal([AppRoles.IT, AppRoles.Inventory], RolesOf(AppPolicies.MaterialCatalogWrite));
        var catalogWrites = new (Type Controller, string Action)[]
        {
            (typeof(MaterialsController), nameof(MaterialsController.Create)),
            (typeof(MaterialsController), nameof(MaterialsController.Update)),
            (typeof(MaterialsController), nameof(MaterialsController.MarkObsolete)),
            (typeof(MaterialsController), nameof(MaterialsController.Reactivate)),
            (typeof(ImportsController), nameof(ImportsController.ImportMaterials)),
            (typeof(InventoryToolsController), nameof(InventoryToolsController.BulkDelete)),
        };

        foreach (var (controller, action) in catalogWrites)
        {
            Assert.True(HasPolicy(controller.GetMethod(action)!, AppPolicies.MaterialCatalogWrite), $"{controller.Name}.{action}");
        }
    }

    [Fact]
    public void Module_controllers_use_their_policies()
    {
        Assert.True(HasPolicy(typeof(SalesController), AppPolicies.SalesModule));
        Assert.True(HasPolicy(typeof(InventoryController), AppPolicies.InventoryRead));
        Assert.True(HasPolicy(typeof(MaterialsController), AppPolicies.MaterialCatalogRead));
        Assert.True(HasPolicy(typeof(OrdersController).GetMethod(nameof(OrdersController.GetLogisticsBoard))!, AppPolicies.LogisticsBoard));
        // GET /api/Orders/history (paginado); la otra sobrecarga es la bitácora de estatus de un pedido.
        var history = typeof(OrdersController).GetMethods()
            .Single(method => method.Name == nameof(OrdersController.GetHistory) && method.GetParameters()[0].Name == "page");
        Assert.True(HasPolicy(history, AppPolicies.SalesHistory));
    }

    [Theory]
    [InlineData(AppRoles.IT, AppRoles.Administrator, true)]
    [InlineData(AppRoles.IT, AppRoles.Direction, true)]
    [InlineData(AppRoles.IT, AppRoles.IT, true)]
    [InlineData(AppRoles.Direction, AppRoles.IT, false)]
    [InlineData(AppRoles.Direction, AppRoles.Sales, false)]
    [InlineData(AppRoles.Administrator, AppRoles.Sales, false)]
    [InlineData(AppRoles.Administrator, AppRoles.Administrator, false)]
    [InlineData(AppRoles.Sales, AppRoles.Sales, false)]
    [InlineData(AppRoles.IT, "Owner", false)]
    public void Only_IT_manages_accounts(string actor, string target, bool allowed)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, actor)], "test"));
        Assert.Equal(allowed, RoleHierarchy.CanAssign(principal, target));
    }
}

public sealed class NotificationTrayTests : IDisposable
{
    private readonly TestHarness _harness = new();
    private NotificationService Service => new(_harness.Db, null!, NullLogger<NotificationService>.Instance);

    public void Dispose() => _harness.Dispose();

    private async Task<WorkflowNotification> AddAsync(string userId, int orderId)
    {
        if (!await _harness.Db.AuthUsers.AnyAsync(user => user.Id == userId, TestHarness.Ct))
        {
            _harness.Db.AuthUsers.Add(new AuthUser { Id = userId, Username = userId, PasswordHash = "x", Role = AppRoles.Logistics });
        }

        var notification = new WorkflowNotification
        {
            RecipientUserId = userId, Module = "Orders", EntityType = NotificationService.OrderEntity, EntityId = orderId,
            Title = $"Pedido #{orderId}", Message = "Tienes una tarea nueva", Link = $"/orders/{orderId}",
            Department = AppRoles.Logistics, CreatedAtUtc = TestHarness.NowUtc.AddMinutes(orderId),
        };
        _harness.Db.Notifications.Add(notification);
        await _harness.Db.SaveChangesAsync(TestHarness.Ct);
        return notification;
    }

    [Fact]
    public async Task Reading_a_notification_removes_it_from_the_active_tray()
    {
        var first = await AddAsync("log-1", 1);
        await AddAsync("log-1", 2);

        await Service.MarkReadAsync("log-1", first.Id, TestHarness.Ct);
        var tray = await Service.GetForUserAsync("log-1", unreadOnly: false, take: 20, TestHarness.Ct);

        Assert.Equal([2], tray.Items.Select(item => item.EntityId));
        Assert.Equal(1, tray.UnreadCount);
        var kept = await _harness.Db.Notifications.SingleAsync(item => item.Id == first.Id, TestHarness.Ct);
        Assert.True(kept.IsRead);
        Assert.NotNull(kept.ReadAtUtc);
    }

    [Fact]
    public async Task Opening_the_order_dismisses_only_that_users_notices_for_it()
    {
        await AddAsync("log-1", 7);
        await AddAsync("log-1", 7);
        await AddAsync("log-1", 8);
        await AddAsync("log-2", 7);

        var dismissed = await Service.DismissForEntityAsync("log-1", NotificationService.OrderEntity, 7, TestHarness.Ct);

        Assert.Equal(2, dismissed);
        Assert.Equal([8], (await Service.GetForUserAsync("log-1", false, 20, TestHarness.Ct)).Items.Select(item => item.EntityId));
        Assert.Single((await Service.GetForUserAsync("log-2", false, 20, TestHarness.Ct)).Items);
    }
}
