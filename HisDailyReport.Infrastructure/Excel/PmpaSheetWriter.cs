using ClosedXML.Excel;
using HisDailyReport.Core.Models;

namespace HisDailyReport.Infrastructure.Excel;

public class PmpaSheetWriter
{
    public void WritePmpaSheet(
    XLWorkbook workbook,
    string sheetName,
    string insuranceLabel,
    DateTime reportDate,
    IReadOnlyList<PmpaDepartmentRow> rows)
    {
        if (!workbook.Worksheets.TryGetWorksheet(sheetName, out var ws))
            throw new InvalidOperationException($"ไม่พบชีต {sheetName} ใน Template");

        ws.Range("A1:G100").Clear(XLClearOptions.Contents);

        var thaiYear = reportDate.Year + 543;
        var thaiDate = $"{reportDate:dd/MM}/{thaiYear}";

        ws.Cell("A1").Value = "โรงพยาบาล ซีจีเอช สายไหม";
        ws.Cell("A2").Value = "Outpatient Statistics";
        ws.Cell("A3").Value = $"Insurance : {insuranceLabel}, For Date : {thaiDate} ~ {thaiDate}";

        ws.Cell("A5").Value = "Department";
        ws.Cell("B5").Value = "First Visit";
        ws.Cell("C5").Value = "First for Dep";
        ws.Cell("D5").Value = "Revisit";
        ws.Cell("E5").Value = "Sum";
        ws.Cell("F5").Value = "ICD10 Code";
        ws.Cell("G5").Value = "ICD10 Name";

        int row = 6;
        foreach (var item in rows)
        {
            ws.Cell(row, 1).Value = item.Department;
            if (item.FirstVisit > 0) ws.Cell(row, 2).Value = item.FirstVisit;
            if (item.FirstForDep > 0) ws.Cell(row, 3).Value = item.FirstForDep;
            if (item.Revisit > 0) ws.Cell(row, 4).Value = item.Revisit;
            ws.Cell(row, 5).Value = item.Sum;
            row++;
        }

        ws.Cell(row, 1).Value = "Total";
        ws.Cell(row, 2).Value = rows.Sum(x => x.FirstVisit);
        ws.Cell(row, 3).Value = rows.Sum(x => x.FirstForDep);
        ws.Cell(row, 4).Value = rows.Sum(x => x.Revisit);
        ws.Cell(row, 5).Value = rows.Sum(x => x.Sum);
    }


    public void WritePmpaPatientCountSheet(
    XLWorkbook workbook,
    string sheetName,
    string insuranceLabel,
    DateTime reportDate,
    int patientCount)
    {
        if (!workbook.Worksheets.TryGetWorksheet(sheetName, out var ws))
            throw new InvalidOperationException($"ไม่พบชีต {sheetName} ใน Template");

        ws.Range("A1:G50").Clear(XLClearOptions.Contents);

        var thaiYear = reportDate.Year + 543;
        var thaiDate = $"{reportDate:dd/MM}/{thaiYear}";

        ws.Cell("A1").Value = "โรงพยาบาล ซีจีเอช สายไหม";
        ws.Cell("A2").Value = "Outpatient Statistics (By Patient Count)";
        ws.Cell("A3").Value = $"Insurance : {insuranceLabel}, For Date : {thaiDate} ~ {thaiDate}";

        ws.Cell("A5").Value = "Department";
        ws.Cell("B5").Value = "First Visit";
        ws.Cell("C5").Value = "First for Dep";
        ws.Cell("D5").Value = "Revisit";
        ws.Cell("E5").Value = "Sum";

        // แถวที่ 6 ใส่ Total เพื่อให้สูตร SUMIF("TOTAL", $E$6:$E$30) ดึงค่าได้ตรงตำแหน่ง
        ws.Cell("A6").Value = "Total";
        ws.Cell("B6").Value = 0;
        ws.Cell("C6").Value = 0;
        ws.Cell("D6").Value = patientCount;
        ws.Cell("E6").Value = patientCount;
    }
}