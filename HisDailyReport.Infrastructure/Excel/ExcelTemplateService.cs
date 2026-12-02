using ClosedXML.Excel;
using HisDailyReport.Core.Models;
using System.IO;
using System.Text;

namespace HisDailyReport.Infrastructure.Excel;

public class ExcelTemplateService
{
    private static readonly string[] ExcludedSheets =
    [
        
    ];

    public string TestGenerateFromTemplate(string templatePath, string outputPath, DateTime reportDate)
    {
        if (!File.Exists(templatePath))
            throw new FileNotFoundException($"ไม่พบไฟล์ Template: {templatePath}");

        var log = new StringBuilder();
        using var workbook = new XLWorkbook(templatePath);
        log.AppendLine($"โหลด Template สำเร็จ: พบทั้งหมด {workbook.Worksheets.Count} ชีต");

        

        log.AppendLine($"เหลือชีตทั้งหมด: {workbook.Worksheets.Count} ชีต (เป้าหมาย 22 ชีต)");

        if (workbook.Worksheets.TryGetWorksheet("Financial", out var finSheet))
        {
            var thaiYear = reportDate.Year + 543;
            finSheet.Cell("A1").Value = $"รายงานรายได้ประจำวันที่ {reportDate:dd/MM}/{thaiYear}";
        }



        var outputDir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(outputDir))
            Directory.CreateDirectory(outputDir);

        workbook.SaveAs(outputPath);
        log.AppendLine($"สร้างไฟล์สำเร็จ: {outputPath}");

        return log.ToString();
    }
    private readonly PmpaSheetWriter _pmpaWriter = new();
    private readonly ReceiptSheetWriter _receiptWriter = new();
    private readonly InvoiceSheetWriter _invoiceWriter = new();
   

    public string TestGenerateFromTemplate(
        string templatePath,
        string outputPath,
        DailyReportData data)

    {
        if (!File.Exists(templatePath))
            throw new FileNotFoundException($"ไม่พบไฟล์ Template: {templatePath}");

        var log = new StringBuilder();
        using var workbook = new XLWorkbook(templatePath);
        log.AppendLine($"โหลด Template สำเร็จ: พบทั้งหมด {workbook.Worksheets.Count} ชีต");



        // 1. เขียนข้อมูลลงชีต PMPA-ALL
        _pmpaWriter.WritePmpaSheet(workbook, "PMPA-ALL", "All Patient Type", data.ReportDate, data.PmpaAllRows);
        _pmpaWriter.WritePmpaSheet(workbook, "PMPA-S3", "S3", data.ReportDate, data.PmpaS3Rows);
        _pmpaWriter.WritePmpaSheet(workbook, "PMPA S3+Other", "S3+Other", data.ReportDate, data.PmpaS3OtherRows);
        _pmpaWriter.WritePmpaPatientCountSheet(workbook, "PMPA-All(by Patientcount)", "All Patient Type", data.ReportDate, data.PmpaAllPatientCount);
        _pmpaWriter.WritePmpaPatientCountSheet(workbook, "PMPA-S3(by Patientcount)", "S3", data.ReportDate, data.PmpaS3PatientCount);


        _receiptWriter.WriteReceiptSheet(workbook, data.ReportDate, data.ReceiptRows, data.CardMasters);
        _invoiceWriter.WriteInvoiceSheet(workbook, "Invoice", data.ReportDate, data.InvoiceRows);

        var ipdInvoices = data.InvoiceRows
            .Where(x => x.PatTyp == "I")
            .OrderBy(x => x.CtrNam)
            .ThenBy(x => x.BilNum)
            .ToList();
        _invoiceWriter.WriteInvoiceSheet(workbook, "Invoice-IPD", data.ReportDate, ipdInvoices);


        log.AppendLine($"เขียนข้อมูลลงชีต PMPA-ALL และ PMPA-S3 สำเร็จ: พบ {data.PmpaAllRows.Count} แผนก (รวม {data.PmpaAllRows.Sum(x => x.Sum)} Visit), PMPA-S3: {data.PmpaS3Rows.Count} แผนก (รวม {data.PmpaS3Rows.Sum(x => x.Sum)} Visit)");

        // 2. บังคับ Excel คำนวณสูตรทั้งหมดใหม่ตอนเปิดไฟล์
        workbook.ForceFullCalculation = true;

        var outputDir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(outputDir))
            Directory.CreateDirectory(outputDir);

        workbook.SaveAs(outputPath);
        log.AppendLine($"สร้างไฟล์สำเร็จ: {outputPath}");

        return log.ToString();
    }
}