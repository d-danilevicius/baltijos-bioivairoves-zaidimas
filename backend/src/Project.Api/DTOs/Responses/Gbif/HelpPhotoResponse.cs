namespace Project.Api.DTOs.Responses;

public class HelpPhotoResponse
{
    public required string Url { get; set; }

    public string? DatasetName { get; set; }

    public required string License { get; set; }

    public string? SourceUrl { get; set; }

    public string? Creator { get; set; }

    public string? RightsHolder { get; set; }

    public string? LicenseUrl { get; set; }
}
