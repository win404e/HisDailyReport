namespace HisDailyReport.Core.Models;

public class PmpaDepartmentRow
{
    public string Department { get; set; } = string.Empty;
    public int FirstVisit { get; set; }
    public int FirstForDep { get; set; }
    public int Revisit { get; set; }
    public int Sum => FirstVisit + FirstForDep + Revisit;
}