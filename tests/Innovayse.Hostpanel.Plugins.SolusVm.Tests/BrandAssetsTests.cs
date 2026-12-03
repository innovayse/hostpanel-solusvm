using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Innovayse.Hostpanel.Plugins.SolusVm.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Tests;

/// <summary>The Solus logo is the vendor's own, unaltered, wherever the repository shows it, and the listing images exist.</summary>
public sealed class BrandAssetsTests
{
    /// <summary>
    /// The SHA-256 of the logo's paths, each written as its fill, a bar, its path data and a line feed, in the order the
    /// vendor's file lists them. It pins the path data and the colors of the file the logo was taken from, so a redrawn
    /// or recolored logo fails.
    /// </summary>
    private const string OfficialLogoDigest = "dfbff0dbd48e5330589d5f334e32ce5400fa5e1a0463d8debbf785ce45457e53";

    /// <summary>The SHA-256 of the vendor's square app icon, kept byte for byte.</summary>
    private const string OfficialIconDigest = "7a5e691a9536b75678972ac6861306c785c4bd4da69501a9018b3a3d55acc01b";

    /// <summary>The design sources that show the logo.</summary>
    private static readonly string[] DesignSources =
    [
        "solusvm-cover.svg",
        "solusvm-1-hero.svg",
        "solusvm-2-settings.svg",
        "solusvm-3-servers.svg",
    ];

    /// <summary>
    /// Reads the logo paths of an SVG file: the fill and the path data of each path inside a nested <c>svg</c> element
    /// (the logo; a design's own shapes sit directly in the root), in order.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>The fill and path data of each path.</returns>
    private static List<(string Fill, string Data)> LogoPaths(string path)
    {
        // XDocument.Load refuses a DTD by default, so the file cannot pull in anything external.
        var document = XDocument.Load(path);
        return document.Descendants()
            .Where(element => element.Name.LocalName == "path" && element.Attribute("fill") is not null
                && element.Ancestors().Any(ancestor => ancestor.Name.LocalName == "svg" && ancestor != document.Root))
            .Select(element => (element.Attribute("fill")!.Value, element.Attribute("d")?.Value ?? string.Empty))
            .ToList();
    }

    /// <summary>Hashes the logo paths the way <see cref="OfficialLogoDigest"/> was made.</summary>
    /// <param name="paths">The paths.</param>
    /// <returns>The lower case hexadecimal digest.</returns>
    private static string Digest(IEnumerable<(string Fill, string Data)> paths)
    {
        var text = string.Concat(paths.Select(p => p.Fill + "|" + p.Data + "\n"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    /// <summary>The icon is the vendor's app icon, byte for byte.</summary>
    [Fact]
    public void Icon_TheFile_IsTheVendorsAppIconUnaltered()
    {
        var bytes = File.ReadAllBytes(RepositoryFiles.ProjectFilePath("assets", "icon.png"));

        Assert.Equal(OfficialIconDigest, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());
    }

    /// <summary>Every design source carries the official path data and colors unchanged.</summary>
    [Fact]
    public void DesignSources_TheLogo_IsTheOfficialPathDataUnchanged()
    {
        foreach (var name in DesignSources)
        {
            Assert.Equal(OfficialLogoDigest, Digest(LogoPaths(RepositoryFiles.FilePath("design", name))));
        }
    }

    /// <summary>Every design source has its rendered WebP in the screenshots folder, the folder that ships.</summary>
    [Fact]
    public void Screenshots_EveryDesignSource_HasItsWebpImage()
    {
        foreach (var name in DesignSources)
        {
            var image = RepositoryFiles.FilePath("screenshots", Path.GetFileNameWithoutExtension(name) + ".webp");
            Assert.True(File.Exists(image), image + " is missing");
            Assert.Equal("RIFF", Encoding.ASCII.GetString(File.ReadAllBytes(image), 0, 4));
        }
    }

    /// <summary>The readme names where the logo and the icon came from.</summary>
    [Fact]
    public void Readme_TheBrandSection_NamesTheSourcesOfTheLogoAndTheIcon()
    {
        var readme = File.ReadAllText(RepositoryFiles.FilePath("README.md"));

        Assert.Contains("https://www.solus.io/wp-content/uploads/2026/11/Solus.svg", readme, StringComparison.Ordinal);
        Assert.Contains(
            "https://www.solus.io/wp-content/uploads/2026/11/android-chrome-512x512-1-300x300.png",
            readme,
            StringComparison.Ordinal);
    }
}
