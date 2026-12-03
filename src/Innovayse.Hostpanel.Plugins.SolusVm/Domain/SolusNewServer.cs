using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.SolusVm.Domain;

/// <summary>
/// What a create sends. <see cref="Password"/> is a secret and is printed masked.
/// </summary>
/// <param name="Name">The host name, which is also the key of the create.</param>
/// <param name="PlanId">The id of the plan.</param>
/// <param name="LocationId">The id of the location.</param>
/// <param name="OsVersionId">The id of the OS image version to install.</param>
/// <param name="Password">The root password the host chose. Secret.</param>
/// <param name="ServiceId">The host's id of the service, written as the marker in the description.</param>
/// <param name="UserData">The cloud-init user data, or <see langword="null"/> for none.</param>
public sealed partial record SolusNewServer(
    string Name,
    int PlanId,
    int LocationId,
    int OsVersionId,
    [property: SecretMember] string Password,
    int ServiceId,
    string? UserData);
