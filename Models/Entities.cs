using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GameBackendAPI.Models
{
    public class Role
    {
        public int Id { get; set; }
        [Required, MaxLength(50)]
        public string Name { get; set; } = string.Empty;
        public ICollection<Account> Accounts { get; set; } = new List<Account>();
    }

    public class Account
    {
        public int Id { get; set; }
        [Required, MaxLength(50)]
        public string Username { get; set; } = string.Empty;
        [Required]
        public string PasswordHash { get; set; } = string.Empty;
        [Required, MaxLength(20)]
        public string AccountCode { get; set; } = string.Empty;
        [Column(TypeName = "decimal(18,2)")]
        public decimal Balance { get; set; } = 0;
        public int RoleId { get; set; }
        public Role Role { get; set; } = null!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Character> Characters { get; set; } = new List<Character>();
        public ICollection<TopupOrder> UserOrders { get; set; } = new List<TopupOrder>();
        public ICollection<TopupOrder> ProcessedOrders { get; set; } = new List<TopupOrder>();
    }

    public class CharacterClass
    {
        public int Id { get; set; }
        [Required, MaxLength(50)]
        public string Name { get; set; } = string.Empty;
        public int BaseHp { get; set; }
        public int BaseAttack { get; set; }
        public int BaseDefense { get; set; }
        public int HpPerLevel { get; set; }
        public int AttackPerLevel { get; set; }
        public int DefensePerLevel { get; set; }

        public ICollection<Character> Characters { get; set; } = new List<Character>();
    }

    public class Character
    {
        public int Id { get; set; }
        [Required, MaxLength(50)]
        public string Name { get; set; } = string.Empty;
        public int Level { get; set; } = 1;
        public int Hp { get; set; }
        public int Attack { get; set; }
        public int Defense { get; set; }

        public int AccountId { get; set; }
        public Account Account { get; set; } = null!;

        public int ClassId { get; set; }
        public CharacterClass CharacterClass { get; set; } = null!;
    }

    public enum TopupStatus
    {
        Pending,
        Approved,
        Rejected,
        Cancelled
    }

    public class TopupPackage
    {
        public int Id { get; set; }
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }
        public int Xu { get; set; }
        public int BonusXu { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<TopupOrder> TopupOrders { get; set; } = new List<TopupOrder>();
    }

    public class TopupOrder
    {
        public int Id { get; set; }
        public int AccountId { get; set; }
        public Account Account { get; set; } = null!;

        public int PackageId { get; set; }
        public TopupPackage TopupPackage { get; set; } = null!;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }
        public int XuReceived { get; set; }
        [Required, MaxLength(20)]
        public string TransferContent { get; set; } = string.Empty;

        public TopupStatus Status { get; set; } = TopupStatus.Pending;
        [MaxLength(255)]
        public string? Note { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ProcessedAt { get; set; }

        public int? ProcessedById { get; set; }
        public Account? ProcessedBy { get; set; }
    }
}
