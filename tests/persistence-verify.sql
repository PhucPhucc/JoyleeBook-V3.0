USE SeriesDb;
GO
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties
    WHERE class = 0 AND name = N'JoyleeBookPersistenceProbe'
    AND CONVERT(nvarchar(100), value) = N'persisted-through-restart')
    THROW 51000, 'Persistence probe missing', 1;
PRINT 'Persistence probe survived restart and repeated initialization';
EXEC sys.sp_dropextendedproperty @name=N'JoyleeBookPersistenceProbe';
GO
