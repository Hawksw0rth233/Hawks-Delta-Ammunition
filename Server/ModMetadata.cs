using SPTarkov.Server.Core.Models.Spt.Mod;

namespace Hawks.DeltaAmmo;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "team.aminus.delta-ammo";
    public string Name { get; init; } = "Hawks's Delta Ammunition";
    public string Author { get; init; } = "Hawks";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("0.1.9");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.6");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; } = null;
    public string? Url { get; init; } = null;
    public string License { get; init; } = "All rights reserved";
    public bool HasPrepatcher { get; init; } = false;
}
