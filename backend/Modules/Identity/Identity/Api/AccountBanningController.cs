using Identity.Core.AccountBanning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;

namespace Identity.Api;

[ApiController]
[Route("api/identity/accounts")]
[Authorize(Roles = "administrator")]
public sealed class AccountBanningController : ControllerBase
{
    private readonly AccountBanningService _accountBanning;
    private readonly AccountBanningQueries _accountBanningQueries;

    public AccountBanningController(AccountBanningService accountBanning, AccountBanningQueries accountBanningQueries)
    {
        _accountBanning = accountBanning;
        _accountBanningQueries = accountBanningQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<AccountSummaryDto>>> SearchAccounts(
        [FromQuery] string? text = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _accountBanningQueries.SearchAccountsAsync(text ?? string.Empty, page, pageSize);
    }

    [HttpGet("{userId:guid}")]
    public async Task<ActionResult<AccountDetailsDto>> GetAccount(Guid userId)
    {
        return await _accountBanningQueries.GetAccountAsync(userId);
    }

    [HttpPost("{userId:guid}/ban")]
    public async Task<ActionResult> Ban(Guid userId, BanAccountDto dto)
    {
        await _accountBanning.BanAsync(userId, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{userId:guid}/lift-ban")]
    public async Task<ActionResult> Lift(Guid userId)
    {
        await _accountBanning.LiftAsync(userId, User.GetUserId());
        return NoContent();
    }
}
