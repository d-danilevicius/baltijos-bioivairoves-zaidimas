using System.ComponentModel.DataAnnotations;

namespace Project.Api.DTOs.Requests;

public class LoginRequest
{
    [Required(ErrorMessage = "Required")]
    [StringLength(254, ErrorMessage = "TooLong")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Required")]
    [StringLength(128, ErrorMessage = "TooLong")]
    public string Password { get; set; } = string.Empty;
}
