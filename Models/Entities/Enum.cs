using System;

namespace CineManager.Models.Entities;
public enum TypeSalle { 
    Salle2D = 0,
    Salle3D = 1,
    VIP = 2 
}

public enum TypeSeance {
    Normale = 0, 
    Evenement = 1
}
public enum StatutReservation {
    Payee = 0,
    Annulee = 1
}
public enum NiveauFidelite {
    Bronze = 0,
    Argent = 1,
    Or = 2 
}