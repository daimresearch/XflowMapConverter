namespace XflowMapConverter;

internal sealed class ConverterSettings
{
    public MachineSettings Machine { get; set; } = new();

    public List<PoolSettings> Pools { get; set; } = [new()];

    public List<TransportDomainSettings> TransportDomains { get; set; } = [new()];
}

internal sealed class MachineSettings
{
    public string Id { get; set; } = "AMR3DS";
    public string Model { get; set; } = "AMR3DS_AMR";
    public string Kind { get; set; } = "STK3DS";
    public string Alias { get; set; } = "AMR3DS";
    public string ControllerName { get; set; } = "AMR3DS";
    public string Vendor { get; set; } = "DAIM";
    public string DriverType { get; set; } = "GraphQL";
    public bool Disabled { get; set; }
    public bool Inactive { get; set; }
    public bool SyncRequired { get; set; } = true;
}

internal sealed class PoolSettings
{
    public int Id { get; set; } = 1;
    public string Name { get; set; } = "AMR3DS";
    public const string DefaultMachineKind = "AMRSYS";
    public string MachineKind { get; set; } = DefaultMachineKind;
    public List<string> UnitIds { get; set; } = [];
}

internal sealed class TransportDomainSettings
{
    public int Id { get; set; } = 1;
    public string Name { get; set; } = "AMR3DS";
    public const string DefaultMachineKind = "AMR3DS";
    public string MachineKind { get; set; } = DefaultMachineKind;
    public List<string> UnitIds { get; set; } = [];
    public List<string> AllowedCarrierTypes { get; set; } = new() { "Pallet" };
}
