using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Milestone1.Data;
using Milestone1.Models;

namespace Milestone1.Services;

public interface IAuthService
{
    event Action? StateChanged;

    bool IsAuthenticated { get; }

    string? Username { get; }

    Task<bool> HasAccountAsync();

    /// <summary>Creates the account. On success, the message is the recovery code.</summary>
    Task<OperationResult> RegisterAsync(string username, string password);

    Task<OperationResult> LoginAsync(string username, string password);

    Task<OperationResult> ChangePasswordAsync(string currentPassword, string newPassword);

    /// <summary>Sets a new password. On success, the message is a new recovery code.</summary>
    Task<OperationResult> ResetPasswordAsync(string username, string recoveryCode, string newPassword);

    void Lock();
}

public sealed class AuthService : IAuthService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutPeriod = TimeSpan.FromSeconds(30);

    private readonly AppDatabase _database;
    private readonly ILogger<AuthService> _logger;
    private int _failedAttempts;
    private DateTime _lockedUntil = DateTime.MinValue;

    public AuthService(AppDatabase database, ILogger<AuthService> logger)
    {
        _database = database;
        _logger = logger;
    }

    public event Action? StateChanged;

    public bool IsAuthenticated => Username is not null;

    public string? Username { get; private set; }

    public async Task<bool> HasAccountAsync()
    {
        var db = await _database.GetConnectionAsync();
        return await db.Table<AppUser>().CountAsync() > 0;
    }

    public async Task<OperationResult> RegisterAsync(string username, string password)
    {
        if (await HasAccountAsync())
        {
            return OperationResult.Failure("An account already exists.");
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            return OperationResult.Failure("Enter a username.");
        }

        var passwordError = ValidatePassword(password);
        if (passwordError is not null)
        {
            return OperationResult.Failure(passwordError);
        }

        var recoveryCode = CreateRecoveryCode();
        var db = await _database.GetConnectionAsync();
        await db.InsertAsync(new AppUser
        {
            Username = username.Trim(),
            PasswordHash = PasswordHasher.Hash(password),
            RecoveryCodeHash = PasswordHasher.Hash(recoveryCode)
        });

        _logger.LogInformation("Teacher account created.");
        return OperationResult.Success(recoveryCode);
    }

    public async Task<OperationResult> LoginAsync(string username, string password)
    {
        if (IsTemporarilyBlocked(out var blockedMessage))
        {
            return OperationResult.Failure(blockedMessage);
        }

        var user = await FindUserAsync(username);
        if (user is null || !PasswordHasher.Verify(password, user.PasswordHash))
        {
            RegisterFailedAttempt();
            return OperationResult.Failure("The username or password is not correct.");
        }

        _failedAttempts = 0;
        Username = user.Username;
        StateChanged?.Invoke();
        return OperationResult.Success("Login successful.");
    }

    public async Task<OperationResult> ChangePasswordAsync(string currentPassword, string newPassword)
    {
        if (Username is null)
        {
            return OperationResult.Failure("Log in first.");
        }

        var user = await FindUserAsync(Username);
        if (user is null || !PasswordHasher.Verify(currentPassword, user.PasswordHash))
        {
            return OperationResult.Failure("The current password is not correct.");
        }

        var passwordError = ValidatePassword(newPassword);
        if (passwordError is not null)
        {
            return OperationResult.Failure(passwordError);
        }

        user.PasswordHash = PasswordHasher.Hash(newPassword);
        var db = await _database.GetConnectionAsync();
        await db.UpdateAsync(user);
        return OperationResult.Success("Password changed.");
    }

    public async Task<OperationResult> ResetPasswordAsync(string username, string recoveryCode, string newPassword)
    {
        if (IsTemporarilyBlocked(out var blockedMessage))
        {
            return OperationResult.Failure(blockedMessage);
        }

        var user = await FindUserAsync(username);
        var code = recoveryCode.Trim().ToUpperInvariant();
        if (user is null || !PasswordHasher.Verify(code, user.RecoveryCodeHash))
        {
            RegisterFailedAttempt();
            return OperationResult.Failure("The username or recovery code is not correct.");
        }

        var passwordError = ValidatePassword(newPassword);
        if (passwordError is not null)
        {
            return OperationResult.Failure(passwordError);
        }

        var newRecoveryCode = CreateRecoveryCode();
        user.PasswordHash = PasswordHasher.Hash(newPassword);
        user.RecoveryCodeHash = PasswordHasher.Hash(newRecoveryCode);

        var db = await _database.GetConnectionAsync();
        await db.UpdateAsync(user);
        _failedAttempts = 0;
        _logger.LogInformation("Password reset with the recovery code.");
        return OperationResult.Success(newRecoveryCode);
    }

    public void Lock()
    {
        Username = null;
        StateChanged?.Invoke();
    }

    /// <summary>A PIN needs 6 digits or more. A password needs 8 characters with a letter and a digit.</summary>
    private static string? ValidatePassword(string password)
    {
        var isPin = password.Length >= 6 && password.All(char.IsAsciiDigit);
        var isPassword = password.Length >= 8 && password.Any(char.IsLetter) && password.Any(char.IsDigit);

        return isPin || isPassword
            ? null
            : "Use a PIN of 6 digits or more, or a password of 8 characters or more with letters and digits.";
    }

    private static string CreateRecoveryCode() => Convert.ToHexString(RandomNumberGenerator.GetBytes(8));

    private async Task<AppUser?> FindUserAsync(string username)
    {
        var name = username.Trim();
        var db = await _database.GetConnectionAsync();
        var users = await db.Table<AppUser>().ToListAsync();

        return users.FirstOrDefault(u => u.Username.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private bool IsTemporarilyBlocked(out string message)
    {
        var remaining = _lockedUntil - DateTime.UtcNow;
        message = $"Too many attempts. Wait {Math.Ceiling(remaining.TotalSeconds)} seconds.";
        return remaining > TimeSpan.Zero;
    }

    private void RegisterFailedAttempt()
    {
        _failedAttempts++;
        if (_failedAttempts < MaxFailedAttempts)
        {
            return;
        }

        _lockedUntil = DateTime.UtcNow.Add(LockoutPeriod);
        _failedAttempts = 0;
        _logger.LogWarning("Login blocked for a short time after repeated failures.");
    }
}