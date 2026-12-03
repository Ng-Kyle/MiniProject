namespace MiniProject.Models;

public static class CommentExtensions
{
    public static string AuthorName(this Comment c) => c.Member != null
        ? $"{c.Member.FirstName} {c.Member.LastName}"
        : $"{c.Reporter!.FirstName} {c.Reporter.LastName}";

    public static string AuthorEmail(this Comment c) => c.Member?.Email ?? c.Reporter!.Email;

    public static bool IsByReporter(this Comment c) => c.Reporter != null;
}