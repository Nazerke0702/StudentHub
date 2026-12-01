using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace StudentHub.ViewModels;

public sealed class StudentFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Атын енгізіңіз."), StringLength(60)]
    [Display(Name = "Аты")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Тегін енгізіңіз."), StringLength(60)]
    [Display(Name = "Тегі")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Мамандығын енгізіңіз."), StringLength(100)]
    [Display(Name = "Мамандығы")]
    public string Specialty { get; set; } = string.Empty;

    [Required(ErrorMessage = "Электрондық поштаны енгізіңіз."), EmailAddress(ErrorMessage = "Пошта мекенжайы дұрыс емес."), StringLength(120)]
    [Display(Name = "Электрондық пошта")]
    public string Email { get; set; } = string.Empty;

    [Range(1, 4, ErrorMessage = "Курс 1 мен 4 аралығында болуы керек.")]
    [Display(Name = "Курс")]
    public int Course { get; set; } = 1;

    [Display(Name = "Аватар")]
    public IFormFile? ProfileImage { get; set; }

    public string? ExistingImagePath { get; set; }
}
