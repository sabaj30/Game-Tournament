using GameTournamentApplication.Services.WalletServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GameTournamentWeb.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WalletController : ControllerBase
    {
        private readonly IWalletService _walletService;

        public WalletController(IWalletService walletService)
        {
            _walletService = walletService;
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetMyWallet(CancellationToken cancellationToken)
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(value, out var userId))
            {
                return Unauthorized();
            }

            var result = await _walletService.GetMyWalletAsync(userId, cancellationToken);
            return Ok(result.Value);
        }

        [HttpGet("leaderboard")]
        [Authorize]
        public async Task<IActionResult> GetLeaderboard([FromQuery] int top = 10, CancellationToken cancellationToken = default)
        {
            var result = await _walletService.GetLeaderboardAsync(top, cancellationToken);
            return Ok(result.Value);
        }
    }
}
