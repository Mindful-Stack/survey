namespace Survey.Web.Models;

public class Question
{
    public int Id { get; set; }
    public int SurveyFormId { get; set; }
    public SurveyForm SurveyForm { get; set; } = null!;
    public string Text { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public List<Response> Responses { get; set; } = [];
}
