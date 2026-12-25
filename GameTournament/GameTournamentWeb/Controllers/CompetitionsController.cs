using GameTournamentApplication.Services.CompetitionServices;
using GameTournamentApplication.Services.CompetitionServices.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GameTournamentWeb.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CompetitionsController : ControllerBase
    {
        private readonly ICompetitionService _competitionService;

        public CompetitionsController(ICompetitionService competitionService)
        {
            _competitionService = competitionService;
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([FromBody] CreateCompetitionRequest request, CancellationToken cancellationToken)
        {
            var result = await _competitionService.CreateAsync(request, cancellationToken);

            if (!result.IsSuccess)
            {
                return BadRequest(result.Errors);
            }

            return Ok(new { id = result.Value });
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var result = await _competitionService.GetAllAsync(cancellationToken);
            return Ok(result.Value);
        }

        [HttpGet("{competitionId:int}")]
        [Authorize]
        public async Task<IActionResult> GetById(int competitionId, CancellationToken cancellationToken)
        {
            var result = await _competitionService.GetByIdAsync(competitionId, cancellationToken);

            if (!result.IsSuccess)
            {
                return NotFound(result.Errors);
            }

            return Ok(result.Value);
        }

        [HttpPost("{competitionId:int}/join")]
        [Authorize]
        public async Task<IActionResult> Join(int competitionId, CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
            {
                return Unauthorized();
            }

            var result = await _competitionService.JoinAsync(competitionId, userId, cancellationToken);

            if (!result.IsSuccess)
            {
                return BadRequest(result.Errors);
            }

            return Ok(new { message = "ثبتنام در مسابقه انجام شد" });
        }

        [HttpPost("{competitionId:int}/start")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Start(int competitionId, CancellationToken cancellationToken)
        {
            var result = await _competitionService.StartAsync(competitionId, cancellationToken);

            if (!result.IsSuccess)
            {
                return BadRequest(result.Errors);
            }

            return Ok(new { message = "براکت مسابقه ایجاد شد" });
        }

        [HttpPost("{competitionId:int}/matches/{matchId:int}/result")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ReportResult(
            int competitionId,
            int matchId,
            [FromBody] ReportMatchResultRequest request,
            CancellationToken cancellationToken)
        {
            var result = await _competitionService.ReportMatchResultAsync(
                competitionId,
                matchId,
                request.WinnerPlayerId,
                cancellationToken);

            if (!result.IsSuccess)
            {
                return BadRequest(result.Errors);
            }

            return Ok(new { message = "نتیجه ثبت شد" });
        }

        private bool TryGetUserId(out int userId)
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out userId);
        }
    }
}
