namespace LeetCodeCoach.Application.Exceptions;

public class PatternNotFoundException : Exception
{
    public PatternNotFoundException(string pattern)
        : base($"No problems found for pattern '{pattern}'.")
    {
    }
}
