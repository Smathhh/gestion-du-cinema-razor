using CineManager.dtos;

namespace CineManager.Models.ViewModels;

public sealed class CheckoutVm
{
    public SeatMapDto SeatMap { get; init; } = new();
    public List<SiegeDto> SiegesSelectionnes { get; init; } = [];
    public string? CodePromo { get; set; }
    public string? CodeBonCadeau { get; set; }
    public decimal SousTotal { get; init; }
    public decimal Remise { get; init; }
    public decimal RemiseHappyHour { get; init; }
    public string? LabelHappyHour { get; init; }
    public decimal TotalAPayer { get; init; }
    public int LockMinutesRemaining { get; init; } = 10;
    public DateTime? LockExpiresAtUtc { get; init; }
}
