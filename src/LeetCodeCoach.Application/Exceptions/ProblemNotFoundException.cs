namespace LeetCodeCoach.Application.Exceptions;

public class ProblemNotFoundException : Exception
{
    public ProblemNotFoundException(int problemId)
        : base($"No problem found with id {problemId}.")
    {
    }
}
