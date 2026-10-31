USE [master];
GO
IF DB_ID(N'AuthenticationDb') IS NULL CREATE DATABASE [AuthenticationDb];
GO
IF SUSER_ID(N'joyleebook_authentication') IS NULL
    CREATE LOGIN [joyleebook_authentication] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)', CHECK_POLICY = ON;
ELSE IF PWDCOMPARE('$(SERVICES_DB_PASSWORD)', CONVERT(varbinary(256), LOGINPROPERTY(N'joyleebook_authentication', 'PasswordHash'))) = 0
    ALTER LOGIN [joyleebook_authentication] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)';
GO
USE [AuthenticationDb];
GO
IF USER_ID(N'joyleebook_authentication') IS NULL
    CREATE USER [joyleebook_authentication] FOR LOGIN [joyleebook_authentication];
IF IS_ROLEMEMBER(N'db_owner', N'joyleebook_authentication') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [joyleebook_authentication];
GO

USE [master];
GO
IF DB_ID(N'ChaptersDb') IS NULL CREATE DATABASE [ChaptersDb];
GO
IF SUSER_ID(N'joyleebook_chapters') IS NULL
    CREATE LOGIN [joyleebook_chapters] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)', CHECK_POLICY = ON;
ELSE IF PWDCOMPARE('$(SERVICES_DB_PASSWORD)', CONVERT(varbinary(256), LOGINPROPERTY(N'joyleebook_chapters', 'PasswordHash'))) = 0
    ALTER LOGIN [joyleebook_chapters] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)';
GO
USE [ChaptersDb];
GO
IF USER_ID(N'joyleebook_chapters') IS NULL
    CREATE USER [joyleebook_chapters] FOR LOGIN [joyleebook_chapters];
IF IS_ROLEMEMBER(N'db_owner', N'joyleebook_chapters') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [joyleebook_chapters];
GO

USE [master];
GO
IF DB_ID(N'LibraryDb') IS NULL CREATE DATABASE [LibraryDb];
GO
IF SUSER_ID(N'joyleebook_library') IS NULL
    CREATE LOGIN [joyleebook_library] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)', CHECK_POLICY = ON;
ELSE IF PWDCOMPARE('$(SERVICES_DB_PASSWORD)', CONVERT(varbinary(256), LOGINPROPERTY(N'joyleebook_library', 'PasswordHash'))) = 0
    ALTER LOGIN [joyleebook_library] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)';
GO
USE [LibraryDb];
GO
IF USER_ID(N'joyleebook_library') IS NULL
    CREATE USER [joyleebook_library] FOR LOGIN [joyleebook_library];
IF IS_ROLEMEMBER(N'db_owner', N'joyleebook_library') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [joyleebook_library];
GO

USE [master];
GO
IF DB_ID(N'CommunityDb') IS NULL CREATE DATABASE [CommunityDb];
GO
IF SUSER_ID(N'joyleebook_community') IS NULL
    CREATE LOGIN [joyleebook_community] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)', CHECK_POLICY = ON;
ELSE IF PWDCOMPARE('$(SERVICES_DB_PASSWORD)', CONVERT(varbinary(256), LOGINPROPERTY(N'joyleebook_community', 'PasswordHash'))) = 0
    ALTER LOGIN [joyleebook_community] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)';
GO
USE [CommunityDb];
GO
IF USER_ID(N'joyleebook_community') IS NULL
    CREATE USER [joyleebook_community] FOR LOGIN [joyleebook_community];
IF IS_ROLEMEMBER(N'db_owner', N'joyleebook_community') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [joyleebook_community];
GO

USE [master];
GO
IF DB_ID(N'NotificationDb') IS NULL CREATE DATABASE [NotificationDb];
GO
IF SUSER_ID(N'joyleebook_notification') IS NULL
    CREATE LOGIN [joyleebook_notification] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)', CHECK_POLICY = ON;
ELSE IF PWDCOMPARE('$(SERVICES_DB_PASSWORD)', CONVERT(varbinary(256), LOGINPROPERTY(N'joyleebook_notification', 'PasswordHash'))) = 0
    ALTER LOGIN [joyleebook_notification] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)';
GO
USE [NotificationDb];
GO
IF USER_ID(N'joyleebook_notification') IS NULL
    CREATE USER [joyleebook_notification] FOR LOGIN [joyleebook_notification];
IF IS_ROLEMEMBER(N'db_owner', N'joyleebook_notification') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [joyleebook_notification];
GO

USE [master];
GO
IF DB_ID(N'SeriesDb') IS NULL CREATE DATABASE [SeriesDb];
GO
IF SUSER_ID(N'joyleebook_series') IS NULL
    CREATE LOGIN [joyleebook_series] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)', CHECK_POLICY = ON;
ELSE IF PWDCOMPARE('$(SERVICES_DB_PASSWORD)', CONVERT(varbinary(256), LOGINPROPERTY(N'joyleebook_series', 'PasswordHash'))) = 0
    ALTER LOGIN [joyleebook_series] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)';
GO
USE [SeriesDb];
GO
IF USER_ID(N'joyleebook_series') IS NULL
    CREATE USER [joyleebook_series] FOR LOGIN [joyleebook_series];
IF IS_ROLEMEMBER(N'db_owner', N'joyleebook_series') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [joyleebook_series];
GO

USE [master];
GO
IF DB_ID(N'UserDb') IS NULL CREATE DATABASE [UserDb];
GO
IF SUSER_ID(N'joyleebook_user') IS NULL
    CREATE LOGIN [joyleebook_user] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)', CHECK_POLICY = ON;
ELSE IF PWDCOMPARE('$(SERVICES_DB_PASSWORD)', CONVERT(varbinary(256), LOGINPROPERTY(N'joyleebook_user', 'PasswordHash'))) = 0
    ALTER LOGIN [joyleebook_user] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)';
GO
USE [UserDb];
GO
IF USER_ID(N'joyleebook_user') IS NULL
    CREATE USER [joyleebook_user] FOR LOGIN [joyleebook_user];
IF IS_ROLEMEMBER(N'db_owner', N'joyleebook_user') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [joyleebook_user];
GO

USE [master];
GO
IF DB_ID(N'PaymentDb') IS NULL CREATE DATABASE [PaymentDb];
GO
IF SUSER_ID(N'joyleebook_payment') IS NULL
    CREATE LOGIN [joyleebook_payment] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)', CHECK_POLICY = ON;
ELSE IF PWDCOMPARE('$(SERVICES_DB_PASSWORD)', CONVERT(varbinary(256), LOGINPROPERTY(N'joyleebook_payment', 'PasswordHash'))) = 0
    ALTER LOGIN [joyleebook_payment] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)';
GO
USE [PaymentDb];
GO
IF USER_ID(N'joyleebook_payment') IS NULL
    CREATE USER [joyleebook_payment] FOR LOGIN [joyleebook_payment];
IF IS_ROLEMEMBER(N'db_owner', N'joyleebook_payment') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [joyleebook_payment];
GO

USE [master];
GO
IF DB_ID(N'AnalyticsDb') IS NULL CREATE DATABASE [AnalyticsDb];
GO
IF SUSER_ID(N'joyleebook_analytics') IS NULL
    CREATE LOGIN [joyleebook_analytics] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)', CHECK_POLICY = ON;
ELSE IF PWDCOMPARE('$(SERVICES_DB_PASSWORD)', CONVERT(varbinary(256), LOGINPROPERTY(N'joyleebook_analytics', 'PasswordHash'))) = 0
    ALTER LOGIN [joyleebook_analytics] WITH PASSWORD = '$(SERVICES_DB_PASSWORD)';
GO
USE [AnalyticsDb];
GO
IF USER_ID(N'joyleebook_analytics') IS NULL
    CREATE USER [joyleebook_analytics] FOR LOGIN [joyleebook_analytics];
IF IS_ROLEMEMBER(N'db_owner', N'joyleebook_analytics') <> 1
    ALTER ROLE [db_owner] ADD MEMBER [joyleebook_analytics];
GO
