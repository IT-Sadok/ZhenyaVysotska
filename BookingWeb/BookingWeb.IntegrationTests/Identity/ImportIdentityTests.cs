using BookingWeb.Application.Common.Interfaces;
using BookingWeb.Application.Import.Identity;
using BookingWeb.Domain.Constants;
using BookingWeb.Infrastructure.Persistence;
using BookingWeb.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;

namespace BookingWeb.IntegrationTests.Identity;

public sealed class ImportIdentityTests : ApiTestBase
{
    private const string ImportPassword = "Imported123!";

    private const string UserNameIndex = "UserNameIndex";

    private static readonly HashSet<string> PerUserColumns =
    [
        nameof(IdentityUser<Guid>.Id),
        nameof(IdentityUser<Guid>.UserName),
        nameof(IdentityUser<Guid>.NormalizedUserName),
        nameof(IdentityUser<Guid>.Email),
        nameof(IdentityUser<Guid>.NormalizedEmail),
        nameof(IdentityUser<Guid>.PasswordHash),
        nameof(IdentityUser<Guid>.SecurityStamp),
        nameof(IdentityUser<Guid>.ConcurrencyStamp)
    ];

    public ImportIdentityTests(ApiFactory factory) : base(factory)
    {

    }

    [Fact]
    public async Task ImportedUser_ShouldLogInWithDefaultPasswordAsHost_WhenStagedAndSaved()
    {
        await ImportUsersAsync("anna@import.test");

        var auth = await LoginAsync("anna@import.test", ImportPassword);

        TestJwt.ReadRoles(auth.AccessToken).ShouldBe([Roles.Host]);
    }

    [Fact]
    public async Task ImportedUser_ShouldMatchRegisteredUser_WhenIdentityColumnsAreCompared()
    {
        await RegisterAsync("native@test.com", Roles.Host);
        await ImportUsersAsync("imported@test.com");

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var native = await db.Users.AsNoTracking().SingleAsync(user => user.Email == "native@test.com");
        var imported = await db.Users.AsNoTracking().SingleAsync(user => user.Email == "imported@test.com");

        foreach (var property in typeof(IdentityUser<Guid>).GetProperties())
        {
            var nativeValue = property.GetValue(native);
            var importedValue = property.GetValue(imported);

            if (PerUserColumns.Contains(property.Name))
            {
                (importedValue is null).ShouldBe(nativeValue is null, $"{property.Name}: filled for one user only");
            }
            else
            {
                importedValue.ShouldBe(nativeValue, property.Name);
            }
        }

        imported.UserName.ShouldBe(imported.Email);
        imported.NormalizedUserName.ShouldBe(imported.NormalizedEmail);
    }

    [Fact]
    public async Task PrepareImportUsers_ShouldProduceDifferentHashes_WhenPasswordIsTheSame()
    {
        await ImportUsersAsync("first@import.test", "second@import.test");

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hashes = await db.Users
            .Where(user => user.Email!.EndsWith("@import.test"))
            .Select(user => user.PasswordHash)
            .ToListAsync();

        hashes.Count.ShouldBe(2);
        hashes.Distinct().Count().ShouldBe(2);
    }

    [Fact]
    public void PrepareImportUsers_ShouldReturnHandlesInInputOrder_WhenHashingInParallel()
    {
        var requests = Enumerable.Range(1, 50)
            .Select(i => new ImportUserRequest(Guid.NewGuid(), $"user{i}@import.test"))
            .ToList();

        using var scope = Factory.Services.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        var prepared = identity.PrepareImportUsers(requests, ImportPassword);

        prepared.Select(user => user.UserId).ShouldBe(requests.Select(request => request.UserId));
    }

    [Fact]
    public void PrepareImportUsers_ShouldReturnEmptyList_WhenNoUsersGiven()
    {
        using var scope = Factory.Services.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        var prepared = identity.PrepareImportUsers([], ImportPassword);

        prepared.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void PrepareImportUsers_ShouldThrow_WhenDefaultPasswordIsBlank(string password)
    {
        using var scope = Factory.Services.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        Should.Throw<ArgumentException>(() =>
            identity.PrepareImportUsers([new ImportUserRequest(Guid.CreateVersion7(), "a@import.test")], password));
    }

    [Fact]
    public async Task GetExistingEmailsAsync_ShouldReturnCallerSpelling_WhenEmailIsTakenInDifferentCase()
    {
        await RegisterAsync("Anna.Koval@Mail.com");

        using var scope = Factory.Services.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        var existing = await identity.GetExistingEmailsAsync(["anna.koval@MAIL.COM", "free@mail.com"]);

        existing.ShouldBe(["anna.koval@MAIL.COM"]);
    }

    [Fact]
    public async Task GetExistingEmailsAsync_ShouldReturnEmptySet_WhenNoEmailsGiven()
    {
        using var scope = Factory.Services.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        var existing = await identity.GetExistingEmailsAsync([]);

        existing.ShouldBeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldViolateUserNameIndex_WhenImportedEmailBelongsToRegisteredUser()
    {
        await RegisterAsync("taken@test.com");

        using var scope = Factory.Services.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var prepared = identity.PrepareImportUsers(
            [new ImportUserRequest(Guid.CreateVersion7(), "TAKEN@test.com")], ImportPassword);
        identity.StageImportUsers(prepared);

        var exception = await Should.ThrowAsync<DbUpdateException>(() => unitOfWork.SaveChangesAsync());

        var pgException = exception.InnerException.ShouldBeOfType<PostgresException>();
        pgException.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
        pgException.ConstraintName.ShouldBe(UserNameIndex);
    }

    [Fact]
    public async Task StageImportUsers_ShouldStageSameUserAgain_WhenChangeTrackerWasClearedAfterFailedSave()
    {
        await RegisterAsync("taken@test.com");

        using var scope = Factory.Services.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var freshUserId = Guid.CreateVersion7();
        var prepared = identity.PrepareImportUsers(
            [
                new ImportUserRequest(freshUserId, "fresh@import.test"),
                new ImportUserRequest(Guid.CreateVersion7(), "taken@test.com")
            ],
            ImportPassword);
        identity.StageImportUsers(prepared);
        await Should.ThrowAsync<DbUpdateException>(() => unitOfWork.SaveChangesAsync());

        db.ChangeTracker.Clear();
        identity.StageImportUsers([prepared.Single(user => user.UserId == freshUserId)]);
        await unitOfWork.SaveChangesAsync();

        var auth = await LoginAsync("fresh@import.test", ImportPassword);
        TestJwt.ReadRoles(auth.AccessToken).ShouldBe([Roles.Host]);
    }

    private async Task ImportUsersAsync(params string[] emails)
    {
        using var scope = Factory.Services.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var requests = emails
            .Select(email => new ImportUserRequest(Guid.CreateVersion7(), email))
            .ToList();

        identity.StageImportUsers(identity.PrepareImportUsers(requests, ImportPassword));
        await unitOfWork.SaveChangesAsync();
    }
}
