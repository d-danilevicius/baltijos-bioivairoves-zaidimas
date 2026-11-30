namespace Project.Api.Entities;

// A stored copy of a GBIF observation used for the tasks of a class (NFR-021)
public class Observation
{
    public Guid Id { get; set; }

    public Guid ClassId { get; set; }

    public long GbifKey { get; set; }

    // GBIF key of the species; used to ask GBIF for its Lithuanian name (feature 025)
    public long? SpeciesKey { get; set; }

    public required string Species { get; set; }

    public string? GbifClass { get; set; }

    public string? Family { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public string? Locality { get; set; }

    public DateOnly? ObservedOn { get; set; }

    public string? DatasetName { get; set; }

    public string? License { get; set; }

    // IUCN Red List category given by GBIF; VU, EN and CR mean a protected species (VT-020)
    public string? IucnCategory { get; set; }

    public Season Season { get; set; }

    // The Lithuanian name of the species given by GBIF; it is never made up (FR-062)
    public string? LithuanianName { get; set; }

    // An allowed photo of the observation: the address, the short licence text and the page of the photo (VT-032)
    public string? PhotoUrl { get; set; }

    public string? PhotoLicense { get; set; }

    public string? PhotoSourceUrl { get; set; }

    // The credit that the licence of the photo needs: the creator and, separately, the rights holder (FR-028)
    public string? PhotoCreator { get; set; }

    public string? PhotoRightsHolder { get; set; }
}
