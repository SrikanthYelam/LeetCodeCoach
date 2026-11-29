using LeetCodeCoach.Api.DTOs;
using LeetCodeCoach.Application.Exceptions;
using LeetCodeCoach.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LeetCodeCoach.Api.Controllers;

[ApiController]
[Route("api/practice")]
public class PracticeController : ControllerBase
{
    private readonly IPracticeHistoryService _practiceHistoryService;

    public PracticeController(IPracticeHistoryService practiceHistoryService)
    {
        _practiceHistoryService = practiceHistoryService;
    }

    [HttpPost]
    public async Task<ActionResult<PracticeAttemptDto>> RecordAttempt(
        [FromBody] RecordAttemptRequestDto requestDto, CancellationToken cancellationToken)
    {
        try
        {
            var attempt = await _practiceHistoryService.RecordAttemptAsync(requestDto.ToModel(), cancellationToken);
            return CreatedAtAction(nameof(GetHistory), new { problemId = attempt.ProblemId }, attempt.ToDto());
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

    [HttpPut("{id}")]
    public async Task<ActionResult<PracticeAttemptDto>> UpdateAttempt(
        int id, [FromBody] UpdateAttemptRequestDto requestDto, CancellationToken cancellationToken)
    {
        try
        {
            var attempt = await _practiceHistoryService.UpdateAttemptAsync(id, requestDto.ToModel(), cancellationToken);
            return Ok(attempt.ToDto());
        }
        catch (PracticeAttemptNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAttempt(int id, CancellationToken cancellationToken)
    {
        try
        {
            await _practiceHistoryService.DeleteAttemptAsync(id, cancellationToken);
            return NoContent();
        }
        catch (PracticeAttemptNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }

    [HttpGet("history")]
    public async Task<ActionResult<List<PracticeAttemptDto>>> GetHistory(
        [FromQuery] int? problemId, CancellationToken cancellationToken)
    {
        var history = await _practiceHistoryService.GetHistoryAsync(problemId, cancellationToken);
        return Ok(history.Select(a => a.ToDto()).ToList());
    }

    [HttpGet("weak-patterns")]
    public async Task<ActionResult<List<PatternStatsDto>>> GetWeakPatterns(CancellationToken cancellationToken)
    {
        var stats = await _practiceHistoryService.GetPatternStatsAsync(cancellationToken);
        var weakestFirst = stats.OrderBy(s => s.SuccessRate).ThenByDescending(s => s.Failed).ToList();
        return Ok(weakestFirst.Select(s => s.ToDto()).ToList());
    }

    [HttpGet("stats")]
    public async Task<ActionResult<PracticeStatsSummaryDto>> GetStats(CancellationToken cancellationToken)
    {
        var summary = await _practiceHistoryService.GetStatsAsync(cancellationToken);
        return Ok(summary.ToDto());
    }
}
