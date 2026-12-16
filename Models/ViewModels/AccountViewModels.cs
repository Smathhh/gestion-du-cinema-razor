using System.ComponentModel.DataAnnotations;
namespace CineManager.Models.ViewModels;
public class RegisterVm
{
    [Required, StringLength(100)] public string NomComplet { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    [DataType(DataType.Password),
    Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas")]
    public string ConfirmPassword { get; set; } = "";
}
public class LoginVm
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    [Display(Name = "Se souvenir de moi")] public bool RememberMe { get; set; }
}