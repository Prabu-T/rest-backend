using System.ComponentModel.DataAnnotations;

namespace RestBackend.Api.Dtos;

public record CreateGameDto(
    [Required] string Name, 
    string Genre,
    decimal Price,
    DateOnly ReleaseDate
);