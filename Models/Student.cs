using System.ComponentModel.DataAnnotations;

namespace StudentHub.Models;

public sealed class Student
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    [Display(Name = "Аты")]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(60)]
    [Display(Name = "Тегі")]
    public string LastName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "Мамандығы")]
    public string Specialty { get; set; } = string.Empty;

    [EmailAddress, StringLength(120)]
    [Display(Name = "Электрондық пошта")]
    public string Email { get; set; } = string.Empty;

    [Range(1, 4)]
    [Display(Name = "Курс")]
    public int Course { get; set; } = 1;

    public string? ProfileImagePath { get; set; }
}
