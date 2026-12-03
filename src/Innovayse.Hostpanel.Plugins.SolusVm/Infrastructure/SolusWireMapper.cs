using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.SolusVm.Domain;
using Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Infrastructure;

/// <summary>
/// Maps the panel's JSON shapes to the plugin's own types. A resource that lacks what the plugin needs to act on it (an
/// id, a name) is left out rather than guessed, and a figure outside its documented range is dropped.
/// </summary>
internal static class SolusWireMapper
{
    /// <summary>
    /// The bytes of one GiB; the panel gives disk sizes in GiB.
    /// </summary>
    private const long BytesPerGib = 1024L * 1024 * 1024;

    /// <summary>
    /// The highest processor load the host accepts, in percent.
    /// </summary>
    private const double MaxCpuPercent = 100;

    /// <summary>
    /// Maps a server.
    /// </summary>
    /// <param name="wire">The server resource.</param>
    /// <returns>The server, or <see langword="null"/> when it has no positive id or no name.</returns>
    public static SolusServer? ToServer(SolusServerWire? wire)
    {
        if (wire?.Id is not { } id || id <= 0 || string.IsNullOrEmpty(wire.Name))
        {
            return null;
        }

        var ipv4 = wire.IpAddresses?.Ipv4 ?? [];
        var ipv6 = wire.IpAddresses?.Ipv6 ?? [];
        var primaryV4 = (ipv4.FirstOrDefault(address => address.IsPrimary == true) ?? ipv4.FirstOrDefault())?.Ip;
        var primaryV6 = (ipv6.FirstOrDefault(range => range.IsPrimary == true) ?? ipv6.FirstOrDefault())?.PrimaryIp;
        var network = wire.Usage?.Network;
        long? traffic = network?.Incoming is { } incoming && network.Outgoing is { } outgoing
            ? incoming + outgoing
            : null;
        double? cpu = wire.Usage?.Cpu is { } load && load is >= 0 and <= MaxCpuPercent ? load : null;
        return new SolusServer(
            id,
            wire.Name,
            wire.Description,
            SolusStatuses.Read(wire.Status),
            wire.IsProcessing == true,
            wire.Plan?.Id,
            string.IsNullOrEmpty(primaryV4) ? null : primaryV4,
            string.IsNullOrEmpty(primaryV6) ? null : primaryV6,
            wire.Specifications?.Ram,
            wire.Specifications?.Disk * BytesPerGib,
            cpu,
            traffic,
            wire.Usage?.Disk?.ActualSize);
    }

    /// <summary>
    /// Maps a page of servers.
    /// </summary>
    /// <param name="wire">The answer.</param>
    /// <param name="page">The number of the page that was read.</param>
    /// <returns>The page.</returns>
    public static SolusPage<SolusServer> ToServerPage(SolusServersWire wire, int page)
    {
        var servers = (wire.Data ?? []).Select(ToServer).OfType<SolusServer>().ToList();
        return new SolusPage<SolusServer>(servers, NextPage(wire.Links, page));
    }

    /// <summary>
    /// Maps a page of plans, leaving out hidden plans and plans without an id. The name of a plan is its id as text,
    /// because the panel does not keep plan names unique and the create needs the id; the panel's plan name is the
    /// display name, shown to people and never sent back.
    /// </summary>
    /// <param name="wire">The answer.</param>
    /// <param name="page">The number of the page that was read.</param>
    /// <returns>The page.</returns>
    public static SolusPage<VirtualServerPlan> ToPlanPage(SolusPlansWire wire, int page)
    {
        var plans = (wire.Data ?? [])
            .Where(plan => plan.Id is > 0 && plan.IsVisible != false)
            .Select(plan => new VirtualServerPlan(
                SolusIds.Format(plan.Id ?? 0),
                plan.Params?.Vcpu,
                plan.Params?.Ram,
                plan.Params?.Disk * BytesPerGib)
            {
                DisplayName = string.IsNullOrWhiteSpace(plan.Name) ? null : plan.Name.Trim(),
            })
            .ToList();
        return new SolusPage<VirtualServerPlan>(plans, NextPage(wire.Links, page));
    }

    /// <summary>
    /// Maps a page of OS images to one image per visible version, named by the image and the version.
    /// </summary>
    /// <param name="wire">The answer.</param>
    /// <param name="page">The number of the page that was read.</param>
    /// <returns>The page.</returns>
    public static SolusPage<VirtualServerImage> ToImagePage(SolusOsImagesWire wire, int page)
    {
        var images = new List<VirtualServerImage>();
        foreach (var image in (wire.Data ?? []).Where(image => image.IsVisible != false))
        {
            foreach (var version in (image.Versions ?? []).Where(version => version.Id is > 0 && version.IsVisible != false))
            {
                var name = string.Join(' ', new[] { image.Name, version.Version }.Where(part => !string.IsNullOrWhiteSpace(part)));
                var id = SolusIds.Format(version.Id ?? 0);
                images.Add(new VirtualServerImage(id, string.IsNullOrEmpty(name) ? id : name));
            }
        }

        return new SolusPage<VirtualServerImage>(images, NextPage(wire.Links, page));
    }

    /// <summary>
    /// Maps a page of locations, leaving out hidden ones and ones without an id or a name.
    /// </summary>
    /// <param name="wire">The answer.</param>
    /// <param name="page">The number of the page that was read.</param>
    /// <returns>The page.</returns>
    public static SolusPage<VirtualServerLocation> ToLocationPage(SolusLocationsWire wire, int page)
    {
        var locations = (wire.Data ?? [])
            .Where(location => location.Id is > 0 && !string.IsNullOrWhiteSpace(location.Name) && location.IsVisible != false)
            .Select(location => new VirtualServerLocation(SolusIds.Format(location.Id ?? 0), location.Name ?? string.Empty, null, null, null)
            {
                AvailablePlans = (location.AvailablePlans ?? [])
                    .Where(plan => plan.Id is > 0)
                    .Select(plan => SolusIds.Format(plan.Id ?? 0))
                    .Distinct(StringComparer.Ordinal)
                    .ToList(),
            })
            .ToList();
        return new SolusPage<VirtualServerLocation>(locations, NextPage(wire.Links, page));
    }

    /// <summary>
    /// Decides the next page from the links of an answer. Only the presence of <c>links.next</c> is read; the address
    /// it holds is never followed, so an answer cannot steer the token anywhere.
    /// </summary>
    /// <param name="links">The links, or <see langword="null"/>.</param>
    /// <param name="page">The number of the page that was read.</param>
    /// <returns>The next page number, or <see langword="null"/> on the last page.</returns>
    private static int? NextPage(SolusLinksWire? links, int page)
    {
        return string.IsNullOrEmpty(links?.Next) || page == int.MaxValue ? null : page + 1;
    }
}
