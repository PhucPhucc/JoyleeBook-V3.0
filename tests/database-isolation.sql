SET NOCOUNT ON;
EXECUTE AS LOGIN = 'joyleebook_authentication';
IF HAS_DBACCESS('AuthenticationDb') <> 1 THROW 51000, 'Own database inaccessible', 1;
IF HAS_DBACCESS('SeriesDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('ChaptersDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('LibraryDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('CommunityDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('NotificationDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
REVERT;
PRINT 'Authentication: own database accessible; other five denied';
GO
EXECUTE AS LOGIN = 'joyleebook_series';
IF HAS_DBACCESS('SeriesDb') <> 1 THROW 51000, 'Own database inaccessible', 1;
IF HAS_DBACCESS('AuthenticationDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('ChaptersDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('LibraryDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('CommunityDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('NotificationDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
REVERT;
PRINT 'Series: own database accessible; other five denied';
GO
EXECUTE AS LOGIN = 'joyleebook_chapters';
IF HAS_DBACCESS('ChaptersDb') <> 1 THROW 51000, 'Own database inaccessible', 1;
IF HAS_DBACCESS('AuthenticationDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('SeriesDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('LibraryDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('CommunityDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('NotificationDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
REVERT;
PRINT 'Chapters: own database accessible; other five denied';
GO
EXECUTE AS LOGIN = 'joyleebook_library';
IF HAS_DBACCESS('LibraryDb') <> 1 THROW 51000, 'Own database inaccessible', 1;
IF HAS_DBACCESS('AuthenticationDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('SeriesDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('ChaptersDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('CommunityDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('NotificationDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
REVERT;
PRINT 'Library: own database accessible; other five denied';
GO
EXECUTE AS LOGIN = 'joyleebook_community';
IF HAS_DBACCESS('CommunityDb') <> 1 THROW 51000, 'Own database inaccessible', 1;
IF HAS_DBACCESS('AuthenticationDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('SeriesDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('ChaptersDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('LibraryDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('NotificationDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
REVERT;
PRINT 'Community: own database accessible; other five denied';
GO
EXECUTE AS LOGIN = 'joyleebook_notification';
IF HAS_DBACCESS('NotificationDb') <> 1 THROW 51000, 'Own database inaccessible', 1;
IF HAS_DBACCESS('AuthenticationDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('SeriesDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('ChaptersDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('LibraryDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
IF HAS_DBACCESS('CommunityDb') <> 0 THROW 51000, 'Cross database access allowed', 1;
REVERT;
PRINT 'Notification: own database accessible; other five denied';
GO
USE SeriesDb;
GO
IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0) THROW 51000, 'Unexpected business table', 1;
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 0 AND name = 'JoyleeBookPersistenceProbe')
    EXEC sys.sp_addextendedproperty @name=N'JoyleeBookPersistenceProbe', @value=N'persisted-through-restart';
GO

