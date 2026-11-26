using ClosedXML.Excel;
using HisDailyReport.Core.Models;

namespace HisDailyReport.Infrastructure.Excel;

public class PmpaSheetWriter
{
    public void WritePmpaAll(XLWorkbook workbook, DateTime reportDate, IReadOnlyList<PmpaDepartmentRow> rows)
    {
        if (!workbook.Worksheets.TryGetWorksheet("PMPA-ALL", out var ws))
            throw new InvalidOperationException("ไม่พบชีต PMPA-ALL ใน Template");

        // 1. ล้างข้อมูลเก่าทั้งหมดก่อนวางใหม่ (เฉพาะเนื้อหา ไม่ลบ Style)
        ws.Range("A1:G100").Clear(XLClearOptions.Contents);

        // 2. เขียนหัวรายงานให้ตรงตำแหน่ง Book1.xlsx เป๊ะๆ (สำคัญต่อสูตร opdnew!D4)
        var thaiYear = reportDate.Year + 543;
        var thaiDate = $"{reportDate:dd/MM}/{thaiYear}";

        ws.Cell("A1").Value = "โรงพยาบาล ซีจีเอช สายไหม";
        ws.Cell("A2").Value = "Outpatient Statistics";
        ws.Cell("A3").Value = $"Insurance : All Patient Type, For Date : {thaiDate} ~ {thaiDate}";

        // 3. หัวตารางแถว 5
        ws.Cell("A5").Value = "Department";
        ws.Cell("B5").Value = "First Visit";
        ws.Cell("C5").Value = "First for Dep";
        ws.Cell("D5").Value = "Revisit";
        ws.Cell("E5").Value = "Sum";
        ws.Cell("F5").Value = "ICD10 Code";
        ws.Cell("G5").Value = "ICD10 Name";

        // 4. ข้อมูลรายแผนกเริ่มที่แถว 6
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

        // 5. แถว Total ปิดท้าย
        ws.Cell(row, 1).Value = "Total";
        ws.Cell(row, 2).Value = rows.Sum(x => x.FirstVisit);
        ws.Cell(row, 3).Value = rows.Sum(x => x.FirstForDep);
        ws.Cell(row, 4).Value = rows.Sum(x => x.Revisit);
        ws.Cell(row, 5).Value = rows.Sum(x => x.Sum);
    }
}