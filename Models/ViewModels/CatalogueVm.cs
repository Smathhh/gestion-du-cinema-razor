using CineManager.dtos;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CineManager.Models.ViewModels;

public class CatalogueVm
{
    public FilmFilterVm Filter { get; set; } = new();

    public IReadOnlyList<FilmCardVm> Films { get; set; } = Array.Empty<FilmCardVm>();

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public bool HasPreviousPage { get; set; }
    public bool HasNextPage { get; set; }

    public List<SelectListItem> Genres { get; set; } = new();
    public List<SelectListItem> ClassificationsAge { get; set; } = new();
    public List<SelectListItem> Realisateurs { get; set; } = new();

    public static CatalogueVm FromPagedResult(
        PagedResult<FilmCardDto> pagedResult,
        FilmFilterVm filter,
        IEnumerable<string> genres,
        IEnumerable<string> classificationsAge,
        IEnumerable<string> realisateurs)
    {
        return new CatalogueVm
        {
            Filter = filter,
            Films = pagedResult.Items.Select(FilmCardVm.FromDto).ToList(),
            Page = pagedResult.Page,
            PageSize = pagedResult.PageSize,
            TotalCount = pagedResult.TotalCount,
            TotalPages = pagedResult.TotalPages,
            HasPreviousPage = pagedResult.HasPreviousPage,
            HasNextPage = pagedResult.HasNextPage,
            Genres = genres
                .Select(g => new SelectListItem(g, g, string.Equals(g, filter.Genre, StringComparison.OrdinalIgnoreCase)))
                .ToList(),
            ClassificationsAge = classificationsAge
                .Select(c => new SelectListItem(c, c, string.Equals(c, filter.AgeRating, StringComparison.OrdinalIgnoreCase)))
                .ToList(),
            Realisateurs = realisateurs
                .Select(r => new SelectListItem(r, r, string.Equals(r, filter.Director, StringComparison.OrdinalIgnoreCase)))
                .ToList()
        };
    }
}