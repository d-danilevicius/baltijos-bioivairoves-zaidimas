namespace Project.Api.Integrations.Gbif;

// A photo of an occurrence; the address, the licence, the source page and the credit are read (VT-032).
// The creator and the rights holder are two different GBIF values and are never mixed.
public record GbifPhoto(string Url, string? License, string? SourceUrl, string? Creator = null, string? RightsHolder = null);
