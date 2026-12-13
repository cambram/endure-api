namespace Endure.Application.Modules.Users.Dtos;

public sealed record RegisterUserRequest(string? Email, string? Password, string? Timezone);
