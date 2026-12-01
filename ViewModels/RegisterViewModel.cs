using System.ComponentModel.DataAnnotations;

namespace StudentHub.ViewModels;

public sealed class RegisterViewModel
{
    [Required(ErrorMessage = "Поштаны енгізіңіз."), EmailAddress]
    [Display(Name = "Электрондық пошта")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Құпия сөзді енгізіңіз."), DataType(DataType.Password), MinLength(8)]
    [Display(Name = "Құпия сөз")]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Құпия сөздер сәйкес емес.")]
    [Display(Name = "Құпия сөзді растау")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
