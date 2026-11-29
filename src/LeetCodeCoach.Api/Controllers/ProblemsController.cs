using LeetCodeCoach.Api.DTOs;
using LeetCodeCoach.Application.Exceptions;
using LeetCodeCoach.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LeetCodeCoach.Api.Controllers;

[ApiController]
[Route("api/problems")]
public class ProblemsController : ControllerBase
{
    private readonly IProblemRepository _problemRepository;
    private readonly IProblemSnoozeService _snoozeService;

    public ProblemsController(IProblemRepository problemRepository, IProblemSnoozeService snoozeService)
    {
        _problemRepository = problemRepository;
        _snoozeService = snoozeService;
    }

    [HttpGet]
    public async Task<ActionResult<List<ProblemDto>>> GetAll(CancellationToken cancellationToken)
    {
        var problems = await _problemRepository.GetAllProblemsAsync(cancellationToken);
        return Ok(problems.Select(p => p.ToDto()).ToList());
    }

    [HttpPost("{id}/snooze")]
    public async Task<ActionResult<SnoozeResponseDto>> Snooze(
        int id, [FromBody] SnoozeRequestDto requestDto, CancellationToken cancellationToken)
    {
        try
        {
            var snooze = await _snoozeService.SnoozeAsync(id, requestDto.Days, cancellationToken);
            return Ok(new SnoozeResponseDto { ProblemId = snooze.ProblemId, RemindAtUtc = snooze.RemindAtUtc });
        }
        catch (ProblemNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete("{id}/snooze")]
    public async Task<IActionResult> Ignore(int id, CancellationToken cancellationToken)
    {
        try
        {
            await _snoozeService.IgnoreAsync(id, cancellationToken);
            return NoContent();
        }
        catch (ProblemNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }
}
