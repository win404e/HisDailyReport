using ClosedXML.Excel;
using HisDailyReport.Core.Models;

namespace HisDailyReport.Infrastructure.Excel;

public class InvoiceSheetWriter
{
    public void WriteInvoiceSheet(
        XLWorkbook workbook,
        string sheetName,
        DateTime reportDate,
        IReadOnlyList<InvoiceRow> rows)
    {
        if (!workbook.Worksheets.TryGetWorksheet(sheetName, out var ws))
            throw new InvalidOperationException($"ไม่พบชีต {sheetName} ใน Template");

        ws.Range("A1:AK2000").Clear(XLClearOptions.Contents);

        var thaiYear = reportDate.Year + 543;
        var thaiDate = $"{reportDate:dd/MM}/{thaiYear}";

        ws.Cell("A1").Value = "โรงพยาบาล ซีจีเอช สายไหม";
        ws.Cell("A2").Value = "รายการการรับ";
        ws.Cell("A3").Value = $"{thaiDate} 00:00 ~ {thaiDate} 23:59";

        string[] headers =
        [
            "I/O", "Recepit No.", "Bill No.", "Date Time", "HN", "VN/AN", "Name",
            "Grand Total", "Deposit", "Receivable", "Discount", "Total", "VAT", "Withholding Tax", "NET",
            "Medicine", "Supply", "XRAY", "LAB", "DRFee", "Others",
            "Cash", "Card", "Check", "Op.", "Account Date", "Card Info.", "Type",
            "Cancel User", "Confirm User", "Cancel Date", "CanYon", "HidYon",
            "Contract Name", "Major Doctor", "DoctorFee Doctor", "DRFee"
        ];

        for (int i = 0; i < headers.Length; i++)
            ws.Cell(5, i + 1).Value = headers[i];

        int row = 6;
        foreach (var item in rows)
        {
            ws.Cell(row, 1).Value = item.PatTyp;
            if (long.TryParse(item.RcpNum, out var rcpNo))
                ws.Cell(row, 2).Value = rcpNo;
            else
                ws.Cell(row, 2).Value = item.RcpNum;

            ws.Cell(row, 3).Value = item.BilNum;
            ws.Cell(row, 4).Value = item.FormattedDateTime;
            ws.Cell(row, 5).SetValue(item.FormattedHn);
            ws.Cell(row, 6).SetValue(item.Vnan);
            ws.Cell(row, 7).Value = item.PatNam;

            ws.Cell(row, 8).Value = item.GrandTotal;             // H: Grand Total (InsAmt)
            ws.Cell(row, 9).Value = 0m;                          // I: Deposit
            ws.Cell(row, 11).Value = item.Discount;              // K: Discount (DisAmt2)
            ws.Cell(row, 12).Value = item.NetTotal;              // L: Total
            ws.Cell(row, 13).Value = 0m;                         // M: VAT
            ws.Cell(row, 14).Value = 0m;                         // N: Withholding Tax
            ws.Cell(row, 15).Value = item.NetTotal;              // O: NET

            ws.Cell(row, 25).Value = item.UidCod;                // Y: Op.
            ws.Cell(row, 26).Value = item.FormattedAccountDate;  // Z: Account Date

            var flag = item.RetYon == "Y" ? "Y" : "N";
            ws.Cell(row, 32).Value = flag;                       // AF: CanYon
            ws.Cell(row, 33).Value = flag;                       // AG: HidYon
            ws.Cell(row, 34).Value = item.CtrNam;                // AH: Contract Name

            row++;
        }

        // แถวสรุป << TOTAL >> (คอลัมน์ E สำหรับสูตร Financial!J22:J23)
        ws.Cell(row, 5).Value = "<< TOTAL >>";
        ws.Cell(row, 8).Value = rows.Sum(x => x.GrandTotal);
        ws.Cell(row, 9).Value = 0m;
        ws.Cell(row, 11).Value = rows.Sum(x => x.Discount);
        ws.Cell(row, 12).Value = rows.Sum(x => x.NetTotal);
        ws.Cell(row, 15).Value = rows.Sum(x => x.NetTotal);
    }
}