using System.ComponentModel.DataAnnotations;

namespace ERR.Models;

public static class Rules
{
    public const string Password = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$";
    public const string PasswordMsg = "Use 8+ characters with upper case, lower case and a number.";
    public const string CodeMsg = "Enter the 6-digit code.";
}

public class RegisterViewModel
{
    [Required, RegularExpression("^(Donor|Beneficiary)$")]
    public string Role { get; set; } = AppRoles.Donor;

    [Required(ErrorMessage = "Enter your full name."), StringLength(80)]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Enter your email."), EmailAddress(ErrorMessage = "Enter a valid email."), StringLength(254)]
    public string Email { get; set; } = "";

    [RegularExpression(@"^\+?\d{10,13}$", ErrorMessage = "Enter a valid mobile number.")]
    public string? PhoneNumber { get; set; }

    [StringLength(100)]
    public string? OrgName { get; set; }

    [Required(ErrorMessage = "Enter a password."), RegularExpression(Rules.Password, ErrorMessage = Rules.PasswordMsg), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Confirm your password."), Compare(nameof(Password), ErrorMessage = "Passwords do not match."), DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Enter your email."), EmailAddress(ErrorMessage = "Enter a valid email.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Enter your password."), DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

public class VerifyOtpViewModel
{
    [Required]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = Rules.CodeMsg), RegularExpression(@"^\d{6}$", ErrorMessage = Rules.CodeMsg)]
    public string Code { get; set; } = "";
}

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Enter your email."), EmailAddress(ErrorMessage = "Enter a valid email.")]
    public string Email { get; set; } = "";
}

public class ResetPasswordViewModel
{
    [Required]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = Rules.CodeMsg), RegularExpression(@"^\d{6}$", ErrorMessage = Rules.CodeMsg)]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = "Enter a new password."), RegularExpression(Rules.Password, ErrorMessage = Rules.PasswordMsg), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Confirm your password."), Compare(nameof(Password), ErrorMessage = "Passwords do not match."), DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}
