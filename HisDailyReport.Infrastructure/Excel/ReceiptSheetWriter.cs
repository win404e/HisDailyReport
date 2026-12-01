using System.Globalization;
using ClosedXML.Excel;
using HisDailyReport.Core.Models;

namespace HisDailyReport.Infrastructure.Excel;

public class ReceiptSheetWriter
{
    public void WriteReceiptSheet(
        XLWorkbook workbook,
        DateTime reportDate,
        IReadOnlyList<ReceiptRow> rows,
        IReadOnlyList<CardMasterItem> cardMasters)
    {
        if (!workbook.Worksheets.TryGetWorksheet("Receipt", out var ws))
            throw new InvalidOperationException("ไม่พบชีต Receipt ใน Template");

        ws.Range("A1:AK1500").Clear(XLClearOptions.Contents);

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

            ws.Cell(row, 8).Value = item.GrandTotal;             // H: Grand Total
            ws.Cell(row, 9).Value = item.Deposit;                // I: Deposit
            ws.Cell(row, 10).Value = 0m;                         // J: Receivable
            ws.Cell(row, 11).Value = item.Discount;              // K: Discount
            ws.Cell(row, 12).Value = item.PayAmt;                // L: Total
            ws.Cell(row, 13).Value = 0m;                         // M: VAT
            ws.Cell(row, 14).Value = 0m;                         // N: Withholding Tax
            ws.Cell(row, 15).Value = item.PayAmt;                // O: NET

            ws.Cell(row, 22).Value = item.CasAmt;                // V: Cash
            ws.Cell(row, 23).Value = item.CrdAmt;                // W: Card
            ws.Cell(row, 24).Value = item.ChkAmt;                // X: Check
            ws.Cell(row, 25).Value = item.UidCod;                // Y: Op.
            ws.Cell(row, 26).Value = item.FormattedAccountDate;  // Z: Account Date
            ws.Cell(row, 27).Value = item.CardInfo;              // AA: Card Info.

            var flag = item.RetYon == "Y" ? "Y" : "N";
            ws.Cell(row, 32).Value = flag;                       // AF: CanYon
            ws.Cell(row, 33).Value = flag;                       // AG: HidYon
            ws.Cell(row, 34).Value = item.CtrNam;                // AH: Contract Name

            row++;
        }

        // แถวสรุป << TOTAL >> (คอลัมน์ E สำหรับสูตร Financial!J2:J6)
        ws.Cell(row, 5).Value = "<< TOTAL >>";
        ws.Cell(row, 8).Value = rows.Sum(x => x.GrandTotal);
        ws.Cell(row, 9).Value = rows.Sum(x => x.Deposit);
        ws.Cell(row, 10).Value = 0m;
        ws.Cell(row, 11).Value = rows.Sum(x => x.Discount);
        ws.Cell(row, 12).Value = rows.Sum(x => x.PayAmt);
        ws.Cell(row, 15).Value = rows.Sum(x => x.PayAmt);
        ws.Cell(row, 22).Value = rows.Sum(x => x.CasAmt);
        ws.Cell(row, 23).Value = rows.Sum(x => x.CrdAmt);
        ws.Cell(row, 24).Value = rows.Sum(x => x.ChkAmt);
        row++;

        // ตารางสรุปยอดแยกตามประเภทบัตรด้านล่างสุด (คอลัมน์ E=Code, G=Name, W=Amount)
        var cardSummaries = BuildCardSummaries(rows, cardMasters);
        foreach (var card in cardSummaries)
        {
            ws.Cell(row, 5).Value = card.CardCode;
            ws.Cell(row, 7).Value = card.CardName;
            ws.Cell(row, 23).Value = card.Amount;
            row++;
        }
    }

    private static List<CardSummaryRow> BuildCardSummaries(
        IReadOnlyList<ReceiptRow> rows,
        IReadOnlyList<CardMasterItem> cardMasters)
    {
        var totalsByCode = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.CardDetails)) continue;

            foreach (var part in r.CardDetails.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split(':');
                if (kv.Length == 2 && decimal.TryParse(kv[1], NumberStyles.Any, CultureInfo.InvariantCulture, out var amt))
                {
                    var code = kv[0].Trim();
                    totalsByCode[code] = totalsByCode.GetValueOrDefault(code) + amt;
                }
            }
        }

        var masterMap = cardMasters.ToDictionary(m => m.DtlCod, StringComparer.OrdinalIgnoreCase);

        return totalsByCode
            .Where(kv => kv.Value != 0)
            .Select(kv =>
            {
                masterMap.TryGetValue(kv.Key, out var m);
                return new
                {
                    Code = kv.Key,
                    Name = m?.DtlCodNam ?? kv.Key,
                    Seq = m?.DtlDspSeq ?? 999,
                    Amount = kv.Value
                };
            })
            .OrderBy(x => x.Seq)
            .ThenBy(x => x.Code)
            .Select(x => new CardSummaryRow
            {
                CardCode = x.Code,
                CardName = x.Name,
                Amount = x.Amount
            })
            .ToList();
    }
}