using Dapper;
using HisDailyReport.Core.Models;
using System.Globalization;

namespace HisDailyReport.Infrastructure.Data;

public class HisDataRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public HisDataRepository(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <summary>
    /// ทดสอบการเชื่อมต่อฐานข้อมูล SQL Server
    /// </summary>
    public async Task<(bool IsSuccess, string Message)> TestConnectionAsync()
    {
        try
        {
            using var conn = _connectionFactory.CreateConnection();
            var serverTime = await conn.ExecuteScalarAsync<DateTime>("SELECT GETDATE()");
            return (true, $"เชื่อมต่อสำเร็จ! เวลาบน Server: {serverTime:dd/MM/yyyy HH:mm:ss}");
        }
        catch (Exception ex)
        {
            return (false, $"เชื่อมต่อไม่สำเร็จ: {ex.Message}");
        }
    }
    public async Task<List<PmpaDepartmentRow>> GetPmpaAllAsync(DateTime reportDate)
    {
        const string sql = @"
        SELECT 
            DepName AS Department,
            SUM(CASE WHEN OcmDgsNfs = '1' THEN ResultCol ELSE 0 END) AS FirstVisit,
            SUM(CASE WHEN OcmDgsNfs = '2' THEN ResultCol ELSE 0 END) AS FirstForDep,
            SUM(CASE WHEN OcmDgsNfs = '0' THEN ResultCol ELSE 0 END) AS Revisit
        FROM 
        (       
            SELECT 
                d.DepCod, 
                CASE WHEN o.OcmDgsNfs = '' THEN '0' ELSE o.OcmDgsNfs END AS OcmDgsNfs, 
                dbo.GetDepartmentName(d.DepCod, LEFT(o.OcmAcpDtm, 8)) AS DepName, 
                COUNT(o.OcmNum) AS ResultCol
            FROM OcmInf AS o WITH (NOLOCK)
            INNER JOIN DepMst AS d ON d.DepCod = o.OcmDepCod
            INNER JOIN PbsInf AS p WITH (NOLOCK) ON p.PbsChtNum = o.OcmChtNum
            WHERE o.OcmAcpDtm BETWEEN @StartDtm AND @EndDtm
              AND o.OcmPatTyp = 'O'
              AND o.OcmComStt NOT LIKE 'C%'
              AND o.OcmVstNum <> ''
              AND @DateStr BETWEEN d.DepAdpDte AND d.DepExpDte
              AND d.DepCodStt IN ('D', 'B')
            GROUP BY 
                d.DepCod, 
                o.OcmDgsNfs, 
                dbo.GetDepartmentName(d.DepCod, LEFT(o.OcmAcpDtm, 8)), 
                LEFT(o.OcmAcpDtm, 8)     
        ) AS LST      
        GROUP BY DepCod, DepName
        ORDER BY DepCod;";

        var dateStr = reportDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        using var conn = _connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<PmpaDepartmentRow>(sql, new
        {
            StartDtm = $"{dateStr}0000",
            EndDtm = $"{dateStr}2359",
            DateStr = dateStr
        });

        return rows.ToList();
    }

}