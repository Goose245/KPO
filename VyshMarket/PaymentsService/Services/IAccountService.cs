using PaymentsService.Models;
namespace PaymentsService.Services;
public interface IAccountService {
    Task<Account?> CreateAccountAsync(Guid userId);
    Task<bool> DepositAsync(Guid userId, decimal amount);
    Task<decimal?> GetBalanceAsync(Guid userId);
}