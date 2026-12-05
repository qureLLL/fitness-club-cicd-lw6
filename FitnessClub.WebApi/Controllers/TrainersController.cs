using LW4.FitnessClub.DTOs.Sessions;
using LW4.FitnessClub.DTOs.Trainers;
using LW4.FitnessClub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LW4.FitnessClub.Controllers
{
    [Route("api/trainers")]
    public class TrainersController : ApiControllerBase
    {
        private readonly ITrainerService _service;
        private readonly IClubService _club;

        public TrainersController(ITrainerService service, IClubService club)
        {
            _service = service;
            _club = club;
        }

        [HttpGet]
        public async Task<ActionResult<List<TrainerResponseDto>>> GetAll([FromQuery] bool activeOnly = false)
        {
            return Ok(await _service.GetAllAsync(activeOnly));
        }

        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TrainerResponseDto>> GetById(string id)
        {
            return Ok(await _service.GetByIdAsync(id));
        }

        [HttpGet("{id}/schedule")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<SessionResponseDto>>> GetSchedule(string id)
        {
            return Ok(await _service.GetScheduleAsync(id));
        }

        // Бізнес-задача 2 — попередній розрахунок вартості для клієнта
        [HttpGet("{id}/price")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<SessionPriceDto>> GetPrice(string id, [FromQuery] string membershipId,
            [FromQuery] int durationMinutes = 60)
        {
            return Ok(await _club.QuotePriceAsync(id, membershipId, durationMinutes, CurrentUserId, IsAdmin));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<TrainerResponseDto>> Create(CreateTrainerDto dto)
        {
            TrainerResponseDto created = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<TrainerResponseDto>> Update(string id, UpdateTrainerDto dto)
        {
            return Ok(await _service.UpdateAsync(id, dto));
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Delete(string id)
        {
            await _service.DeleteAsync(id);
            return NoContent();
        }
    }
}
