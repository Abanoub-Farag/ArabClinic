namespace ArabClinic.Application.Accounts;

public interface IAccountService
{
    Task<AccountResult> RegisterAsync(RegisterAccountRequest request);

    Task<AccountResult> LoginAsync(LoginAccountRequest request);

    Task LogoutAsync();

    Task<AccountProfile?> GetProfileAsync(string userId);

    Task<AccountResult> UpdateProfileAsync(string userId, UpdateAccountProfileRequest request);

    Task<AccountResult> ChangePasswordAsync(string userId, string currentPassword, string newPassword);

    Task<(string UserId, string Token)?> CreateEmailConfirmationTokenAsync(string email);

    Task<AccountResult> ConfirmEmailAsync(string userId, string token);

    Task<string?> CreatePasswordResetTokenAsync(string email);

    Task<AccountResult> ResetPasswordAsync(string email, string token, string newPassword);

    Task<AccountResult> AdminResetPasswordAsync(string userId, string newPassword);

    Task<AccountResult> SetAccountEnabledAsync(string userId, bool enabled);
}