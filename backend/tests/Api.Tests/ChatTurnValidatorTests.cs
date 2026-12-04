using NeighbourhoodExplorer.Api.Features.Chat;

namespace NeighbourhoodExplorer.Api.Tests;

public sealed class ChatTurnValidatorTests
{
    private const string SessionId = "3f2504e0-4f89-11d3-9a0c-0305e82c3301";

    private static ChatTurnRequest Request(
        string? text,
        int? cityId = 34,
        string? sessionId = SessionId,
        string? suggestionKey = null,
        ChatMapContext? mapContext = null) =>
        new(
            sessionId,
            text,
            "fr",
            mapContext ?? new ChatMapContext { CityId = cityId },
            null,
            suggestionKey);

    [Fact]
    public void Accepts_a_message_with_a_valid_city()
    {
        var validation = ChatTurnValidator.Validate(Request("  Un quartier calme  "));

        Assert.True(validation.IsValid);
        Assert.Equal(34, validation.Input!.CityId);
        Assert.Equal("Un quartier calme", validation.Input.Text);
        Assert.Equal("fr", validation.Input.Locale);
        Assert.Equal(SessionId, validation.Input.SessionId);
        Assert.Null(validation.Input.SuggestionKey);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab")]
    public void Rejects_an_empty_or_too_short_message(string? text)
    {
        var validation = ChatTurnValidator.Validate(Request(text));

        Assert.False(validation.IsValid);
        Assert.Equal("invalid_text", validation.ErrorCode);
    }

    [Fact]
    public void Rejects_a_message_longer_than_500_characters()
    {
        var validation = ChatTurnValidator.Validate(Request(new string('a', 501)));

        Assert.False(validation.IsValid);
        Assert.Equal("invalid_text", validation.ErrorCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(82)]
    [InlineData(null)]
    public void Rejects_an_unknown_province(int? cityId)
    {
        var validation = ChatTurnValidator.Validate(Request("Un quartier calme", cityId));

        Assert.False(validation.IsValid);
        Assert.Equal("invalid_city", validation.ErrorCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-uuid")]
    public void Rejects_a_missing_or_invalid_session_id(string? sessionId)
    {
        var validation = ChatTurnValidator.Validate(
            Request("Un quartier calme", sessionId: sessionId));

        Assert.False(validation.IsValid);
        Assert.Equal("invalid_session", validation.ErrorCode);
    }

    [Fact]
    public void Rejects_an_extra_key_in_the_map_context()
    {
        var validation = ChatTurnValidator.Validate(new ChatTurnRequest(
            SessionId,
            "Un quartier calme",
            "fr",
            new ChatMapContext
            {
                CityId = 34,
                Additional = new Dictionary<string, System.Text.Json.JsonElement>
                {
                    ["districtId"] = System.Text.Json.JsonDocument
                        .Parse("12")
                        .RootElement.Clone(),
                },
            },
            null,
            null));

        Assert.False(validation.IsValid);
        Assert.Equal("invalid_map_context", validation.ErrorCode);
    }

    [Fact]
    public void Rejects_a_missing_map_context()
    {
        var validation = ChatTurnValidator.Validate(new ChatTurnRequest(
            SessionId,
            "Un quartier calme",
            "fr",
            null,
            null,
            null));

        Assert.False(validation.IsValid);
        Assert.Equal("invalid_map_context", validation.ErrorCode);
    }

    [Theory]
    [InlineData("calm", "calm")]
    [InlineData("CAFES", "cafes")]
    public void Accepts_a_known_suggestion_key(string? suggestionKey, string expected)
    {
        var validation = ChatTurnValidator.Validate(
            Request("Un quartier calme", suggestionKey: suggestionKey));

        Assert.True(validation.IsValid);
        Assert.Equal(expected, validation.Input!.SuggestionKey);
    }

    [Fact]
    public void Rejects_an_unknown_suggestion_key()
    {
        var validation = ChatTurnValidator.Validate(
            Request("Un quartier calme", suggestionKey: "nightclub"));

        Assert.False(validation.IsValid);
        Assert.Equal("invalid_suggestion", validation.ErrorCode);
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
