using Microsoft.AspNetCore.Mvc;
using PaymentsService.DTOs;
using PaymentsService.Services;
namespace PaymentsService.Controllers;

[ApiController]
[Route("api/accounts")]
public class AccountsController : ControllerBase {
    private readonly IAccountService _accountService;
    public AccountsController(IAccountService accountService) {
        _accountService = accountService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateAccount([FromHeader(Name = "X-User-Id")] Guid userId) {
        if (userId == Guid.Empty) {
            return BadRequest("Invalid user ID");
        }
        var account = await _accountService.CreateAccountAsync(userId);
        if (account == null) {
            return Conflict("Account already exists");
        }
        return CreatedAtAction(nameof(GetBalance), new { },account);
    }

    [HttpPost("deposit")]
    public async Task<IActionResult> Deposit([FromHeader(Name = "X-User-Id")] Guid userId, [FromBody] DepositRequest request) {
        if (userId == Guid.Empty) {
            return BadRequest("Invalid user ID");
        }
        if (decimal.Round(request.Amount, 2) != request.Amount) {
            return BadRequest("Amount must have at most two decimal places");
        }
        var result = await _accountService.DepositAsync(userId, request.Amount);
        if (!result) {
            return NotFound("Account not found");
        }
        return Ok(new {Message = "Account replenished successfully", Amount = request.Amount});
    }

    [HttpGet("balance")]
    public async Task<IActionResult> GetBalance([FromHeader(Name = "X-User-Id")] Guid userId) {
        if (userId == Guid.Empty) {
            return BadRequest("Invalid user ID");
        }
        var balance = await _accountService.GetBalanceAsync(userId);
        if (balance == null) {
            return NotFound("Account not found");
        }
        return Ok(new {UserId = userId, Balance = balance.Value});
    }
}