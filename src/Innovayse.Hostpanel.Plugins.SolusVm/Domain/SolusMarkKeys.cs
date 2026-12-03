using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain;

/// <summary>
/// The keys of the marks in the host's plugin store: <c>server:&lt;id&gt;:&lt;mark&gt;</c>, present or absent.
/// </summary>
public static class SolusMarkKeys
{
    /// <summary>
    /// The value a present mark holds; only its presence counts.
    /// </summary>
    public const string SetValue = "1";

    /// <summary>
    /// Builds the key of a mark.
    /// </summary>
    /// <param name="id">The panel's id of the server.</param>
    /// <param name="mark">The mark.</param>
    /// <returns>The store key.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="mark"/> is not a known mark.</exception>
    public static string For(int id, SolusMark mark)
    {
        var name = mark switch
        {
            SolusMark.Suspended => "suspended",
            SolusMark.Reinstalling => "reinstalling",
            _ => throw new ArgumentOutOfRangeException(nameof(mark), "Unknown mark."),
        };
        return $"server:{SolusIds.Format(id)}:{name}";
    }
}
