namespace ArabClinic.Application.Accounts;

public interface IAccountService
{
    Task<AccountResult> RegisterAsync(RegisterAccountRequest request);

    Task<AccountResult> LoginAsync(LoginAccountRequest request);

    Task LogoutAsync();

    Task<AccountProfile?> GetProfileAsync(string userId);

    Task<AccountResult> UpdateProfileAsync(string userId, UpdateAccountProfileRequest request);

    Task<AccountResult> ChangePasswordAsync(string userId, string currentPassword, string newPassword);
}
