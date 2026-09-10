USE [master];
GO
IF DB_ID(N'AuthenticationDb') IS NULL CREATE DATABASE [AuthenticationDb];
GO
IF SUSER_ID(N'mixibook_authentication') IS NULL
    CREATE LOGIN [mixibook_authentication] WITH PASSWORD = '$(AUTHENTICATION_DB_PASSWORD)', CHECK_POLICY = ON;
GO
USE [AuthenticationDb];
GO
IF USER_ID(N'mixibook_authentication') IS NULL
    CREATE USER [mixibook_authentication] FOR LOGIN [mixibook_authentication];
IF IS_ROLEMEMBER(N'db_owner', N'mixibook_authentication') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [mixibook_authentication];
GO

USE [master];
GO
IF DB_ID(N'SeriesDb') IS NULL CREATE DATABASE [SeriesDb];
GO
IF SUSER_ID(N'mixibook_series') IS NULL
    CREATE LOGIN [mixibook_series] WITH PASSWORD = '$(SERIES_DB_PASSWORD)', CHECK_POLICY = ON;
GO
USE [SeriesDb];
GO
IF USER_ID(N'mixibook_series') IS NULL
    CREATE USER [mixibook_series] FOR LOGIN [mixibook_series];
IF IS_ROLEMEMBER(N'db_owner', N'mixibook_series') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [mixibook_series];
GO

USE [master];
GO
IF DB_ID(N'ChaptersDb') IS NULL CREATE DATABASE [ChaptersDb];
GO
IF SUSER_ID(N'mixibook_chapters') IS NULL
    CREATE LOGIN [mixibook_chapters] WITH PASSWORD = '$(CHAPTERS_DB_PASSWORD)', CHECK_POLICY = ON;
GO
USE [ChaptersDb];
GO
IF USER_ID(N'mixibook_chapters') IS NULL
    CREATE USER [mixibook_chapters] FOR LOGIN [mixibook_chapters];
IF IS_ROLEMEMBER(N'db_owner', N'mixibook_chapters') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [mixibook_chapters];
GO

USE [master];
GO
IF DB_ID(N'LibraryDb') IS NULL CREATE DATABASE [LibraryDb];
GO
IF SUSER_ID(N'mixibook_library') IS NULL
    CREATE LOGIN [mixibook_library] WITH PASSWORD = '$(LIBRARY_DB_PASSWORD)', CHECK_POLICY = ON;
GO
USE [LibraryDb];
GO
IF USER_ID(N'mixibook_library') IS NULL
    CREATE USER [mixibook_library] FOR LOGIN [mixibook_library];
IF IS_ROLEMEMBER(N'db_owner', N'mixibook_library') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [mixibook_library];
GO

USE [master];
GO
IF DB_ID(N'CommunityDb') IS NULL CREATE DATABASE [CommunityDb];
GO
IF SUSER_ID(N'mixibook_community') IS NULL
    CREATE LOGIN [mixibook_community] WITH PASSWORD = '$(COMMUNITY_DB_PASSWORD)', CHECK_POLICY = ON;
GO
USE [CommunityDb];
GO
IF USER_ID(N'mixibook_community') IS NULL
    CREATE USER [mixibook_community] FOR LOGIN [mixibook_community];
IF IS_ROLEMEMBER(N'db_owner', N'mixibook_community') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [mixibook_community];
GO

USE [master];
GO
IF DB_ID(N'NotificationDb') IS NULL CREATE DATABASE [NotificationDb];
GO
IF SUSER_ID(N'mixibook_notification') IS NULL
    CREATE LOGIN [mixibook_notification] WITH PASSWORD = '$(NOTIFICATION_DB_PASSWORD)', CHECK_POLICY = ON;
GO
USE [NotificationDb];
GO
IF USER_ID(N'mixibook_notification') IS NULL
    CREATE USER [mixibook_notification] FOR LOGIN [mixibook_notification];
IF IS_ROLEMEMBER(N'db_owner', N'mixibook_notification') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [mixibook_notification];
GO

