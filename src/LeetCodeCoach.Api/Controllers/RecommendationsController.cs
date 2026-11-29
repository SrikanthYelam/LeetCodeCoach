using LeetCodeCoach.Api.DTOs;
using LeetCodeCoach.Application.Exceptions;
using LeetCodeCoach.Application.Interfaces;
using LeetCodeCoach.Application.Models;
using LeetCodeCoach.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace LeetCodeCoach.Api.Controllers;

[ApiController]
[Route("api/recommendations")]
public class RecommendationsController : ControllerBase
{
    private readonly IProblemRecommendationService _recommendationService;

    public RecommendationsController(IProblemRecommendationService recommendationService)
    {
        _recommendationService = recommendationService;
    }

    [HttpPost]
    public async Task<ActionResult<RecommendationResponseDto>> Recommend(
        [FromBody] RecommendationRequestDto requestDto, CancellationToken cancellationToken)
    {
        Difficulty? difficulty = null;
        if (!string.IsNullOrWhiteSpace(requestDto.Difficulty))
        {
            if (!Enum.TryParse<Difficulty>(requestDto.Difficulty, ignoreCase: true, out var parsed))
            {
                return BadRequest($"Invalid difficulty '{requestDto.Difficulty}'. Expected Easy, Medium, or Hard.");
            }
            difficulty = parsed;
        }

        var request = new RecommendationRequest { Pattern = requestDto.Pattern, Difficulty = difficulty, Input = requestDto.Input };

        try
        {
            var recommendation = await _recommendationService.RecommendAsync(request, cancellationToken);
            return Ok(recommendation.ToDto());
        }
        catch (PatternNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }

    [HttpGet("today")]
    public async Task<ActionResult<RecommendationResponseDto>> Today(CancellationToken cancellationToken)
    {
        var recommendation = await _recommendationService.RecommendForTodayAsync(cancellationToken);
        return Ok(recommendation.ToDto());
    }
}
