using CineManager.Models.Entities;
using System;
using System.ComponentModel.DataAnnotations;
namespace CineManager.Models.ViewModels;

public class SeanceFormVm
{
    public int Id { get; set; }
    [Required] public int FilmId { get; set; }
    [Required] public int SalleId { get; set; }
    [Required, Display(Name = "Date et heure de début")]
    public DateTime DateHeureDebut { get; set; } = DateTime.Today.AddDays(1).AddHours(18);
    public TypeSeance Type { get; set; } = TypeSeance.Normale;
}