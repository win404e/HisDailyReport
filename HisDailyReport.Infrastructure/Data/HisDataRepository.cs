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

    public async Task<List<PmpaDepartmentRow>> GetPmpaAsync(DateTime reportDate, string? insCod = null)
    {
        var sql = @"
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
              {0}
            GROUP BY 
                d.DepCod, 
                o.OcmDgsNfs, 
                dbo.GetDepartmentName(d.DepCod, LEFT(o.OcmAcpDtm, 8)), 
                LEFT(o.OcmAcpDtm, 8)     
        ) AS LST      
        GROUP BY DepCod, DepName
        ORDER BY DepCod;";

        var insFilter = string.IsNullOrEmpty(insCod) ? "" : "AND o.OcmInsCod = @InsCod";
        var finalSql = string.Format(sql, insFilter);

        var dateStr = reportDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        using var conn = _connectionFactory.CreateConnection();

        var rows = await conn.QueryAsync<PmpaDepartmentRow>(finalSql, new
        {
            StartDtm = $"{dateStr}0000",
            EndDtm = $"{dateStr}2359",
            DateStr = dateStr,
            InsCod = insCod
        });

        return rows.ToList();
    }



    public async Task<int> GetPmpaPatientCountAsync(DateTime reportDate, string? insCod = null)
    {
        var sql = @"
        SELECT COUNT(DISTINCT o.OcmChtNum)
        FROM OcmInf AS o WITH (NOLOCK)
        INNER JOIN DepMst AS d ON d.DepCod = o.OcmDepCod
        INNER JOIN PbsInf AS p WITH (NOLOCK) ON p.PbsChtNum = o.OcmChtNum
        WHERE o.OcmAcpDtm BETWEEN @StartDtm AND @EndDtm
          AND o.OcmPatTyp = 'O'
          AND o.OcmComStt NOT LIKE 'C%'
          AND o.OcmVstNum <> ''
          AND @DateStr BETWEEN d.DepAdpDte AND d.DepExpDte
          AND d.DepCodStt IN ('D', 'B')";

        if (!string.IsNullOrEmpty(insCod))
        {
            sql += " AND o.OcmInsCod = @InsCod";
        }

        var dateStr = reportDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        using var conn = _connectionFactory.CreateConnection();

        return await conn.ExecuteScalarAsync<int>(sql, new
        {
            StartDtm = $"{dateStr}0000",
            EndDtm = $"{dateStr}2359",
            DateStr = dateStr,
            InsCod = insCod
        });
    }

    public async Task<List<ReceiptRow>> GetReceiptsAsync(DateTime reportDate)
    {
        const string sql = @"
        SELECT 
            LTRIM(RTRIM(L.PatTyp)) AS PatTyp,
            LTRIM(RTRIM(L.RcpNum)) AS RcpNum,
            LTRIM(RTRIM(L.BilNum)) AS BilNum,
            LTRIM(RTRIM(L.UpdDtm)) AS UpdDtm,
            L.ChtNum,
            LTRIM(RTRIM(dbo.GetOrpVNAN_Number(L.OcmNum))) AS Vnan,
            LTRIM(RTRIM(L.PatNam)) AS PatNam,
            LTRIM(RTRIM(L.OrpStt)) AS OrpStt,
            L.TotAmt,
            L.GrnAmt,
            L.OldAmt,
            DisAmt2 = (
                CASE L.CtrSeq 
                    WHEN 0 THEN L.DisAmt 
                    ELSE (
                        CASE L.PatTyp 
                            WHEN 'E' THEN dbo.AdjustmentAmount('N', dbo.ReturnOdlDisAmt(L.RcpNum, L.OldNum, -1, 'AMT', 'N'), '') 
                            ELSE (
                                CASE dbo.GetCtrDisCut(L.CtrCod, L.AccDte) 
                                    WHEN 'N' THEN dbo.ReturnOdlDisAmt(L.RcpNum, L.OldNum, -1, 'AMT', 'C1') 
                                    ELSE dbo.AdjustmentAmount('C1', dbo.ReturnOdlDisAmt(L.RcpNum, L.OldNum, -1, 'AMT', 'C1'), '') 
                                END
                            ) 
                        END
                    ) 
                END
            ),
            L.PayAmt,
            L.CasAmt,
            L.CrdAmt,
            L.ChkAmt,
            LTRIM(RTRIM(L.UidCod)) AS UidCod,
            LTRIM(RTRIM(L.AccDte)) AS AccDte,
            ISNULL(CardAgg.CardDetails, '') AS CardDetails,
            LTRIM(RTRIM(ISNULL(L.RetYon, 'N'))) AS RetYon,
            LTRIM(RTRIM(dbo.GetContractName(L.CtrCod, L.AccDte, ''))) AS CtrNam
        FROM v_OrpOhtList L WITH (NOLOCK)
        OUTER APPLY (
            SELECT CardDetails = STUFF((
                SELECT ';' + LTRIM(RTRIM(c.CrdCod)) + ':' + CAST(c.CrdNewAmt AS VARCHAR(30))
                FROM dbo.SelectCardInfo(L.RcpNum, ISNULL(L.OldNum, ''), L.CrdAmt) c
                FOR XML PATH(''), TYPE
            ).value('.', 'NVARCHAR(MAX)'), 1, 1, '')
            WHERE L.CrdAmt <> 0
        ) CardAgg
        WHERE (
                (L.OrpStt = 'ORC' AND L.RcpStt IN ('B', 'C')) 
                OR (L.OrpStt = 'IRC' AND L.RcpStt IN ('G', 'O')) 
                OR (L.OrpStt NOT IN ('IRC', 'ORC') AND L.CtrSeq = 0)
              ) 
          AND L.BilNum NOT LIKE 'TR%' 
          AND L.AccDte BETWEEN @DateStr AND @DateStr 
          AND RIGHT(L.UpdDtm, 4) BETWEEN '0000' AND '2359' 
          AND (
                NOT (L.PayAmt = 0 AND L.CasAmt = 0 AND L.CrdAmt = 0 AND L.ChkAmt = 0 AND L.DisAmt = 0) 
                OR (L.RetRsn = 'RCAN')
              )

        UNION ALL

        SELECT 
            LTRIM(RTRIM(OrpPatTyp)) AS PatTyp,
            LTRIM(RTRIM(OrpRcpNum)) AS RcpNum,
            LTRIM(RTRIM(OrpBilNum)) AS BilNum,
            LTRIM(RTRIM(OrpUpdDtm)) AS UpdDtm,
            OrpChtNum AS ChtNum,
            LTRIM(RTRIM(dbo.GetOrpVNAN_Number(OrpOcmNum))) AS Vnan,
            LTRIM(RTRIM(dbo.GetPatientName(OrpChtNum, '', 'Y'))) AS PatNam,
            'ORP' AS OrpStt,
            0 AS TotAmt,
            0 AS GrnAmt,
            0 AS OldAmt,
            0 AS DisAmt2,
            0 AS PayAmt,
            0 AS CasAmt,
            0 AS CrdAmt,
            0 AS ChkAmt,
            LTRIM(RTRIM(OrpUidCod)) AS UidCod,
            LTRIM(RTRIM(OrpAccDte)) AS AccDte,
            '' AS CardDetails,
            'Y' AS RetYon,
            '' AS CtrNam
        FROM OrpInf WITH (NOLOCK) 
        WHERE OrpRcpYon = 'N' 
          AND OrpRetRsn = 'Cancel Receipt for Manual Receipt' 
          AND OrpAccDte BETWEEN @DateStr AND @DateStr 
          AND RIGHT(OrpUpdDtm, 4) BETWEEN '0000' AND '2359' 

        ORDER BY PatTyp, BilNum;";

        var dateStr = reportDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        using var conn = _connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<ReceiptRow>(sql, new { DateStr = dateStr });

        return rows.ToList();
    }
    public async Task<List<InvoiceRow>> GetInvoicesAsync(DateTime reportDate)
    {
        const string sql = @"
        SELECT 
            LTRIM(RTRIM(L.PatTyp)) AS PatTyp,
            LTRIM(RTRIM(L.RcpNum)) AS RcpNum,
            LTRIM(RTRIM(L.BilNum)) AS BilNum,
            LTRIM(RTRIM(L.UpdDtm)) AS UpdDtm,
            L.ChtNum,
            LTRIM(RTRIM(dbo.GetOrpVNAN_Number(L.OcmNum))) AS Vnan,
            LTRIM(RTRIM(L.PatNam)) AS PatNam,
            L.InsAmt,
            DisAmt2 = (
                CASE L.CtrSeq 
                    WHEN 0 THEN L.DisAmt 
                    ELSE (
                        CASE L.PatTyp 
                            WHEN 'E' THEN dbo.AdjustmentAmount('N', dbo.ReturnOdlDisAmt(L.RcpNum, L.OldNum, -1, 'AMT', 'N'), '')
                            ELSE (
                                CASE dbo.GetCtrDisCut(L.CtrCod, L.AccDte) 
                                    WHEN 'N' THEN dbo.ReturnOdlDisAmt(L.RcpNum, L.OldNum, -1, 'AMT', 'C1')
                                    ELSE dbo.AdjustmentAmount('C1', dbo.ReturnOdlDisAmt(L.RcpNum, L.OldNum, -1, 'AMT', 'C1'), '')
                                END
                            )
                        END
                    )
                END
            ),
            LTRIM(RTRIM(L.UidCod)) AS UidCod,
            LTRIM(RTRIM(L.AccDte)) AS AccDte,
            LTRIM(RTRIM(ISNULL(L.RetYon, 'N'))) AS RetYon,
            LTRIM(RTRIM(dbo.GetContractName(L.CtrCod, L.AccDte, ''))) AS CtrNam
        FROM v_OrpOhtList L WITH (NOLOCK)
        WHERE L.OrpStt NOT IN ('IRC', 'ORC') 
          AND L.CtrSeq > 0
          AND L.AccDte BETWEEN @DateStr AND @DateStr
          AND RIGHT(L.UpdDtm, 4) BETWEEN '0000' AND '2359'
          AND NOT L.InsAmt = 0

        UNION ALL

        SELECT 
            LTRIM(RTRIM(OrpPatTyp)) AS PatTyp,
            LTRIM(RTRIM(OrpRcpNum)) AS RcpNum,
            LTRIM(RTRIM(OrpBilNum)) AS BilNum,
            LTRIM(RTRIM(OrpUpdDtm)) AS UpdDtm,
            OrpChtNum AS ChtNum,
            LTRIM(RTRIM(dbo.GetOrpVNAN_Number(OrpOcmNum))) AS Vnan,
            LTRIM(RTRIM(dbo.GetPatientName(OrpChtNum, '', 'Y'))) AS PatNam,
            0 AS InsAmt,
            0 AS DisAmt2,
            LTRIM(RTRIM(OrpUidCod)) AS UidCod,
            LTRIM(RTRIM(OrpAccDte)) AS AccDte,
            'Y' AS RetYon,
            '' AS CtrNam
        FROM OrpInf WITH (NOLOCK)
        WHERE OrpRcpYon = 'N'
          AND OrpRetRsn = 'Cancel Receipt for Manual Receipt'
          AND OrpAccDte BETWEEN @DateStr AND @DateStr
          AND RIGHT(OrpUpdDtm, 4) BETWEEN '0000' AND '2359'

        ORDER BY PatTyp, BilNum;";

        var dateStr = reportDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        using var conn = _connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<InvoiceRow>(sql, new { DateStr = dateStr });

        return rows.ToList();
    }
    public async Task<List<CardMasterItem>> GetCardMasterAsync()
    {
        const string sql = @"
        SELECT 
            LTRIM(RTRIM(DtlCod)) AS DtlCod,
            LTRIM(RTRIM(DtlCodNam)) AS DtlCodNam,
            DtlDspSeq
        FROM DtlMst WITH (NOLOCK)
        WHERE DtlTblCod = 'CRDTBL'
        ORDER BY DtlDspSeq;";

        using var conn = _connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<CardMasterItem>(sql);
        return rows.ToList();
    }

}