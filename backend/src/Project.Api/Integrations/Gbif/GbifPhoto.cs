namespace Project.Api.Integrations.Gbif;

// The first photo of an occurrence; only the address, the licence and the source page are read (VT-032)
public record GbifPhoto(string Url, string? License, string? SourceUrl);
