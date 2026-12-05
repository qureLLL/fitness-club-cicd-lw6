using LW4.FitnessClub.DTOs.Sessions;
using LW4.FitnessClub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LW4.FitnessClub.Controllers
{
    [Route("api/sessions")]
    [Authorize]
    public class TrainingSessionsController : ApiControllerBase
    {
        private readonly ITrainingSessionService _sessions;
        private readonly IClubService _club;

        public TrainingSessionsController(ITrainingSessionService sessions, IClubService club)
        {
            _sessions = sessions;
            _club = club;
        }

        // ---------- CRUD ----------
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<SessionResponseDto>>> GetAll()
        {
            return Ok(await _sessions.GetAllAsync());
        }

        [HttpGet("my")]
        public async Task<ActionResult<List<SessionResponseDto>>> GetMy()
        {
            return Ok(await _sessions.GetByUserAsync(CurrentUserId));
        }

        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<SessionResponseDto>> GetById(string id)
        {
            return Ok(await _sessions.GetByIdAsync(id, CurrentUserId, IsAdmin));
        }

        // Create = бізнес-задача 1 (той самий набір правил для клієнта й адміністратора)
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<SessionResponseDto>> Book(BookSessionDto dto)
        {
            SessionResponseDto created = await _club.BookSessionAsync(dto, CurrentUserId, IsAdmin);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<SessionResponseDto>> Update(string id, UpdateSessionDto dto)
        {
            return Ok(await _sessions.UpdateAsync(id, dto));
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Delete(string id)
        {
            await _sessions.DeleteAsync(id);
            return NoContent();
        }

        // ---------- Бізнес-задача 2: фіксація вартості ----------
        [HttpPost("{id}/calculate-price")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<SessionPriceDto>> CalculatePrice(string id)
        {
            return Ok(await _club.RecalculatePriceAsync(id, CurrentUserId, IsAdmin));
        }

        // ---------- Бізнес-задача 3: завершення, скасування, неявка ----------
        [HttpPost("{id}/complete")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<SessionOutcomeDto>> Complete(string id)
        {
            return Ok(await _club.CompleteSessionAsync(id));
        }

        [HttpPost("{id}/cancel")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<SessionOutcomeDto>> Cancel(string id)
        {
            return Ok(await _club.CancelSessionAsync(id, CurrentUserId, IsAdmin));
        }

        [HttpPost("{id}/no-show")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<SessionOutcomeDto>> NoShow(string id)
        {
            return Ok(await _club.MarkNoShowAsync(id));
        }
    }
}
