using System.Security.Claims;
using LibraryApp.Feature.EnglishLearning.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EnglishLearningController : ControllerBase
    {
        private readonly IDailyWordService _dailyWordService;

        public EnglishLearningController(IDailyWordService dailyWordService)
        {
            _dailyWordService = dailyWordService;
        }

        private Guid? GetCurrentUserId()
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                       ?? User.FindFirst("sub")?.Value
                       ?? User.FindFirst("id")?.Value
                       ?? User.FindFirst("userId")?.Value;

            if (Guid.TryParse(idClaim, out var guid))
                return guid;

            return null;
        }

        /// <summary>
        /// Gets today's published Daily 5 Words batch. Generates atomically if not already present for today (Asia/Kolkata).
        /// </summary>
        [HttpGet("DailyWords")]
        public async Task<IActionResult> GetDailyWords()
        {
            var userId = GetCurrentUserId();
            var batch = await _dailyWordService.GetOrGenerateTodayBatchAsync(userId);
            return Ok(batch);
        }

        /// <summary>
        /// Marks a vocabulary word as learned for the authenticated user.
        /// </summary>
        [Authorize]
        [HttpPost("Words/{wordId}/learned")]
        public async Task<IActionResult> MarkWordAsLearned(int wordId)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue) return Unauthorized();

            var success = await _dailyWordService.MarkWordAsLearnedAsync(userId.Value, wordId);
            return Ok(new { success, message = "Word marked as learned." });
        }
    }
}
