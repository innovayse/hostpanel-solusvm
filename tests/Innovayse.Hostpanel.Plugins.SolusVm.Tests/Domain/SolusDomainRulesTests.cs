using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Tests.Domain;

/// <summary>
/// The pure rules: ids, names, status words, the service marker, user data, error classification and mark keys.
/// </summary>
public sealed class SolusDomainRulesTests
{
    /// <summary>
    /// Only canonical positive decimal ids are read.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="valid">Whether it is an id.</param>
    [Theory]
    [InlineData("1", true)]
    [InlineData("2147483647", true)]
    [InlineData("2147483648", false)]
    [InlineData("0", false)]
    [InlineData("012", false)]
    [InlineData("-1", false)]
    [InlineData("+1", false)]
    [InlineData(" 1", false)]
    [InlineData("1/../2", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Ids_TryParse_AcceptsCanonicalPositiveIdsOnly(string? text, bool valid)
    {
        Assert.Equal(valid, SolusIds.TryParse(text, out _));
    }

    /// <summary>
    /// Names are lower case host names.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="valid">Whether it is accepted.</param>
    [Theory]
    [InlineData("web-0142", true)]
    [InlineData("web.example.test", true)]
    [InlineData("Web", false)]
    [InlineData("-web", false)]
    [InlineData("web-", false)]
    [InlineData("web..x", false)]
    [InlineData("web x", false)]
    [InlineData("", false)]
    public void Names_IsValid_AcceptsLowerCaseHostNames(string name, bool valid)
    {
        Assert.Equal(valid, SolusNames.IsValid(name));
    }

    /// <summary>
    /// Status words are read by their exact name; anything else is Unknown.
    /// </summary>
    /// <param name="word">The word.</param>
    /// <param name="status">The status.</param>
    [Theory]
    [InlineData("started", SolusServerStatus.Started)]
    [InlineData("stopped", SolusServerStatus.Stopped)]
    [InlineData("processing", SolusServerStatus.Processing)]
    [InlineData("not exist", SolusServerStatus.NotExist)]
    [InlineData("unavailable", SolusServerStatus.Unavailable)]
    [InlineData("Started", SolusServerStatus.Unknown)]
    [InlineData("4", SolusServerStatus.Unknown)]
    [InlineData(null, SolusServerStatus.Unknown)]
    public void Statuses_Read_IsExact(string? word, SolusServerStatus status)
    {
        Assert.Equal(status, SolusStatuses.Read(word));
    }

    /// <summary>
    /// The marker of a service matches only that service's exact description.
    /// </summary>
    [Fact]
    public void ServiceMarker_IsOwnedBy_IsExact()
    {
        Assert.True(SolusServiceMarker.IsOwnedBy("hostpanel-service-42", 42));
        Assert.False(SolusServiceMarker.IsOwnedBy("hostpanel-service-420", 42));
        Assert.False(SolusServiceMarker.IsOwnedBy(" hostpanel-service-42", 42));
        Assert.False(SolusServiceMarker.IsOwnedBy(null, 42));
    }

    /// <summary>
    /// A key that could break out of the YAML string is refused; a valid one is put in quoted.
    /// </summary>
    [Fact]
    public void UserData_RefusesUnsafeKeysAndQuotesValidOnes()
    {
        const string key = "ssh-ed25519 AAAASample client@example.test";

        Assert.True(SolusUserData.IsValidKey(key));
        Assert.False(SolusUserData.IsValidKey("ssh-ed25519 AAAA\"\n  - evil"));
        Assert.False(SolusUserData.IsValidKey("ssh-ed25519 AAAA\nruncmd: [reboot]"));
        Assert.False(SolusUserData.IsValidKey("not-a-key AAAA"));
        Assert.Contains("- \"" + key + "\"", SolusUserData.For(key), StringComparison.Ordinal);
        Assert.Null(SolusUserData.For(null));
    }

    /// <summary>
    /// Only 401, 403, 404 and 422 with a JSON object body are refusals; anything else, or a body that is not a JSON
    /// object, leaves the outcome unknown.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="json">Whether the body is a JSON object.</param>
    /// <param name="failure">The expected failure, or <see langword="null"/>.</param>
    [Theory]
    [InlineData(HttpStatusCode.NotFound, true, SolusFailure.NotFound)]
    [InlineData(HttpStatusCode.NotFound, false, null)]
    [InlineData(HttpStatusCode.Unauthorized, true, SolusFailure.AccessDenied)]
    [InlineData(HttpStatusCode.Forbidden, true, SolusFailure.AccessDenied)]
    [InlineData(HttpStatusCode.UnprocessableEntity, true, SolusFailure.Rejected)]
    [InlineData(HttpStatusCode.BadRequest, true, null)]
    [InlineData(HttpStatusCode.TooManyRequests, true, null)]
    [InlineData(HttpStatusCode.InternalServerError, true, null)]
    public void Errors_Classify_DecidesFromStatusAndShapeOnly(HttpStatusCode status, bool json, SolusFailure? failure)
    {
        Assert.Equal(failure, SolusErrors.Classify(status, json));
    }

    /// <summary>
    /// A rejected request is refused with Other; a missing server where a refusal was expected is thrown.
    /// </summary>
    [Fact]
    public void Errors_ToRefusal_MapsOrThrows()
    {
        Assert.Equal(PanelRefusalReason.Other, SolusErrors.ToRefusal(SolusFailure.Rejected));
        Assert.Equal(PanelRefusalReason.AccessDenied, SolusErrors.ToRefusal(SolusFailure.AccessDenied));
        Assert.Throws<SolusApiException>(() => SolusErrors.ToRefusal(SolusFailure.NotFound));
        Assert.Equal(SolusApiFailureKind.RateLimited, SolusErrors.KindOf(HttpStatusCode.TooManyRequests));
        Assert.Equal(SolusApiFailureKind.ServerError, SolusErrors.KindOf(HttpStatusCode.BadGateway));
    }

    /// <summary>
    /// The store keys of the marks are fixed texts, never enum names.
    /// </summary>
    [Fact]
    public void MarkKeys_AreFixedTexts()
    {
        Assert.Equal("server:7:suspended", SolusMarkKeys.For(7, SolusMark.Suspended));
        Assert.Equal("server:7:reinstalling", SolusMarkKeys.For(7, SolusMark.Reinstalling));
    }

    /// <summary>
    /// The password of a new server is printed masked.
    /// </summary>
    [Fact]
    public void NewServer_ToString_MasksThePassword()
    {
        var server = new SolusNewServer("web", 1, 2, 3, "Sample-pass-9154", 42, null);

        Assert.DoesNotContain("Sample-pass-9154", server.ToString(), StringComparison.Ordinal);
    }
}
