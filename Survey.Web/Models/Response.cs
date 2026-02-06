namespace Survey.Web.Models;

public class Response
{
    public int Id { get; set; }
    public int QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public string AnswerText { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public Guid SubmissionGroupId { get; set; }
}
