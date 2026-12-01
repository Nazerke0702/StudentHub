using System.ComponentModel.DataAnnotations;

namespace StudentHub.ViewModels;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Поштаны енгізіңіз."), EmailAddress]
    [Display(Name = "Электрондық пошта")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Құпия сөзді енгізіңіз."), DataType(DataType.Password)]
    [Display(Name = "Құпия сөз")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Мені есте сақтау")]
    public bool RememberMe { get; set; }
}
