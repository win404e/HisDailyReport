using HisDailyReport.Core.Models;

namespace HisDailyReport.Reports.IPD;

public class IpdFormCalculator
{
    // รหัสสิทธิกลุ่ม S3 + Contract (Column 3) ตามตารางเทียบสิทธิ 40 รหัส
    private static readonly HashSet<string> S3AndContractCodes =
    [
        "18", "19", "20", "36", "38", "39",
        "51", "54", "60", "61", "74", "91"
    ];

    // คำนำหน้าชื่อผู้ป่วยเด็กที่ต้องแยกไปแถว - PED
    private static readonly string[] PediatricPrefixes =
    [
        "ด.ช.", "ด.ญ.", "ด.", "MASTER"
    ];

    /// <summary>
    /// จัดกลุ่มสิทธิการรักษา (Cash / Contract / S3+Contract)
    /// </summary>
    public PayerGroup ClassifyPayer(string insuranceCode)
    {
        var code = insuranceCode.Trim();
        if (code == "10") return PayerGroup.Cash;
        if (S3AndContractCodes.Contains(code)) return PayerGroup.S3AndContract;
        return PayerGroup.Contract;
    }

    /// <summary>
    /// แปลง Ward + เงื่อนไขเด็ก (- PED) และ NursingHome (NHP)
    /// </summary>
    public string ResolveWardKey(IpdPatientRecord record)
    {
        // เงื่อนไขพิเศษ 1: คอลัมน์ J มีคำว่า NHP -> ไปลงช่อง NursingHome
        if (record.RoomInfo.Contains("NHP", StringComparison.OrdinalIgnoreCase))
            return "NursingHome";

        var baseWard = NormalizeWardName(record.WardCode);

        // เงื่อนไขพิเศษ 2: ผู้ป่วยเด็ก -> แยกไปแถว - PED ของวอร์ดนั้นๆ
        var name = record.PatientName.Trim();
        bool isPediatric = PediatricPrefixes.Any(p =>
            name.StartsWith(p, StringComparison.OrdinalIgnoreCase));

        return isPediatric ? $"{baseWard} - PED" : baseWard;
    }

    /// <summary>
    /// นับจำนวนผู้ป่วยแยกตาม Ward และกลุ่มสิทธิ (แทน COUNTIFS ในชีต Form)
    /// </summary>
    public Dictionary<string, WardCountResult> CalculateByWard(IEnumerable<IpdPatientRecord> records)
    {
        var summary = new Dictionary<string, WardCountResult>(StringComparer.OrdinalIgnoreCase);

        foreach (var rec in records)
        {
            var wardKey = ResolveWardKey(rec);
            if (!summary.TryGetValue(wardKey, out var count))
            {
                count = new WardCountResult { WardKey = wardKey };
                summary[wardKey] = count;
            }

            switch (ClassifyPayer(rec.InsuranceCode))
            {
                case PayerGroup.Cash:
                    count.Cash++;
                    break;
                case PayerGroup.Contract:
                    count.Contract++;
                    break;
                case PayerGroup.S3AndContract:
                    count.S3AndContract++;
                    break;
            }
        }

        return summary;
    }

    private static string NormalizeWardName(string wardCode)
    {
        // ปรับชื่อ Ward ให้ตรงกับ Key ที่ใช้ Map แถวในชีต ipdnew
        var code = wardCode.Trim().ToUpperInvariant();
        return code switch
        {
            "W4A" => "WARD4A",
            "W4B" => "WARD4B",
            "W5A" => "WARD5A",
            "W5B" => "WARD5B",
            "W6A" => "WARD6A",
            "W6B" => "WARD6B",
            _ => code // เช่น ICU, LR, NICU, NURSERY
        };
    }
}