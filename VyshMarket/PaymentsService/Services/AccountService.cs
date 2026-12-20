using Microsoft.EntityFrameworkCore;
using Npgsql;
using PaymentsService.Data;
using PaymentsService.Models;
namespace PaymentsService.Services;

public class AccountService : IAccountService {
    private readonly PaymentsDbContext _context;
    public AccountService(PaymentsDbContext context) {
        _context = context;
    }

    public async Task<Account?> CreateAccountAsync(Guid userId) {
        var account = new Account {Id = Guid.NewGuid(), UserId = userId, Balance = 0};
        _context.Accounts.Add(account);
        try {
            await _context.SaveChangesAsync();
            return account;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException {SqlState: PostgresErrorCodes.UniqueViolation}) {
            return null;
        }
    }

    public async Task<bool> DepositAsync(Guid userId, decimal amount) {
        var updatedRows = await _context.Accounts.Where(x => x.UserId == userId).ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Balance, x => x.Balance + amount));
        return updatedRows == 1;
    }
    public async Task<decimal?> GetBalanceAsync(Guid userId) {
        return await _context.Accounts.AsNoTracking().Where(x => x.UserId == userId).Select(x => (decimal?)x.Balance).FirstOrDefaultAsync();
    }
}