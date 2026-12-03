using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain;

/// <summary>
/// The ids of SolusVM 2: servers, plans, locations and OS image versions are positive integers. The plugin writes and
/// reads them as plain decimal text with no sign, no space and no leading zero, so a reference, a plan or an image id
/// the host sends back can never carry anything else into a path or a body.
/// </summary>
public static class SolusIds
{
    /// <summary>
    /// The most digits an id may have; <see cref="int.MaxValue"/> has ten.
    /// </summary>
    private const int MaxDigits = 10;

    /// <summary>
    /// Reads an id written by <see cref="Format"/>.
    /// </summary>
    /// <param name="text">The text, or <see langword="null"/>.</param>
    /// <param name="id">The id when the text is one, otherwise 0.</param>
    /// <returns><see langword="true"/> for a positive id in canonical decimal form.</returns>
    public static bool TryParse(string? text, out int id)
    {
        id = 0;
        if (string.IsNullOrEmpty(text) || text.Length > MaxDigits || text[0] == '0' || !text.All(char.IsAsciiDigit))
        {
            return false;
        }

        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id > 0;
    }

    /// <summary>
    /// Writes an id as the host keeps it.
    /// </summary>
    /// <param name="id">The id.</param>
    /// <returns>The decimal text.</returns>
    public static string Format(int id)
    {
        return id.ToString(CultureInfo.InvariantCulture);
    }
}
