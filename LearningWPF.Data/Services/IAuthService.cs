using LearningWPF.Data.Models;

namespace LearningWPF.Data.Services;

public interface IAuthService
{
    Task<AuthenticatedUser> SignUpAsync(
        string name,
        string login,
        string password,
        CancellationToken cancellationToken = default);

    Task<AuthenticatedUser> SignInAsync(
        string login,
        string password,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GameAccountDto>> GetAccountsAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<GameAccountDto> CreateAccountAsync(
        int userId,
        string nickName,
        CancellationToken cancellationToken = default);
}
