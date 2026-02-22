namespace KanbanBackend.DTOs
{
    public record RegisterUserRequest(string Email, string Password, string DisplayName);
    public record LoginUserRequest(string Email, string Password);
    public record AuthResponse(string Token, string Email, string DisplayName);
}
