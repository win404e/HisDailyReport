using HisDailyReport.Core.Models;
using HisDailyReport.Infrastructure.Data;
using HisDailyReport.Infrastructure.Excel;
using Microsoft.Extensions.Configuration;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace HisDailyReport.Desktop;



public partial class MainWindow : Window
{

    private readonly ExcelTemplateService _excelService = new();
    private readonly IConfiguration _config;
    private readonly HisDataRepository _hisRepo;

    public MainWindow()
    {
        InitializeComponent();

        // โหลดไฟล์ appsettings.json
        _config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();

        // อ่าน Connection String และสร้าง Repository
        var connStr = _config.GetConnectionString("BitHisDb") ?? string.Empty;
        _hisRepo = new HisDataRepository(new SqlConnectionFactory(connStr));

        // ดึง Path Template มาใส่ใน TextBox อัตโนมัติ (ถ้ามี)
        TxtTemplatePath.Text = _config["ReportSettings:TemplatePath"] ?? string.Empty;
        DpReportDate.SelectedDate = DateTime.Today.AddDays(-1);
    }

    private void BtnBrowseTemplate_Click(object sender, RoutedEventArgs e)
    {

        var dialog = new OpenFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx"
        };

        if (dialog.ShowDialog() == true)
            TxtTemplatePath.Text = dialog.FileName;
    }

    private async void BtnTestGenerate_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var templatePath = TxtTemplatePath.Text.Trim();
            var reportDate = DpReportDate.SelectedDate ?? DateTime.Today.AddDays(-1);
            var thaiYearShort = (reportDate.Year + 543) % 100;

            var outputDir = Path.Combine(Path.GetDirectoryName(templatePath) ?? ".", "OutputTest");
            var outputPath = Path.Combine(outputDir, $"NewReport {reportDate:dd-MM}-{thaiYearShort} (Test).xlsx");

            TxtLog.Text = $"กำลังดึงข้อมูล PMPA-ALL วันที่ {reportDate:dd/MM/yyyy} จาก SQL Server...\n";


            // 1. ดึงข้อมูลจาก SQL Server

            var reportData = new DailyReportData
            {
                ReportDate = reportDate,
                PmpaAllRows = await _hisRepo.GetPmpaAsync(reportDate),
                PmpaS3Rows = await _hisRepo.GetPmpaAsync(reportDate, "40"),
                PmpaS3OtherRows = await _hisRepo.GetPmpaAsync(reportDate, "60"),
                PmpaAllPatientCount = await _hisRepo.GetPmpaPatientCountAsync(reportDate),
                PmpaS3PatientCount = await _hisRepo.GetPmpaPatientCountAsync(reportDate, "40"),
                ReceiptRows = await _hisRepo.GetReceiptsAsync(reportDate),
                CardMasters = await _hisRepo.GetCardMasterAsync(),
                InvoiceRows = await _hisRepo.GetInvoicesAsync(reportDate),
                


            };
            TxtLog.AppendText($"Receipt: {reportData.ReceiptRows.Count} บิล (Card Master: {reportData.CardMasters.Count} รายการ)\n");
            TxtLog.AppendText($"PMPA-ALL: {reportData.PmpaAllRows.Count} แผนก ({reportData.PmpaAllRows.Sum(x => x.Sum)} Visit)\n");
            TxtLog.AppendText($"PMPA-S3: {reportData.PmpaS3Rows.Count} แผนก ({reportData.PmpaS3Rows.Sum(x => x.Sum)} Visit)\n");
            TxtLog.AppendText($"PMPA S3+Other: {reportData.PmpaS3OtherRows.Count} แผนก ({reportData.PmpaS3OtherRows.Sum(x => x.Sum)} Visit)\n");
            TxtLog.AppendText($"Patient Count -> All: {reportData.PmpaAllPatientCount} คน, S3: {reportData.PmpaS3PatientCount} คน\n");

            // 2. สร้างไฟล์ Excel
            var result = _excelService.TestGenerateFromTemplate(templatePath, outputPath, reportData);
            TxtLog.AppendText(result);

            // 3. เปิดไฟล์ Excel ขึ้นมาตรวจดูทันที
            Process.Start(new ProcessStartInfo(outputPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            TxtLog.AppendText($"\n[ERROR] {ex.Message}\n{ex.StackTrace}");
        }
    }

    private async void BtnTestDb_Click(object sender, RoutedEventArgs e)
    {
        TxtLog.AppendText("กำลังทดสอบเชื่อมต่อ SQL Server...\n");
        var (isSuccess, message) = await _hisRepo.TestConnectionAsync();
        TxtLog.AppendText($"{(isSuccess ? "[OK]" : "[FAIL]")} {message}\n");
    }
}