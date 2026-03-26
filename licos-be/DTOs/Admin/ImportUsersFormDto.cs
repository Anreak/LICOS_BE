using Microsoft.AspNetCore.Http;

namespace licos_be.DTOs.Admin;

public class ImportUsersFormDto
{
    public IFormFile File { get; set; } = default!;
    public string DefaultRole { get; set; } = "MEMBER";
}
