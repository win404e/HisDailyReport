namespace HisDailyReport.Core.Models;

public class DailyReportData
{
    public DateTime ReportDate { get; set; }

    // --- กลุ่ม PMPA (4 ชีต) ---
    public IReadOnlyList<PmpaDepartmentRow> PmpaAllRows { get; set; } = [];
    public IReadOnlyList<PmpaDepartmentRow> PmpaS3Rows { get; set; } = [];
    public IReadOnlyList<PmpaDepartmentRow> PmpaS3OtherRows { get; set; } = [];
    public IReadOnlyList<ReceiptRow> ReceiptRows { get; set; } = [];
    public IReadOnlyList<InvoiceRow> InvoiceRows { get; set; } = [];
    public IReadOnlyList<CardMasterItem> CardMasters { get; set; } = [];
    public int PmpaAllPatientCount { get; set; }
    public int PmpaS3PatientCount { get; set; }

    // --- อนาคตเพิ่มกลุ่ม IPD, Financial ต่อท้ายตรงนี้ได้เลย ---
}