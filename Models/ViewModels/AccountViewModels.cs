using System.ComponentModel.DataAnnotations;

namespace CineManager.Models.ViewModels;

public class RegisterVm
{
    [Required(ErrorMessage = "Veuillez saisir votre nom complet.")]
    [StringLength(100, ErrorMessage = "Le nom complet ne peut pas dépasser 100 caractères.")]
    [Display(Name = "Nom complet")]
    public string NomComplet { get; set; } = "";

    [Required(ErrorMessage = "Veuillez saisir votre adresse email.")]
    [EmailAddress(ErrorMessage = "Veuillez saisir une adresse email valide.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Veuillez choisir un mot de passe.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Veuillez confirmer votre mot de passe.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    [Display(Name = "Confirmer le mot de passe")]
    public string ConfirmPassword { get; set; } = "";
}

public class LoginVm
{
    [Required(ErrorMessage = "Veuillez saisir votre adresse email.")]
    [EmailAddress(ErrorMessage = "Veuillez saisir une adresse email valide.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Veuillez saisir votre mot de passe.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string Password { get; set; } = "";

    [Display(Name = "Se souvenir de moi")]
    public bool RememberMe { get; set; }
}

public class ForgotPasswordVm
{
    [Required(ErrorMessage = "Veuillez saisir votre adresse email.")]
    [EmailAddress(ErrorMessage = "Veuillez saisir une adresse email valide.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";
}

public class ResetPasswordVm
{
    [Required(ErrorMessage = "Adresse email requise.")]
    [EmailAddress(ErrorMessage = "Adresse email invalide.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required]
    public string Token { get; set; } = "";

    [Required(ErrorMessage = "Veuillez saisir un nouveau mot de passe.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nouveau mot de passe")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Veuillez confirmer le mot de passe.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    [Display(Name = "Confirmer le mot de passe")]
    public string ConfirmPassword { get; set; } = "";
}

public class ProfileVm
{
    [Required(ErrorMessage = "Veuillez saisir votre nom complet.")]
    [StringLength(100)]
    [Display(Name = "Nom complet")]
    public string NomComplet { get; set; } = "";

    public string Email { get; set; } = "";
    public DateTime DateInscription { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe actuel")]
    public string? CurrentPassword { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Nouveau mot de passe")]
    public string? NewPassword { get; set; }

    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Les nouveaux mots de passe ne correspondent pas.")]
    [Display(Name = "Confirmer le nouveau mot de passe")]
    public string? ConfirmNewPassword { get; set; }

    public CarteFidelite? CarteFidelite { get; set; }
    public List<FavoriVm> Favoris { get; set; } = new();
    public List<BonCadeau> BonsCadeaux { get; set; } = new();
}

public class FavoriVm
{
    public int FilmId { get; set; }
    public string Titre { get; set; } = "";
    public string Genre { get; set; } = "";
    public string? AfficheUrl { get; set; }
    public int NbSeancesAVenir { get; set; }
}
