namespace GameBackendAPI.Models.DTOs
{
    public record RegisterRequest(string Username, string Password);
    public record LoginRequest(string Username, string Password);
    public record LoginResponse(string Token, string Username, string Role);
    public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
    public record CreateCharacterRequest(string Name, int ClassId);
    public record UpdateCharacterRequest(string Name);
    public record CreateTopupOrderRequest(int PackageId);
    public record RejectTopupRequest(string Note);

    public record AccountResponse(int Id, string Username, string Role, string AccountCode, decimal Balance, DateTime CreatedAt);
    public record CharacterResponse(int Id, string Name, int ClassId, string ClassName, int Level, int Hp, int Attack, int Defense, int AccountId);
    public record TopupPackageResponse(int Id, string Name, decimal Price, int Xu, int BonusXu, int TotalXu);
    public record TopupOrderResponse(int Id, int PackageId, string PackageName, decimal Amount, int XuReceived, string TransferContent, string Status, string? Note, DateTime CreatedAt, DateTime? ProcessedAt);
    public record AdminAccountResponse(int Id, string Username, string Role, string AccountCode, decimal Balance, int CharacterCount, DateTime CreatedAt);
    public record AdminTopupOrderResponse(int Id, int AccountId, string Username, string AccountCode, int PackageId, string PackageName, decimal Amount, int XuReceived, string TransferContent, string Status, string? Note, DateTime CreatedAt, DateTime? ProcessedAt);
}
