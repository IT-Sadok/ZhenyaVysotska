using BookingWeb.Domain.Entities;
using Shouldly;

namespace BookingWeb.UnitTests.Domain;

public sealed class UserProfileTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void Create_ShouldSetNamesAndLeaveOptionalFieldsEmpty_WhenArgumentsAreValid()
    {
        var profile = UserProfile.Create(UserId, "Ivan", "Petrenko");

        profile.UserId.ShouldBe(UserId);
        profile.FirstName.ShouldBe("Ivan");
        profile.LastName.ShouldBe("Petrenko");
        profile.Bio.ShouldBeNull();
        profile.AvatarUrl.ShouldBeNull();
    }

    [Fact]
    public void Create_ShouldTrimNames_WhenNamesHaveSurroundingSpaces()
    {
        var profile = UserProfile.Create(UserId, "  Ivan  ", "  Petrenko  ");

        profile.FirstName.ShouldBe("Ivan");
        profile.LastName.ShouldBe("Petrenko");
    }

    [Fact]
    public void Create_ShouldThrow_WhenUserIdIsEmpty()
    {
        Should.Throw<ArgumentException>(() => UserProfile.Create(Guid.Empty, "Ivan", "Petrenko"));
    }

    [Fact]
    public void Create_ShouldReportUserIdAsParamName_WhenUserIdIsEmpty()
    {
        var exception = Should.Throw<ArgumentException>(() =>
            UserProfile.Create(Guid.Empty, "Ivan", "Petrenko"));

        exception.ParamName.ShouldBe("userId");
    }

    [Fact]
    public void Create_ShouldThrowArgumentNull_WhenFirstNameIsNull()
    {
        var exception = Should.Throw<ArgumentNullException>(() =>
            UserProfile.Create(UserId, null!, "Petrenko"));

        exception.ParamName.ShouldBe("firstName");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_ShouldThrow_WhenFirstNameIsBlank(string firstName)
    {
        Should.Throw<ArgumentException>(() => UserProfile.Create(UserId, firstName, "Petrenko"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_ShouldThrow_WhenLastNameIsBlank(string lastName)
    {
        Should.Throw<ArgumentException>(() => UserProfile.Create(UserId, "Ivan", lastName));
    }

    [Fact]
    public void UpdateName_ShouldReplaceAndTrimNames_WhenNamesAreValid()
    {
        var profile = UserProfile.Create(UserId, "Ivan", "Petrenko");

        profile.UpdateName("  Oksana  ", "  Koval  ");

        profile.FirstName.ShouldBe("Oksana");
        profile.LastName.ShouldBe("Koval");
    }

    [Fact]
    public void UpdateName_ShouldKeepOldNames_WhenNewFirstNameIsBlank()
    {
        var profile = UserProfile.Create(UserId, "Ivan", "Petrenko");

        Should.Throw<ArgumentException>(() => profile.UpdateName("", "Koval"));

        profile.FirstName.ShouldBe("Ivan");
        profile.LastName.ShouldBe("Petrenko");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateBio_ShouldSetNull_WhenBioIsBlank(string? bio)
    {
        var profile = UserProfile.Create(UserId, "Ivan", "Petrenko");
        profile.UpdateBio("Old bio");

        profile.UpdateBio(bio);

        profile.Bio.ShouldBeNull();
    }

    [Fact]
    public void UpdateBio_ShouldTrimBio_WhenBioHasSurroundingSpaces()
    {
        var profile = UserProfile.Create(UserId, "Ivan", "Petrenko");

        profile.UpdateBio("  Loves travelling  ");

        profile.Bio.ShouldBe("Loves travelling");
    }

    [Fact]
    public void UpdateAvatar_ShouldSetNull_WhenUrlIsBlank()
    {
        var profile = UserProfile.Create(UserId, "Ivan", "Petrenko");
        profile.UpdateAvatar("https://example.com/a.png");

        profile.UpdateAvatar("   ");

        profile.AvatarUrl.ShouldBeNull();
    }

    [Fact]
    public void SetExternalReference_ShouldStoreTrimmedValues_WhenValuesHaveSurroundingSpaces()
    {
        var profile = UserProfile.Create(UserId, "Ivan", "Petrenko");

        profile.SetExternalReference(" company ", "  101a  ");

        profile.ExternalSource.ShouldBe("company");
        profile.ExternalId.ShouldBe("101a");
    }

    [Fact]
    public void SetExternalReference_ShouldReportExternalIdAsParamName_WhenExternalIdIsNull()
    {
        var profile = UserProfile.Create(UserId, "Ivan", "Petrenko");

        var exception = Should.Throw<ArgumentNullException>(() =>
            profile.SetExternalReference("company", null!));

        exception.ParamName.ShouldBe("externalId");
    }

    [Fact]
    public void SetExternalReference_ShouldReportExternalSourceAsParamName_WhenExternalSourceIsNull()
    {
        var profile = UserProfile.Create(UserId, "Ivan", "Petrenko");

        var exception = Should.Throw<ArgumentNullException>(() =>
            profile.SetExternalReference(null!, "101a"));

        exception.ParamName.ShouldBe("externalSource");
    }

    [Theory]
    [InlineData("", "101a", "externalSource")]
    [InlineData("company", "", "externalId")]
    [InlineData("   ", "101a", "externalSource")]
    [InlineData("company", "   ", "externalId")]
    public void SetExternalReference_ShouldThrow_WhenExternalReferenceIsBlank(
        string externalSource,
        string externalId,
        string expectedParamName)
    {
        var profile = UserProfile.Create(UserId, "Ivan", "Petrenko");

        var exception = Should.Throw<ArgumentException>(() =>
            profile.SetExternalReference(externalSource, externalId));

        exception.ParamName.ShouldBe(expectedParamName);
    }

    [Fact]
    public void SetExternalReference_ShouldThrowInvalidOperation_WhenReferenceAlreadySet()
    {
        var profile = UserProfile.Create(UserId, "Ivan", "Petrenko");
        profile.SetExternalReference("company", "101a");

        Should.Throw<InvalidOperationException>(() => profile.SetExternalReference("company", "101b"));
    }

    [Fact]
    public void SetExternalReference_ShouldKeepOldValues_WhenValuesAlreadySet()
    {
        var profile = UserProfile.Create(UserId, "Ivan", "Petrenko");
        profile.SetExternalReference("company", "101a");

        Should.Throw<InvalidOperationException>(() => profile.SetExternalReference("another company", "101b"));

        profile.ExternalSource.ShouldBe("company");
        profile.ExternalId.ShouldBe("101a");
    }

    [Fact]
    public void SetExternalReference_ShouldThrowAndKeepNull_WhenExternalIdIsBlank()
    {
        var profile = UserProfile.Create(UserId, "Ivan", "Petrenko");

        var exception = Should.Throw<ArgumentException>(() =>
            profile.SetExternalReference("company", " "));

        exception.ParamName.ShouldBe("externalId");
        profile.ExternalId.ShouldBeNull();
        profile.ExternalSource.ShouldBeNull();
    }
}