namespace LeetCodeCoach.Application.Exceptions;

public class PracticeAttemptNotFoundException : Exception
{
    public PracticeAttemptNotFoundException(int attemptId)
        : base($"No practice attempt found with id {attemptId}.")
    {
    }
}
