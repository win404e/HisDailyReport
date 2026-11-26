using ClosedXML.Excel;
using HisDailyReport.Core.Models;

namespace HisDailyReport.Infrastructure.Excel;

public class HybridFormulaPatcher
{
    // Mapping ชื่อ WardKey -> หมายเลขแถวในชีต ipdnew (อ้างอิงจากภาพที่ 32 ในคู่มือ)
    private static readonly Dictionary<string, int> IpdWardRowMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["LR"] = 42,
        ["ICU"] = 43,
        ["Semi-ICU"] = 44,
        ["WARD4A"] = 46,
        ["WARD4A - PED"] = 47,
        ["WARD4B"] = 48,
        ["WARD4B - PED"] = 49,
        ["WARD5A"] = 50,
        ["WARD5A - PED"] = 51,
        ["WARD5B"] = 52,
        ["WARD5B - PED"] = 53,
        ["WARD6A"] = 54,
        ["WARD6A - PED"] = 55,
        ["NursingHome"] = 56,
        ["WARD6B"] = 57,
        ["WARD6B - PED"] = 58,
        ["NICU"] = 62,
        ["NURSERY"] = 63
    };

    /// <summary>
    /// 1. แก้ไขสูตรที่มี Bug และแทนที่วันที่ NOW()-2 ในทุกชีตหลัก
    /// </summary>
    public void PatchKnownBugsAndDates(XLWorkbook workbook, DateTime reportDate, decimal mobileUnitRevenue = 0m)
    {
        var thaiYear = reportDate.Year + 543;
        var thaiDateText = $"{reportDate:dd/MM}/{thaiYear}";

        // --- ชีต Financial ---
        if (workbook.Worksheets.TryGetWorksheet("Financial", out var fin))
        {
            fin.Cell("A1").Value = $"รายงานรายได้ประจำวันที่ {thaiDateText}";
            // แทนที่สูตร C9 ที่เคยอ้างชีต 'ออกหน่วย' ซึ่งถูกลบไปแล้ว
            fin.Cell("C9").Value = mobileUnitRevenue;
        }

        // --- ชีต opdnew ---
        if (workbook.Worksheets.TryGetWorksheet("opdnew", out var opd))
        {
            opd.Cell("A4").Value = $"ประจำวันที่ {thaiDateText}";
            // แก้จุดผิดปกติ #1: สูตรอ้างอิงผิดคอลัมน์ใน F8 และ J13
            opd.Cell("F8").FormulaA1 = "=SUM(R8)";
            opd.Cell("J13").FormulaA1 = "=D13+F13+H13";
        }

        // --- ชีต ipdnew ---
        if (workbook.Worksheets.TryGetWorksheet("ipdnew", out var ipd))
        {
            ipd.Cell("B40").Value = $"รายงานจำนวนผู้ป่วยในประจำวันที่ {thaiDateText}";
            // แก้จุดผิดปกติ #3: ล้าง External Link (=[1]ipdnew!N61) ที่ B61:D61
            ipd.Range("B61:D61").Clear(XLClearOptions.Contents);
        }
    }

    /// <summary>
    /// 2. เขียนยอด IPD ที่คำนวณจาก C# ลงในชีต ipdnew (แทนชีต Form ที่ลบออก)
    /// </summary>
    public void WriteIpdWardCensus(
        XLWorkbook workbook,
        Dictionary<string, WardCountResult> admissions,
        Dictionary<string, WardCountResult> discharges,
        Dictionary<string, WardCountResult> wardInfos)
    {
        if (!workbook.Worksheets.TryGetWorksheet("ipdnew", out var ipd))
            return;

        foreach (var (wardKey, row) in IpdWardRowMap)
        {
            // Admission Std. (คอลัมน์ E=Cash, F=Contract, G=S3+Contract)
            WriteGroup(ipd, row, "E", "F", "G", admissions.GetValueOrDefault(wardKey));

            // Discharge Std. (คอลัมน์ K=Cash, L=Contract, M=S3+Contract)
            WriteGroup(ipd, row, "K", "L", "M", discharges.GetValueOrDefault(wardKey));

            // Ward Info (คอลัมน์ N=Cash, O=Contract, P=S3+Contract)
            WriteGroup(ipd, row, "N", "O", "P", wardInfos.GetValueOrDefault(wardKey));
        }
    }

    /// <summary>
    /// 3. บังคับให้ Excel คำนวณสูตรทั้งหมดใหม่ทันทีที่เปิดไฟล์
    /// </summary>
    public void ForceRecalculateOnOpen(XLWorkbook workbook)
    {
        workbook.ForceFullCalculation = true;
    }

    private static void WriteGroup(IXLWorksheet sheet, int row, string colCash, string colCon, string colS3, WardCountResult? data)
    {
        sheet.Cell($"{colCash}{row}").Value = data?.Cash ?? 0;
        sheet.Cell($"{colCon}{row}").Value = data?.Contract ?? 0;
        sheet.Cell($"{colS3}{row}").Value = data?.S3AndContract ?? 0;
    }
}