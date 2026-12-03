using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.SolusVm.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Storage;

/// <summary>
/// Keeps the marks of the servers in the host's plugin store. A mark is a key that is present or absent, named by
/// <see cref="SolusMarkKeys"/>.
/// </summary>
internal sealed class SolusMarkStore : ISolusMarks
{
    /// <summary>
    /// The plugin-wide store the host provides, scoped to this plugin alone.
    /// </summary>
    private readonly IPluginStore _store;

    /// <summary>
    /// Initializes the store of marks.
    /// </summary>
    /// <param name="store">The plugin-wide store the host provides.</param>
    public SolusMarkStore(IPluginStore store)
    {
        _store = store;
    }

    /// <inheritdoc/>
    public async Task<bool> IsSetAsync(int id, SolusMark mark, CancellationToken ct)
    {
        return await _store.GetAsync(SolusMarkKeys.For(id, mark), ct) is not null;
    }

    /// <inheritdoc/>
    public async Task SetAsync(int id, SolusMark mark, bool present, CancellationToken ct)
    {
        var key = SolusMarkKeys.For(id, mark);
        if (present)
        {
            await _store.SetAsync(key, SolusMarkKeys.SetValue, ct);
        }
        else
        {
            _ = await _store.RemoveAsync(key, ct);
        }
    }

    /// <inheritdoc/>
    public async Task ClearAsync(int id, CancellationToken ct)
    {
        foreach (var mark in Enum.GetValues<SolusMark>())
        {
            _ = await _store.RemoveAsync(SolusMarkKeys.For(id, mark), ct);
        }
    }
}
