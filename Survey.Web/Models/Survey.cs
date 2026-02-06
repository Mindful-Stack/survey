namespace Survey.Web.Models;

public class SurveyForm
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public List<Question> Questions { get; set; } = [];
}
