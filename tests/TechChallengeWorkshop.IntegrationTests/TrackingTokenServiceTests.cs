using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;
using TechChallengeWorkshop.Infrastructure.Identity;

namespace TechChallengeWorkshop.IntegrationTests;

// Issue #27: the token comes from a secure source of randomness and cannot be derived from the order's data
public sealed class TrackingTokenServiceTests
{
    private readonly TrackingTokenService _service = new();

    [Fact]
    public void Generate_ReturnsA256BitBase64UrlToken()
    {
        var token = _service.Generate();

        Assert.Equal(43, token.Value.Length);
        Assert.Matches("^[A-Za-z0-9_-]{43}$", token.Value);
        Assert.Equal(TrackingTokenService.TokenSizeInBytes, Base64Url.DecodeFromChars(token.Value).Length);
    }

    [Fact]
    public void Generate_NeverRepeatsATokenOrAHash()
    {
        var tokens = Enumerable.Range(0, 10_000).Select(_ => _service.Generate()).ToList();

        Assert.Equal(tokens.Count, tokens.Select(token => token.Value).Distinct().Count());
        Assert.Equal(tokens.Count, tokens.Select(token => token.Hash).Distinct().Count());
    }

    [Fact]
    public void Generate_ReturnsTheSha256OfTheTokenInTheFormatTheOrderAccepts()
    {
        var token = _service.Generate();

        var expected = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token.Value)));
        Assert.Equal(expected, token.Hash);
        Assert.Equal(expected, _service.Hash(token.Value));
        Assert.NotEqual(token.Value, token.Hash);

        var customerId = Guid.NewGuid();
        var serviceOrder = new ServiceOrder(customerId, new Vehicle(customerId, new Plate("ABC1234"), "Fiat", "Uno", 2010), Guid.NewGuid());
        serviceOrder.AssignTrackingToken(token.Hash);
        Assert.Equal(token.Hash, serviceOrder.TrackingTokenHash);
    }

    [Theory]
    [InlineData("")]
    [InlineData("token-mal-formado")]
    [InlineData("12345678909")]
    public void Hash_AcceptsAnyText_SoAMalformedTokenSimplyMatchesNothing(string token) =>
        Assert.Matches("^[0-9a-f]{64}$", _service.Hash(token));

    [Fact]
    public void Hash_IsCaseSensitive_SoAChangedTokenDoesNotMatch()
    {
        var token = _service.Generate();
        var changed = token.Value.ToUpperInvariant() == token.Value
            ? token.Value.ToLowerInvariant()
            : token.Value.ToUpperInvariant();

        Assert.NotEqual(token.Hash, _service.Hash(changed));
    }
}
