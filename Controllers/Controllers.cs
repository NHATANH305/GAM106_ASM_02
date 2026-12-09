using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using GameBackendAPI.Data;
using GameBackendAPI.Models;
using GameBackendAPI.Models.DTOs;
using GameBackendAPI.Services;
using Microsoft.AspNetCore.Identity;

namespace GameBackendAPI.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IAuthService _authService;
        private readonly IConfiguration _config;

        public AuthController(AppDbContext db, IAuthService authService, IConfiguration config)
        {
            _db = db;
            _authService = authService;
            _config = config;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
                return BadRequest(new { message = "Thiếu thông tin đăng ký" });

            if (await _db.Accounts.AnyAsync(a => a.Username == req.Username))
                return BadRequest(new { message = "Tên đăng ký đã tồn tại" });

            var playerRole = await _db.Roles.FirstAsync(r => r.Name == "Player");
            string code;
            do
            {
                code = _authService.GenerateAccountCode();
            } while (await _db.Accounts.AnyAsync(a => a.AccountCode == code));

            var account = new Account
            {
                Username = req.Username,
                RoleId = playerRole.Id,
                AccountCode = code,
                Balance = 0,
                CreatedAt = DateTime.UtcNow
            };
            var hasher = new PasswordHasher<Account>();
            account.PasswordHash = hasher.HashPassword(account, req.Password);

            _db.Accounts.Add(account);
            await _db.SaveChangesAsync();

            return StatusCode(201, new { id = account.Id, username = account.Username, accountCode = account.AccountCode });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest req)
        {
            var account = await _db.Accounts.Include(a => a.Role).FirstOrDefaultAsync(a => a.Username == req.Username);
            if (account == null)
                return BadRequest(new { message = "Sai tên đăng nhập hoặc mật khẩu" });

            var hasher = new PasswordHasher<Account>();
            var result = hasher.VerifyHashedPassword(account, account.PasswordHash, req.Password);
            if (result == PasswordVerificationResult.Failed)
                return BadRequest(new { message = "Sai tên đăng nhập hoặc mật khẩu" });

            var token = JwtHelper.GenerateJwtToken(account, _config);
            return Ok(new LoginResponse(token, account.Username, account.Role.Name));
        }
    }

    [Route("api/classes")]
    [ApiController]
    public class ClassesController : ControllerBase
    {
        private readonly AppDbContext _db;
        public ClassesController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> GetClasses()
        {
            var classes = await _db.CharacterClasses
                .OrderBy(c => c.Id)
                .Select(c => new {
                    id = c.Id,
                    name = c.Name,
                    baseHp = c.BaseHp,
                    baseAttack = c.BaseAttack,
                    baseDefense = c.BaseDefense,
                    hpPerLevel = c.HpPerLevel,
                    attackPerLevel = c.AttackPerLevel,
                    defensePerLevel = c.DefensePerLevel
                }).ToListAsync();
            return Ok(classes);
        }
    }

    [Route("api/topup-packages")]
    [ApiController]
    public class TopupPackagesController : ControllerBase
    {
        private readonly AppDbContext _db;
        public TopupPackagesController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> GetPackages()
        {
            var pkgs = await _db.TopupPackages
                .Where(p => p.IsActive)
                .OrderBy(p => p.Price)
                .Select(p => new TopupPackageResponse(p.Id, p.Name, p.Price, p.Xu, p.BonusXu, p.Xu + p.BonusXu))
                .ToListAsync();
            return Ok(pkgs);
        }
    }

    [Authorize]
    [Route("api/accounts")]
    [ApiController]
    public class AccountsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public AccountsController(AppDbContext db) => _db = db;

        [HttpGet("me")]
        public async Task<IActionResult> GetMe()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var acc = await _db.Accounts.Include(a => a.Role).FirstOrDefaultAsync(a => a.Id == userId);
            if (acc == null) return NotFound();

            return Ok(new AccountResponse(
                acc.Id,
                acc.Username,
                acc.Role.Name,
                acc.AccountCode,
                acc.Balance,
                DateTime.SpecifyKind(acc.CreatedAt, DateTimeKind.Utc)
            ));
        }

        [HttpPut("me/password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var acc = await _db.Accounts.FindAsync(userId);
            if (acc == null) return NotFound();

            var hasher = new PasswordHasher<Account>();
            var verify = hasher.VerifyHashedPassword(acc, acc.PasswordHash, req.CurrentPassword);
            if (verify == PasswordVerificationResult.Failed)
                return BadRequest(new { message = "Mật khẩu hiện tại không đúng" });

            acc.PasswordHash = hasher.HashPassword(acc, req.NewPassword);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }

    [Authorize]
    [Route("api/characters")]
    [ApiController]
    public class CharactersController : ControllerBase
    {
        private readonly AppDbContext _db;
        public CharactersController(AppDbContext db) => _db = db;

        private static CharacterResponse MapToDto(Character c) => new CharacterResponse(
            c.Id, c.Name, c.ClassId, c.CharacterClass.Name, c.Level, c.Hp, c.Attack, c.Defense, c.AccountId
        );

        private static (int hp, int attack, int defense) CalculateStats(CharacterClass cls, int level)
        {
            int hp = cls.BaseHp + (level - 1) * cls.HpPerLevel;
            int attack = cls.BaseAttack + (level - 1) * cls.AttackPerLevel;
            int defense = cls.BaseDefense + (level - 1) * cls.DefensePerLevel;
            return (hp, attack, defense);
        }

        [HttpGet]
        public async Task<IActionResult> GetMyCharacters()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var chars = await _db.Characters
                .Include(c => c.CharacterClass)
                .Where(c => c.AccountId == userId)
                .OrderBy(c => c.Id)
                .Select(c => MapToDto(c))
                .ToListAsync();
            return Ok(chars);
        }

        [HttpPost]
        public async Task<IActionResult> CreateCharacter([FromBody] CreateCharacterRequest req)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (string.IsNullOrWhiteSpace(req.Name) || req.Name.Length < 2 || req.Name.Length > 50)
                return BadRequest(new { message = "Tên nhân vật từ 2 đến 50 ký tự" });

            var cls = await _db.CharacterClasses.FindAsync(req.ClassId);
            if (cls == null) return BadRequest(new { message = "Lớp nhân vật không tồn tại" });

            var (hp, attack, defense) = CalculateStats(cls, 1);
            var character = new Character
            {
                Name = req.Name,
                ClassId = cls.Id,
                AccountId = userId,
                Level = 1,
                Hp = hp,
                Attack = attack,
                Defense = defense
            };

            _db.Characters.Add(character);
            await _db.SaveChangesAsync();

            await _db.Entry(character).Reference(c => c.CharacterClass).LoadAsync();
            return StatusCode(201, MapToDto(character));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCharacterName(int id, [FromBody] UpdateCharacterRequest req)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var character = await _db.Characters.Include(c => c.CharacterClass).FirstOrDefaultAsync(c => c.Id == id && c.AccountId == userId);
            if (character == null) return NotFound(new { message = "Không tìm thấy nhân vật" });

            if (string.IsNullOrWhiteSpace(req.Name) || req.Name.Length < 2 || req.Name.Length > 50)
                return BadRequest(new { message = "Tên nhân vật từ 2 đến 50 ký tự" });

            character.Name = req.Name;
            await _db.SaveChangesAsync();
            return Ok(MapToDto(character));
        }

        [HttpPost("{id}/level-up")]
        public async Task<IActionResult> LevelUp(int id)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var character = await _db.Characters.Include(c => c.CharacterClass).FirstOrDefaultAsync(c => c.Id == id && c.AccountId == userId);
            if (character == null) return NotFound(new { message = "Không tìm thấy nhân vật" });

            if (character.Level >= 100)
                return Conflict(new { message = "Nhân vật đã đạt cấp tối đa (100)" });

            character.Level++;
            var (hp, attack, defense) = CalculateStats(character.CharacterClass, character.Level);
            character.Hp = hp;
            character.Attack = attack;
            character.Defense = defense;

            await _db.SaveChangesAsync();
            return Ok(MapToDto(character));
        }
    }

    [Authorize]
    [Route("api/topups")]
    [ApiController]
    public class TopupsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public TopupsController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> GetMyOrders()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var orders = await _db.TopupOrders
                .Include(o => o.TopupPackage)
                .Where(o => o.AccountId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .Select(o => new TopupOrderResponse(
                    o.Id, o.PackageId, o.TopupPackage.Name, o.Amount, o.XuReceived, o.TransferContent,
                    o.Status.ToString(), o.Note,
                    DateTime.SpecifyKind(o.CreatedAt, DateTimeKind.Utc),
                    o.ProcessedAt.HasValue ? DateTime.SpecifyKind(o.ProcessedAt.Value, DateTimeKind.Utc) : null
                ))
                .ToListAsync();
            return Ok(orders);
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] CreateTopupOrderRequest req)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var pkg = await _db.TopupPackages.FindAsync(req.PackageId);
            if (pkg == null || !pkg.IsActive)
                return BadRequest(new { message = "Gói nạp không tồn tại hoặc đã ngừng bán" });

            bool hasPending = await _db.TopupOrders.AnyAsync(o => o.AccountId == userId && o.Status == TopupStatus.Pending);
            if (hasPending)
                return Conflict(new { message = "Bạn đang có đơn nạp chờ duyệt. Hãy chờ admin xử lý hoặc hủy đơn đó." });

            var account = await _db.Accounts.FindAsync(userId);
            var order = new TopupOrder
            {
                AccountId = userId,
                PackageId = pkg.Id,
                Amount = pkg.Price,
                XuReceived = pkg.Xu + pkg.BonusXu,
                TransferContent = account!.AccountCode,
                Status = TopupStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _db.TopupOrders.Add(order);
            await _db.SaveChangesAsync();

            return StatusCode(201, new TopupOrderResponse(
                order.Id, order.PackageId, pkg.Name, order.Amount, order.XuReceived, order.TransferContent,
                order.Status.ToString(), order.Note,
                DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc), null
            ));
        }

        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> CancelOrder(int id)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var order = await _db.TopupOrders.Include(o => o.TopupPackage).FirstOrDefaultAsync(o => o.Id == id && o.AccountId == userId);
            if (order == null) return NotFound(new { message = "Không tìm thấy đơn nạp của bạn" });

            if (order.Status != TopupStatus.Pending)
                return Conflict(new { message = "Đơn này đã được xử lý, không hủy được" });

            order.Status = TopupStatus.Cancelled;
            order.ProcessedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return Ok(new TopupOrderResponse(
                order.Id, order.PackageId, order.TopupPackage.Name, order.Amount, order.XuReceived, order.TransferContent,
                order.Status.ToString(), order.Note,
                DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc),
                DateTime.SpecifyKind(order.ProcessedAt.Value, DateTimeKind.Utc)
            ));
        }
    }

    [Authorize(Roles = "Admin")]
    [Route("api/admin")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _db;
        public AdminController(AppDbContext db) => _db = db;

        [HttpGet("topups")]
        public async Task<IActionResult> GetTopups([FromQuery] TopupStatus? status)
        {
            var query = _db.TopupOrders
                .Include(o => o.Account)
                .Include(o => o.TopupPackage)
                .AsQueryable();

            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
                if (status.Value == TopupStatus.Pending)
                    query = query.OrderBy(o => o.CreatedAt);
                else
                    query = query.OrderByDescending(o => o.CreatedAt);
            }
            else
            {
                query = query.OrderByDescending(o => o.CreatedAt);
            }

            var list = await query.Select(o => new AdminTopupOrderResponse(
                o.Id, o.AccountId, o.Account.Username, o.Account.AccountCode,
                o.PackageId, o.TopupPackage.Name, o.Amount, o.XuReceived, o.TransferContent,
                o.Status.ToString(), o.Note,
                DateTime.SpecifyKind(o.CreatedAt, DateTimeKind.Utc),
                o.ProcessedAt.HasValue ? DateTime.SpecifyKind(o.ProcessedAt.Value, DateTimeKind.Utc) : null
            )).ToListAsync();

            return Ok(list);
        }

        [HttpPut("topups/{id}/approve")]
        public async Task<IActionResult> ApproveTopup(int id)
        {
            var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                var order = await _db.TopupOrders.FindAsync(id);
                if (order == null) return NotFound(new { message = "Không tìm thấy đơn nạp" });

                if (order.Status != TopupStatus.Pending)
                    return Conflict(new { message = "Đơn đã được xử lý trước đó" });

                order.Status = TopupStatus.Approved;
                order.ProcessedAt = DateTime.UtcNow;
                order.ProcessedById = adminId;

                var account = await _db.Accounts.FindAsync(order.AccountId);
                if (account != null)
                {
                    account.Balance += order.XuReceived;
                }

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();
                return NoContent();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        [HttpPut("topups/{id}/reject")]
        public async Task<IActionResult> RejectTopup(int id, [FromBody] RejectTopupRequest req)
        {
            var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (string.IsNullOrWhiteSpace(req.Note) || req.Note.Length < 3 || req.Note.Length > 255)
                return BadRequest(new { message = "Lý do từ chối từ 3 đến 255 ký tự" });

            var order = await _db.TopupOrders.FindAsync(id);
            if (order == null) return NotFound(new { message = "Không tìm thấy đơn nạp" });

            if (order.Status != TopupStatus.Pending)
                return Conflict(new { message = "Đơn đã được xử lý trước đó" });

            order.Status = TopupStatus.Rejected;
            order.Note = req.Note;
            order.ProcessedAt = DateTime.UtcNow;
            order.ProcessedById = adminId;

            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("accounts")]
        public async Task<IActionResult> GetAccounts()
        {
            var list = await _db.Accounts
                .Include(a => a.Role)
                .Include(a => a.Characters)
                .OrderBy(a => a.Id)
                .Select(a => new AdminAccountResponse(
                    a.Id, a.Username, a.Role.Name, a.AccountCode, a.Balance, a.Characters.Count,
                    DateTime.SpecifyKind(a.CreatedAt, DateTimeKind.Utc)
                )).ToListAsync();
            return Ok(list);
        }

        [HttpGet("characters")]
        public async Task<IActionResult> GetCharacters()
        {
            var list = await _db.Characters
                .Include(c => c.CharacterClass)
                .Include(c => c.Account)
                .OrderBy(c => c.Id)
                .Select(c => new {
                    id = c.Id,
                    name = c.Name,
                    classId = c.ClassId,
                    className = c.CharacterClass.Name,
                    level = c.Level,
                    hp = c.Hp,
                    attack = c.Attack,
                    defense = c.Defense,
                    accountId = c.AccountId,
                    ownerUsername = c.Account.Username
                }).ToListAsync();
            return Ok(list);
        }

        [HttpDelete("characters/{id}")]
        public async Task<IActionResult> DeleteCharacter(int id)
        {
            var character = await _db.Characters.FindAsync(id);
            if (character == null) return NotFound(new { message = "Không tìm thấy nhân vật" });

            _db.Characters.Remove(character);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
