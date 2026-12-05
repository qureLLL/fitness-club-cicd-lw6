using LW4.FitnessClub.DTOs.Memberships;
using LW4.FitnessClub.DTOs.Sessions;
using LW4.FitnessClub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LW4.FitnessClub.Controllers
{
    [Route("api/memberships")]
    [Authorize]
    public class MembershipsController : ApiControllerBase
    {
        private readonly IMembershipService _service;

        public MembershipsController(IMembershipService service)
        {
            _service = service;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<MembershipResponseDto>>> GetAll()
        {
            return Ok(await _service.GetAllAsync());
        }

        [HttpGet("my")]
        public async Task<ActionResult<List<MembershipResponseDto>>> GetMy()
        {
            return Ok(await _service.GetByUserAsync(CurrentUserId));
        }

        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<MembershipResponseDto>> GetById(string id)
        {
            return Ok(await _service.GetByIdAsync(id, CurrentUserId, IsAdmin));
        }

        [HttpGet("{id}/sessions")]
        public async Task<ActionResult<List<SessionResponseDto>>> GetSessions(string id)
        {
            return Ok(await _service.GetSessionsAsync(id, CurrentUserId, IsAdmin));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<MembershipResponseDto>> Create(CreateMembershipDto dto)
        {
            MembershipResponseDto created = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<MembershipResponseDto>> Update(string id, UpdateMembershipDto dto)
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
