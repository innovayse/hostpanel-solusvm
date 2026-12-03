namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain;

/// <summary>
/// One page of a SolusVM 2 listing.
/// </summary>
/// <typeparam name="T">The kind of item.</typeparam>
/// <param name="Items">The items of the page.</param>
/// <param name="NextPage">The number of the next page, or <see langword="null"/> on the last page.</param>
public sealed record SolusPage<T>(IReadOnlyList<T> Items, int? NextPage);
