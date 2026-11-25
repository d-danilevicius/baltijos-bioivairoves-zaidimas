namespace Project.Api.DTOs.Responses;

// The two stages of the help of a GBIF task (FR-060, FR-061); it never contains the answer, the GBIF class or the coordinates
public class HelpResponse
{
    public required HelpFirstStageResponse FirstStage { get; set; }

    public required List<HelpLineResponse> SecondStage { get; set; }
}
