using BookingWeb.Application.Common.Interfaces;
using BookingWeb.Domain.Constants;
using BookingWeb.Infrastructure.Persistence;
using BookingWeb.Infrastructure.Persistence.Configurations;
using BookingWeb.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shouldly;

namespace BookingWeb.IntegrationTests.Persistence;

public sealed class ExternalIdTests : ApiTestBase
{
    private const string Source = "rogy";
    private const string OtherSource = "kopyta";

    public ExternalIdTests(ApiFactory factory) : base(factory)
    {
        
    }

    [Fact]
    public async Task GetUserIdsByExternalIdsAsync_ShouldReturnOnlyProfilesOfRequestedSource_WhenIdsOverlapAcrossSources()
    {
        var first = await CreateHostWithExternalIdAsync("first@test.com", Source, "h-1");
        var second = await CreateHostWithExternalIdAsync("second@test.com", Source, "h-2");
        await CreateHostWithExternalIdAsync("other@test.com", OtherSource, "h-3");

        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();

        var result = await repository.GetUserIdsByExternalIdsAsync(Source, ["h-1", "h-2", "h-3", "missing"]);

        result.Count.ShouldBe(2);
        result["h-1"].ShouldBe(first);
        result["h-2"].ShouldBe(second);
    }

    [Fact]
    public async Task GetByExternalIdAsync_ShouldReturnProfileOnly_WhenBothSourceAndIdMatch()
    {
        var userId = await CreateHostWithExternalIdAsync("first@test.com", Source, "h-1");

        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();

        var result = await repository.GetByExternalIdAsync(Source, "h-1");
        var resultFromOtherSource = await repository.GetByExternalIdAsync(OtherSource, "h-1");

        result.ShouldNotBeNull();
        result.UserId.ShouldBe(userId);
        resultFromOtherSource.ShouldBeNull();
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldAllowSameExternalId_WhenSourcesDiffer()
    {
        var first = await CreateHostWithExternalIdAsync("first@test.com", Source, "h-1");
        var second = await CreateHostWithExternalIdAsync("second@test.com", OtherSource, "h-1");

        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();

        var fromFirstSource = await repository.GetByExternalIdAsync(Source, "h-1");
        var fromOtherSource = await repository.GetByExternalIdAsync(OtherSource, "h-1");

        fromFirstSource.ShouldNotBeNull();
        fromFirstSource.UserId.ShouldBe(first);
        fromOtherSource.ShouldNotBeNull();
        fromOtherSource.UserId.ShouldBe(second);
    }

    [Fact]
    public async Task SaveChangesAsync_ShouldThrowDbUpdateException_WhenSourceAndIdDuplicate()
    {
        await CreateHostWithExternalIdAsync("first@test.com", Source, "h-1");

        var exception =
            await Should.ThrowAsync<DbUpdateException>(() =>
                CreateHostWithExternalIdAsync("second@test.com", Source, "h-1"));

        var pgException = exception.InnerException.ShouldBeOfType<PostgresException>();
        pgException.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
        pgException.ConstraintName.ShouldBe(UserProfileConfiguration.ExternalReferenceIndex);
    }

    [Fact]
    public async Task GetByExternalIdAsync_ShouldReturnListingOnly_WhenBothSourceAndIdMatch()
    {
        var listingId = await CreateListingWithExternalIdAsync("host@test.com", Source, "l-1");

        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IListingRepository>();

        var result = await repository.GetByExternalIdAsync(Source, "l-1");
        var resultFromOtherSource = await repository.GetByExternalIdAsync(OtherSource, "l-1");

        result.ShouldNotBeNull();
        result.Id.ShouldBe(listingId);
        resultFromOtherSource.ShouldBeNull();
    }

    [Fact]
    public async Task GetExistingExternalIdsAsync_ShouldReturnOnlyMatchingIds_WhenFilteredBySource()
    {
        await CreateListingWithExternalIdAsync("first@test.com", Source, "l-1");
        await CreateListingWithExternalIdAsync("second@test.com", Source, "l-2");
        await CreateListingWithExternalIdAsync("other@test.com", OtherSource, "l-3");

        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IListingRepository>();

        var result = await repository.GetExistingExternalIdsAsync(Source, ["l-1", "l-2", "l-3", "missing"]);

        result.ShouldBe(["l-1", "l-2"], ignoreOrder: true);
    }

    [Fact]
    public async Task GetExistingExternalIdsAsync_ShouldIncludeDeactivatedListings_WhenListingIsInactive()
    {
        var listingId = await CreateListingWithExternalIdAsync("host@test.com", Source, "l-1");

        using var arrangeScope = Factory.Services.CreateScope();
        var db = arrangeScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var unitOfWork = arrangeScope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var listing = await db.Listings.SingleAsync(l => l.Id == listingId);
        listing.Deactivate();
        await unitOfWork.SaveChangesAsync();

        using var scope = Factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IListingRepository>();

        var result = await repository.GetExistingExternalIdsAsync(Source, ["l-1"]);

        result.ShouldBe(["l-1"]);
    }

    private async Task<Guid> CreateHostWithExternalIdAsync(string email, string source, string externalId)
    {
        await RegisterAsync(email, Roles.Host);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var profiles = scope.ServiceProvider.GetRequiredService<IUserProfileRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var userId = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
        var profile = (await profiles.GetByUserIdAsync(userId))!;

        profile.SetExternalReference(source, externalId);
        await unitOfWork.SaveChangesAsync();

        return userId;
    }

    private async Task<Guid> CreateListingWithExternalIdAsync(string email, string source, string externalId)
    {
        var host = await CreateUserClientAsync(email, Roles.Host);
        var listingDto = await CreateListingAsync(host);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var listings = scope.ServiceProvider.GetRequiredService<IListingRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var userId = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();

        var listing = (await listings.GetByIdForHostAsync(listingDto.Id, userId))!;

        listing.SetExternalReference(source, externalId);
        await unitOfWork.SaveChangesAsync();

        return listing.Id;
    }
}