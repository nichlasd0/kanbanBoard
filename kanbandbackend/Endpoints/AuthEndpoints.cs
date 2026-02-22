using KanbanBackend.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using KanbanBackend.DTOs;

namespace KanbanBackend.Endpoints
{
    public static class AuthEndpoints
    {
        public static void MapAuthEndpoints(this WebApplication app)
        {
            var group = app.MapGroup("/api/auth");

            group.MapPost("/register", Register);
            group.MapPost("/login", Login);
            group.MapPost("/me", Me).RequireAuthorization();
        }

        private static async Task<IResult> Register(
            RegisterUserRequest request,
            UserManager<User> userManager,
            IConfiguration config)
        {
            var existingUser = await userManager.FindByEmailAsync(request.Email);
            if(existingUser is not null)
                return Results.Conflict("Email is already in use.");

            var user = new User
            {
                Email = request.Email,
                UserName = request.Email,
                DisplayName = request.DisplayName
            };

            var result = await userManager.CreateAsync(user, request.Password);

            if(!result.Succeeded)
            {
                var errors = result.Errors.Select(e => e.Description);
                return Results.BadRequest(errors);

            }

            var token = GenerateToken(user, config);
            return Results.Ok(new AuthResponse(token, user.Email, user.DisplayName));
        }
        private static async Task<IResult> Login(
            LoginUserRequest request,
            UserManager<User> userManager,
            IConfiguration config)
        {
            var user = await userManager.FindByEmailAsync(request.Email);
            if (user is null)
                return Results.Unauthorized();

            var validPassword =  await userManager.CheckPasswordAsync(user, request.Password);
            if (!validPassword)
                return Results.Unauthorized();

            var token = GenerateToken(user, config);
            return Results.Ok(new AuthResponse(token, user.Email, user.DisplayName));
        }

        private static IResult Me(ClaimsPrincipal principal, UserManager<User> userManager)
        {
            var email = principal.FindFirstValue(ClaimTypes.Email);
            var displayName = principal.FindFirstValue("displayName");
            var id = principal.FindFirstValue(ClaimTypes.NameIdentifier);

            return Results.Ok(new { id, email, displayName });
        }

        private static string GenerateToken(User user, IConfiguration config)
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(config["Jwt:Secret"]!));

            var claims = new[]
            {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Email, user.Email!),
            new Claim("displayName", user.DisplayName)
        };

            var token = new JwtSecurityToken(
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
