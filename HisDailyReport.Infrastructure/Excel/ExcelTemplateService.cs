using ClosedXML.Excel;
using HisDailyReport.Core.Models;
using System.IO;
using System.Text;

namespace HisDailyReport.Infrastructure.Excel;

public class ExcelTemplateService
{
    private static readonly string[] ExcludedSheets =
    [
        "Form",
        "form ผ้า",
        "Form IPD",
        "Form-Room",
        "ออกหน่วย"
    ];

    public string TestGenerateFromTemplate(string templatePath, string outputPath, DateTime reportDate)
    {
        if (!File.Exists(templatePath))
            throw new FileNotFoundException($"ไม่พบไฟล์ Template: {templatePath}");

        var log = new StringBuilder();
        using var workbook = new XLWorkbook(templatePath);
        log.AppendLine($"โหลด Template สำเร็จ: พบทั้งหมด {workbook.Worksheets.Count} ชีต");

        foreach (var sheetName in ExcludedSheets)
        {
            if (workbook.Worksheets.TryGetWorksheet(sheetName, out var sheet))
            {
                workbook.Worksheets.Delete(sheet.Name);
                log.AppendLine($"  [-] ลบชีต: {sheetName}");
            }
            else
            {
                log.AppendLine($"  [!] ไม่พบชีต: {sheetName}");
            }
        }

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

    public string TestGenerateFromTemplate(
        string templatePath,
        string outputPath,
        DateTime reportDate,
        IReadOnlyList<PmpaDepartmentRow> pmpaAllRows)
    {
        if (!File.Exists(templatePath))
            throw new FileNotFoundException($"ไม่พบไฟล์ Template: {templatePath}");

        var log = new StringBuilder();
        using var workbook = new XLWorkbook(templatePath);
        log.AppendLine($"โหลด Template สำเร็จ: พบทั้งหมด {workbook.Worksheets.Count} ชีต");

        foreach (var sheetName in ExcludedSheets)
        {
            if (workbook.Worksheets.TryGetWorksheet(sheetName, out var sheet))
                workbook.Worksheets.Delete(sheet.Name);
        }

        // 1. เขียนข้อมูลลงชีต PMPA-ALL
        _pmpaWriter.WritePmpaAll(workbook, reportDate, pmpaAllRows);
        log.AppendLine($"เขียนข้อมูลลงชีต PMPA-ALL แล้ว ({pmpaAllRows.Count} แผนก)");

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