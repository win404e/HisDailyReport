namespace HisDailyReport.Core.Models;

public enum PayerGroup
{
    Cash = 1,          // คอลัมน์ 1: เงินสด
    Contract = 2,      // คอลัมน์ 2: บริษัทสัญญา / พ.ร.บ. / UCEP / กองทุน
    S3AndContract = 3  // คอลัมน์ 3: ประกันสังคม (S3) และสิทธิร่วม S3
}

/// <summary>
/// ข้อมูลผู้ป่วยใน 1 รายการ (ดึงจาก SQL หรือ Import Excel)
/// </summary>
public class IpdPatientRecord
{
    public string Hn { get; set; } = string.Empty;
    public string An { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;   // คอลัมน์ D (ใช้เช็ก ด.ช./ด.ญ./MASTER)
    public string InsuranceCode { get; set; } = string.Empty; // รหัสสิทธิ 10-92
    public string WardCode { get; set; } = string.Empty;      // เช่น ICU, W4A, W5B, W6B
    public string RoomInfo { get; set; } = string.Empty;      // คอลัมน์ J (ใช้เช็ก NHP -> NursingHome)
}

/// <summary>
/// ยอดสรุปต่อ 1 แถววอร์ดในชีต ipdnew
/// </summary>
public class WardCountResult
{
    public string WardKey { get; set; } = string.Empty; // เช่น "ICU", "WARD4A", "WARD4A - PED", "NursingHome"
    public int Cash { get; set; }
    public int Contract { get; set; }
    public int S3AndContract { get; set; }
}

