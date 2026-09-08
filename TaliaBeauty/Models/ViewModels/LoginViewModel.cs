using System.ComponentModel.DataAnnotations;

namespace TaliaBeauty.Models.ViewModels;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "ایمیل الزامی است"), EmailAddress(ErrorMessage = "ایمیل معتبر نیست")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "رمز عبور الزامی است")]
    public string Password { get; set; } = "";

    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
