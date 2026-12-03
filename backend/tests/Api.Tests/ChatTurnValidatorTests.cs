using NeighbourhoodExplorer.Api.Features.Chat;

namespace NeighbourhoodExplorer.Api.Tests;

public sealed class ChatTurnValidatorTests
{
    [Fact]
    public void Accepts_a_message_with_a_valid_city()
    {
        var validation = ChatTurnValidator.Validate(new ChatTurnRequest(34, "  Un quartier calme  ", "fr"));

        Assert.True(validation.IsValid);
        Assert.Equal(34, validation.Input!.CityId);
        Assert.Equal("Un quartier calme", validation.Input.Message);
        Assert.Equal("fr", validation.Input.Locale);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab")]
    public void Rejects_an_empty_or_too_short_message(string? message)
    {
        var validation = ChatTurnValidator.Validate(new ChatTurnRequest(34, message, "fr"));

        Assert.False(validation.IsValid);
        Assert.Equal("invalid_text", validation.ErrorCode);
    }

    [Fact]
    public void Rejects_a_message_longer_than_500_characters()
    {
        var validation = ChatTurnValidator.Validate(
            new ChatTurnRequest(34, new string('a', 501), "fr"));

        Assert.False(validation.IsValid);
        Assert.Equal("invalid_text", validation.ErrorCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(82)]
    [InlineData(null)]
    public void Rejects_an_unknown_province(int? cityId)
    {
        var validation = ChatTurnValidator.Validate(new ChatTurnRequest(cityId, "Un quartier calme", "fr"));

        Assert.False(validation.IsValid);
        Assert.Equal("invalid_city", validation.ErrorCode);
    }

    [Theory]
    [InlineData("en", "en")]
    [InlineData("tr-TR", "tr")]
    [InlineData("ar", "fr")]
    [InlineData(null, "fr")]
    public void Normalizes_the_locale_to_a_supported_language(string? locale, string expected)
    {
        Assert.Equal(expected, ChatTurnValidator.NormalizeLocale(locale));
    }
}
