using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Encina.Security.Sanitization;
using Encina.Security.Sanitization.Abstractions;
using Encina.Security.Sanitization.Encoders;
using Encina.Security.Sanitization.Profiles;
using Microsoft.Extensions.Options;

namespace Encina.ContractTests.Security.Sanitization;

/// <summary>Behavior every <see cref="ISanitizer"/> implementation must honor, from its XML docs.</summary>
public abstract class SanitizerContract
{
    private const string Hostile = "<script>alert(1)</script><img src=x onerror=alert(2)>"
        + "<a href=\"javascript:alert(3)\">link</a><iframe src=\"https://evil.example\"></iframe>";

    protected abstract ISanitizer CreateSanitizer();

    private string Apply(string context, string input)
    {
        var sanitizer = CreateSanitizer();
        return context switch
        {
            "Html" => sanitizer.SanitizeHtml(input),
            "Sql" => sanitizer.SanitizeForSql(input),
            "Shell" => sanitizer.SanitizeForShell(input),
            "Json" => sanitizer.SanitizeForJson(input),
            "Xml" => sanitizer.SanitizeForXml(input),
            _ => sanitizer.Custom(input, SanitizationProfiles.RichText)
        };
    }

    [Theory]
    [InlineData("Html")]
    [InlineData("Sql")]
    [InlineData("Shell")]
    [InlineData("Json")]
    [InlineData("Xml")]
    [InlineData("Custom")]
    public void EveryOperation_NullInput_Throws(string context)
        => Should.Throw<ArgumentNullException>(() => Apply(context, null!));

    [Theory]
    [InlineData("Html")]
    [InlineData("Sql")]
    [InlineData("Shell")]
    [InlineData("Json")]
    [InlineData("Xml")]
    [InlineData("Custom")]
    public void EveryOperation_EmptyInput_ReturnsEmpty(string context)
        => Apply(context, string.Empty).ShouldBeEmpty();

    [Fact]
    public void Custom_NullProfile_Throws()
        => Should.Throw<ArgumentNullException>(() => CreateSanitizer().Custom("text", null!));

    [Theory]
    [InlineData("Html")]
    [InlineData("Custom")]
    public void HtmlOperations_HostileMarkup_RemoveScriptsHandlersAndDangerousElements(string context)
    {
        var result = Apply(context, "safe text " + Hostile);

        result.ShouldContain("safe text");
        result.ShouldNotContain("<script", Case.Insensitive);
        result.ShouldNotContain("onerror", Case.Insensitive);
        result.ShouldNotContain("javascript:", Case.Insensitive);
        result.ShouldNotContain("<iframe", Case.Insensitive);
    }

    [Fact]
    public void Custom_AllowedFormattingTags_ArePreserved()
        => CreateSanitizer().Custom("<p><strong>Hi</strong></p>", SanitizationProfiles.BasicFormatting)
            .ShouldBe("<p><strong>Hi</strong></p>");

    [Fact]
    public void Custom_AttributesAndProtocols_FollowTheProfileWhitelist()
    {
        var result = CreateSanitizer().Custom(
            "<a href=\"https://ok.example/\" style=\"color:red\" id=\"x\">a</a>"
                + "<a href=\"http://no.example/\">b</a><img src=\"ftp://no.example/i\" alt=\"c\">",
            SanitizationProfiles.RichText);

        result.ShouldContain("href=\"https://ok.example/\"");
        result.ShouldContain("alt=\"c\"");
        result.ShouldNotContain("style=");
        result.ShouldNotContain("id=");
        result.ShouldNotContain("http://");
        result.ShouldNotContain("ftp://");
    }

    [Fact]
    public void SanitizeForSql_QuotesCommentsAndSeparators_AreNeutralized()
    {
        var result = CreateSanitizer().SanitizeForSql("a' OR 1=1; DROP TABLE t -- /* c */ xp_cmdshell");

        result.ShouldStartWith("a'' OR 1=1");
        result.ShouldNotContain(";");
        result.ShouldNotContain("--");
        result.ShouldNotContain("/*");
        result.ShouldNotContain("*/");
        result.ShouldNotContain("xp_", Case.Insensitive);
    }

    // The escaping form is platform specific: caret on cmd.exe, single quoting on POSIX shells.
    [Theory]
    [InlineData('|')]
    [InlineData('&')]
    [InlineData('<')]
    [InlineData('>')]
    [InlineData('"')]
    [InlineData('\'')]
    public void SanitizeForShell_Metacharacter_IsNeutralized(char metacharacter)
    {
        var result = CreateSanitizer().SanitizeForShell($"a{metacharacter}b");

        // POSIX: an embedded single quote closes the quoting, is escaped, and reopens it.
        var posix = metacharacter == '\'' ? @"'a'\''b'" : $"'a{metacharacter}b'";
        result.ShouldBe(OperatingSystem.IsWindows() ? $"a^{metacharacter}b" : posix);
    }

    [Fact]
    public void SanitizeForJson_Result_ParsesBackToTheInput()
    {
        const string input = "quote \" backslash \\ newline \n tab \t nul \0 unit \u001F <tag> ñ";

        var result = CreateSanitizer().SanitizeForJson(input);

        JsonSerializer.Deserialize<string>($"\"{result}\"").ShouldBe(input);
    }

    [Fact]
    public void SanitizeForXml_SpecialAndInvalidCharacters_AreEscapedOrRemoved()
    {
        var result = CreateSanitizer().SanitizeForXml("<a b=\"c\">&'\u0001\u000B\u001F ok\t</a>");

        result.ShouldNotContain("<");
        result.ShouldNotContain(">");
        result.ShouldNotContain("\"");
        result.ShouldNotContain("'");
        XElement.Parse($"<r>{result}</r>", LoadOptions.PreserveWhitespace).Value
            .ShouldBe("<a b=\"c\">&' ok\t</a>");
    }
}

[Trait("Category", "Contract")]
public sealed class DefaultSanitizerContractTests : SanitizerContract
{
    protected override ISanitizer CreateSanitizer()
        => new DefaultSanitizer(Options.Create(new SanitizationOptions()));
}

/// <summary>Behavior every <see cref="IOutputEncoder"/> implementation must honor, from its XML docs.</summary>
public abstract class OutputEncoderContract
{
    private const string Input = "<a href='x?y=1&z=2#f'>\"q\" \\ / ; { } url(1) &lt;</a>\r\n ñ";

    protected abstract IOutputEncoder CreateEncoder();

    private string Encode(string context, string input)
    {
        var encoder = CreateEncoder();
        return context switch
        {
            "Html" => encoder.EncodeForHtml(input),
            "Attribute" => encoder.EncodeForHtmlAttribute(input),
            "JavaScript" => encoder.EncodeForJavaScript(input),
            "Url" => encoder.EncodeForUrl(input),
            _ => encoder.EncodeForCss(input)
        };
    }

    [Theory]
    [InlineData("Html")]
    [InlineData("Attribute")]
    [InlineData("JavaScript")]
    [InlineData("Url")]
    [InlineData("Css")]
    public void EveryOperation_NullInput_Throws(string context)
        => Should.Throw<ArgumentNullException>(() => Encode(context, null!));

    [Theory]
    [InlineData("Html")]
    [InlineData("Attribute")]
    [InlineData("JavaScript")]
    [InlineData("Url")]
    [InlineData("Css")]
    public void EveryOperation_EmptyInput_ReturnsEmpty(string context)
        => Encode(context, string.Empty).ShouldBeEmpty();

    [Theory]
    [InlineData("Html")]
    [InlineData("Attribute")]
    public void HtmlOperations_SpecialCharacters_AreEncodedAndContentIsPreserved(string context)
    {
        var result = Encode(context, Input);

        result.IndexOfAny(['<', '>', '"', '\'']).ShouldBe(-1);
        WebUtility.HtmlDecode(result).ShouldBe(Input);
    }

    [Fact]
    public void EncodeForJavaScript_BreakoutCharacters_AreEscapedAndContentIsPreserved()
    {
        var result = CreateEncoder().EncodeForJavaScript(Input);

        result.IndexOfAny(['<', '>', '"', '\'', '\r', '\n']).ShouldBe(-1);
        JsonSerializer.Deserialize<string>($"\"{result}\"").ShouldBe(Input);
    }

    [Fact]
    public void EncodeForUrl_ReservedCharacters_ArePercentEncodedAndContentIsPreserved()
    {
        var result = CreateEncoder().EncodeForUrl(Input);

        result.IndexOfAny(['&', '=', '?', '#', '/', ' ', '<', '"']).ShouldBe(-1);
        Uri.UnescapeDataString(result).ShouldBe(Input);
    }

    [Fact]
    public void EncodeForCss_NonAlphanumerics_AreHexEscapedAndContentIsPreserved()
    {
        var result = CreateEncoder().EncodeForCss(Input);

        Regex.IsMatch(result, @"^(?:[A-Za-z0-9]|\\[0-9A-F]{6})*$").ShouldBeTrue();
        var decoded = Regex.Replace(
            result,
            @"\\([0-9A-F]{6})",
            m => new Rune(Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
        decoded.ShouldBe(Input);
    }
}

[Trait("Category", "Contract")]
public sealed class DefaultOutputEncoderContractTests : OutputEncoderContract
{
    protected override IOutputEncoder CreateEncoder() => new DefaultOutputEncoder();
}

/// <summary>
/// Behavior every <see cref="ISanitizationProfile"/> must honor. <see cref="SanitizationProfile"/> is the
/// only implementation, so there is one derived class per way the library produces it.
/// </summary>
public abstract class SanitizationProfileContract
{
    protected abstract ISanitizationProfile CreateProfile();

    private string Sanitize(string input)
        => new DefaultSanitizer(Options.Create(new SanitizationOptions())).Custom(input, CreateProfile());

    /// <summary><see cref="SanitizationProfiles.None"/> documents that input passes through unchanged.</summary>
    protected virtual bool IsPassThrough => false;

    [Fact]
    public void AllowedSets_Lookup_IsCaseInsensitive()
    {
        var profile = CreateProfile();

        foreach (var set in new[] { profile.AllowedTags, profile.AllowedAttributes, profile.AllowedProtocols })
        {
            set.ShouldAllBe(name => set.Contains(name.ToUpperInvariant()));
        }
    }

    [Fact]
    public void AllowedSets_NeverContainEventHandlersOrJavaScript()
    {
        var profile = CreateProfile();

        profile.AllowedTags.ShouldNotContain("script");
        profile.AllowedAttributes.ShouldNotContain(a => a.StartsWith("on", StringComparison.OrdinalIgnoreCase));
        profile.AllowedProtocols.ShouldNotContain("javascript");
    }

    [Fact]
    public void Custom_DisallowedMarkup_IsStrippedUnlessPassThrough()
    {
        const string input = "ok<!-- note --><video onclick=\"x()\"></video><script>x()</script>";

        Sanitize(input).ShouldBe(IsPassThrough ? input : "ok");
    }
}

[Trait("Category", "Contract")]
public sealed class BuilderProfileContractTests : SanitizationProfileContract
{
    protected override ISanitizationProfile CreateProfile() => new SanitizationProfileBuilder()
        .AllowTags("p", "a").AllowAttributes("href").AllowProtocols("https").Build();

    [Fact]
    public void Build_Result_DoesNotChangeWhenTheBuilderChanges()
    {
        var builder = new SanitizationProfileBuilder().AllowTags("p");
        var profile = builder.Build();

        builder.AllowTags("a").AllowAttributes("href").AllowProtocols("https").WithStripScripts(false);

        profile.AllowedTags.ShouldBe(["p"]);
        profile.AllowedAttributes.ShouldBeEmpty();
        profile.AllowedProtocols.ShouldBeEmpty();
        profile.StripScripts.ShouldBeTrue();
        profile.StripComments.ShouldBeTrue();
    }
}

[Trait("Category", "Contract")]
public sealed class NoneProfileContractTests : SanitizationProfileContract
{
    protected override ISanitizationProfile CreateProfile() => SanitizationProfiles.None;

    protected override bool IsPassThrough => true;
}

[Trait("Category", "Contract")]
public sealed class StrictTextProfileContractTests : SanitizationProfileContract
{
    protected override ISanitizationProfile CreateProfile() => SanitizationProfiles.StrictText;
}

[Trait("Category", "Contract")]
public sealed class BasicFormattingProfileContractTests : SanitizationProfileContract
{
    protected override ISanitizationProfile CreateProfile() => SanitizationProfiles.BasicFormatting;
}

[Trait("Category", "Contract")]
public sealed class RichTextProfileContractTests : SanitizationProfileContract
{
    protected override ISanitizationProfile CreateProfile() => SanitizationProfiles.RichText;
}

[Trait("Category", "Contract")]
public sealed class MarkdownProfileContractTests : SanitizationProfileContract
{
    protected override ISanitizationProfile CreateProfile() => SanitizationProfiles.Markdown;
}
