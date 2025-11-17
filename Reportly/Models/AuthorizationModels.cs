using System.ComponentModel.DataAnnotations;

namespace Reportly.Models;

public class LoginModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    public string Password { get; set; }
}

public class SignUpModel
{
    [Required]
    public string Name { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    [MinLength(8)]
    public string Password { get; set; }

    [Compare(nameof(Password))]
    public string ConfirmPassword { get; set; }
}

public class ConfirmSignUpModel
{
    [Required]
    public string Email { get; set; }

    [Required]
    public string Code { get; set; }
}