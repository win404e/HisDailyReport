using System.Globalization;

namespace HisDailyReport.Core.Models;

public class ReceiptRow
{
    public string PatTyp { get; set; } = string.Empty;      // A: I/O
    public string RcpNum { get; set; } = string.Empty;      // B: Recepit No.
    public string BilNum { get; set; } = string.Empty;      // C: Bill No.
    public string UpdDtm { get; set; } = string.Empty;      // D: Date Time
    public string ChtNum { get; set; } = string.Empty;      // E: HN
    public string Vnan { get; set; } = string.Empty;        // F: VN/AN
    public string PatNam { get; set; } = string.Empty;      // G: Name

    public string OrpStt { get; set; } = string.Empty;
    public decimal TotAmt { get; set; }
    public decimal GrnAmt { get; set; }
    public decimal OldAmt { get; set; }
    public decimal DisAmt2 { get; set; }                    // K: Discount
    public decimal PayAmt { get; set; }                     // L, O: Total / NET
    public decimal CasAmt { get; set; }                     // V: Cash
    public decimal CrdAmt { get; set; }                     // W: Card
    public decimal ChkAmt { get; set; }                     // X: Check

    public string UidCod { get; set; } = string.Empty;      // Y: Op.
    public string AccDte { get; set; } = string.Empty;      // Z: Account Date
    public string CardInfo => string.Join(",",
        CardDetails.Split(';', StringSplitOptions.RemoveEmptyEntries)
                   .Select(p => p.Split(':')[0].Trim())
                   .Distinct()); 
    public string CardDetails { get; set; } = string.Empty; // รูปแบบ "BBLVIS:40717.00;BAYMC:2597.00"
    public string RetYon { get; set; } = string.Empty;      // AF, AG: CanYon / HidYon
    public string CtrNam { get; set; } = string.Empty;      // AH: Contract Name

    // สูตรคำนวณที่ตรวจสอบแล้ว
    public decimal GrandTotal => OrpStt.Trim() == "IRC" ? GrnAmt : TotAmt; // H
    public decimal Deposit => OldAmt < 0 ? -OldAmt : OldAmt;               // I
    public decimal Discount => DisAmt2;                                    // K

    public string FormattedHn
    {
        get
        {
            var parts = ChtNum.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 2 ? $"{parts[1]}/{parts[0]}" : ChtNum.Trim();
        }
    }

    public string FormattedDateTime
    {
        get
        {
            var raw = UpdDtm.Trim();
            if (DateTime.TryParseExact(raw, "yyyyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return $"{dt:dd/MM}/{dt.Year + 543} {dt:HH:mm}";
            return raw;
        }
    }

    public string FormattedAccountDate
    {
        get
        {
            var raw = AccDte.Trim();
            if (DateTime.TryParseExact(raw, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return $"{dt:dd/MM}/{dt.Year + 543}";
            return raw;
        }
    }
}
public class InvoiceRow
{
    public string PatTyp { get; set; } = string.Empty;      
    public string RcpNum { get; set; } = string.Empty;      
    public string BilNum { get; set; } = string.Empty;      
    public string UpdDtm { get; set; } = string.Empty;      
    public string ChtNum { get; set; } = string.Empty;      // E: HN
    public string Vnan { get; set; } = string.Empty;        // F: VN/AN
    public string PatNam { get; set; } = string.Empty;      // G: Name

    public decimal InsAmt { get; set; }                     // H: Grand Total
    public decimal DisAmt2 { get; set; }                    // K: Discount

    public string UidCod { get; set; } = string.Empty;      // Y: Op.
    public string AccDte { get; set; } = string.Empty;      // Z: Account Date
    public string RetYon { get; set; } = string.Empty;      // AF, AG: CanYon / HidYon
    public string CtrNam { get; set; } = string.Empty;      // AH: Contract Name

    // สูตรคำนวณที่ตรวจสอบแล้วจากข้อมูลจริง
    public decimal GrandTotal => InsAmt;                    // H
    public decimal Discount => DisAmt2;                     // K
    public decimal NetTotal => InsAmt - DisAmt2;            // L, O

    public string FormattedHn
    {
        get
        {
            var parts = ChtNum.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 2 ? $"{parts[1]}/{parts[0]}" : ChtNum.Trim();
        }
    }

    public string FormattedDateTime
    {
        get
        {
            var raw = UpdDtm.Trim();
            if (DateTime.TryParseExact(raw, "yyyyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return $"{dt:dd/MM}/{dt.Year + 543} {dt:HH:mm}";
            return raw;
        }
    }

    public string FormattedAccountDate
    {
        get
        {
            var raw = AccDte.Trim();
            if (DateTime.TryParseExact(raw, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return $"{dt:dd/MM}/{dt.Year + 543}";
            return raw;
        }
    }
}

public class CardMasterItem
{
    public string DtlCod { get; set; } = string.Empty;
    public string DtlCodNam { get; set; } = string.Empty;
    public int DtlDspSeq { get; set; }
}

public class CardSummaryRow
{
    public string CardCode { get; set; } = string.Empty; // E
    public string CardName { get; set; } = string.Empty; // G
    public decimal Amount { get; set; }                  // W
}