using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;

namespace GameBackendAPI.Services
{
    public interface IAuthService
    {
        string GenerateAccountCode();
        Task EnsureAdminCreatedAsync();
    }

    public class AuthService : IAuthService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;

        public AuthService(IServiceScopeFactory scopeFactory, IConfiguration configuration)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
        }

        public string GenerateAccountCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var result = new char[6];
            using var rng = RandomNumberGenerator.Create();
            var data = new byte[6];
            rng.GetBytes(data);
            for (int i = 0; i < 6; i++)
            {
                result[i] = chars[data[i] % chars.Length];
            }
            return "GA" + new string(result);
        }

        public async Task EnsureAdminCreatedAsync()
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Data.AppDbContext>();
            var config = _configuration;

            var adminRole = await db.Roles.FirstOrDefaultAsync<Models.Role>(r => r.Name == "Admin");
            if (adminRole == null) return;

            var adminUsername = config["SeedAdmin:Username"] ?? "admin";
            var adminPassword = config["SeedAdmin:Password"] ?? "Admin@123";

            var existingAdmin = await db.Accounts.FirstOrDefaultAsync<Models.Account>(a => a.RoleId == adminRole.Id);
            if (existingAdmin == null)
            {
                var passwordHasher = new Microsoft.AspNetCore.Identity.PasswordHasher<Models.Account>();
                var account = new Models.Account
                {
                    Username = adminUsername,
                    RoleId = adminRole.Id,
                    AccountCode = GenerateAccountCode(),
                    Balance = 0,
                    CreatedAt = DateTime.UtcNow
                };
                account.PasswordHash = passwordHasher.HashPassword(account, adminPassword);
                db.Accounts.Add(account);
                await db.SaveChangesAsync();
            }
        }
    }
}
