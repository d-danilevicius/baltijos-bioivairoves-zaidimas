namespace Project.Api.Security;

public class ForwardedProxySettings
{
    public const string SectionName = "ForwardedHeaders";

    public string[] KnownProxies { get; set; } = [];

    // address with a prefix length, for example 172.18.0.0/16
    public string[] KnownNetworks { get; set; } = [];
}
