-- ============================================================================
-- AquaBill - Mẫu kịch bản Sao lưu & Diễn tập Khôi phục (Backup / Restore Drill)
-- Lưu ý: Điều chỉnh đường dẫn lưu backup theo hạ tầng thực tế và quyền dịch vụ SQL.
-- Chuyển Recovery Model sang FULL nếu doanh nghiệp yêu cầu khôi phục theo thời điểm (PITR).
-- ============================================================================

-- 1. Kiểm tra Recovery Model hiện tại
SELECT name, recovery_model_desc, state_desc
FROM sys.databases
WHERE name = N'AquaBill';
GO

-- 2. Sao lưu đầy đủ (Full Backup) + Kiểm tra toàn vẹn CHECKSUM
/*
DECLARE @BackupFile NVARCHAR(400) = N'E:\SQLBackups\AquaBill_Full_' + FORMAT(GETDATE(), 'yyyyMMdd_HHmmss') + N'.bak';
BACKUP DATABASE [AquaBill]
TO DISK = @BackupFile
WITH CHECKSUM, INIT, NAME = N'AquaBill Full Backup';

-- Bắt buộc kiểm tra file backup đọc được sau khi ghi
RESTORE VERIFYONLY FROM DISK = @BackupFile WITH CHECKSUM;
*/
GO

-- 3. Diễn tập khôi phục sang database kiểm chứng (KHÔNG ghi đè database đang chạy)
/*
RESTORE FILELISTONLY FROM DISK = N'E:\SQLBackups\AquaBill_Full_YYYYMMDD_HHMMSS.bak';

RESTORE DATABASE [AquaBill_RestoreDrill]
FROM DISK = N'E:\SQLBackups\AquaBill_Full_YYYYMMDD_HHMMSS.bak'
WITH
    MOVE N'AquaBill'     TO N'E:\SQLData\AquaBill_RestoreDrill.mdf',
    MOVE N'AquaBill_log' TO N'E:\SQLData\AquaBill_RestoreDrill_log.ldf',
    RECOVERY,
    STATS = 10;

DBCC CHECKDB (N'AquaBill_RestoreDrill') WITH NO_INFOMSGS;
*/
GO
