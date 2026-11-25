namespace Project.Api.DTOs.Responses;

public class HelpFirstStageResponse
{
    public required string Text { get; set; }

    public string? MaskedName { get; set; }

    public HelpPhotoResponse? Photo { get; set; }
}
