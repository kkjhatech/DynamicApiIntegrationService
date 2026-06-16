-- ======================================================================
-- Stored Procedures for Dynamic API Integration Windows Service
-- ======================================================================

-- ======================================================================
-- usp_GetActiveApiConfigurations
-- Purpose: Retrieves all active API configurations for processing.
-- ======================================================================
IF EXISTS (SELECT * FROM sys.objects WHERE name = 'usp_GetActiveApiConfigurations')
    DROP PROCEDURE [dbo].[usp_GetActiveApiConfigurations];
GO

CREATE PROCEDURE [dbo].[usp_GetActiveApiConfigurations]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [API_Id],
        [API_Name],
        [API_URL],
        [HTTP_Method],
        [Authentication_Type],
        [Username],
        [Password],
        [Token],
        [Token_Expiry],
        [Request_Body],
        [Header_Details],
        [StoredProcedure_Name],
        [Polling_Interval_Sec],
        [Retry_Count],
        [Retry_Delay_Ms],
        [Timeout_Sec],
        [Is_Active],
        [Created_Date],
        [Modified_Date]
    FROM [dbo].[API_Master]
    WHERE [Is_Active] = 1
    ORDER BY [API_Name];
END
GO

-- ======================================================================
-- usp_GetAuthenticationConfig
-- Purpose: Retrieves authentication configuration for a given API.
-- ======================================================================
IF EXISTS (SELECT * FROM sys.objects WHERE name = 'usp_GetAuthenticationConfig')
    DROP PROCEDURE [dbo].[usp_GetAuthenticationConfig];
GO

CREATE PROCEDURE [dbo].[usp_GetAuthenticationConfig]
    @API_Id INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP 1
        [Auth_Id],
        [API_Id],
        [Auth_Type],
        [Auth_URL],
        [Auth_HTTP_Method],
        [Auth_Username],
        [Auth_Password],
        [Auth_ClientId],
        [Auth_ClientSecret],
        [Auth_Scope],
        [Auth_GrantType],
        [Auth_RequestBody],
        [Token_Field_Path],
        [Expiry_Field_Path],
        [Is_Active]
    FROM [dbo].[API_Authentication]
    WHERE [API_Id] = @API_Id AND [Is_Active] = 1;
END
GO

-- ======================================================================
-- usp_ExecuteDynamicRequestProcedure
-- Purpose: Dynamically executes a stored procedure to generate
--          request parameters for a given API.
-- ======================================================================
IF EXISTS (SELECT * FROM sys.objects WHERE name = 'usp_ExecuteDynamicRequestProcedure')
    DROP PROCEDURE [dbo].[usp_ExecuteDynamicRequestProcedure];
GO

CREATE PROCEDURE [dbo].[usp_ExecuteDynamicRequestProcedure]
    @ProcedureName NVARCHAR(200),
    @API_Id        INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Sql NVARCHAR(MAX);
    CREATE TABLE #TempResult ([Parameter_Json] NVARCHAR(MAX));

    SET @Sql = 'EXEC ' + QUOTENAME(@ProcedureName) + ' @API_Id = ' + CAST(@API_Id AS NVARCHAR(10));
    INSERT INTO #TempResult ([Parameter_Json])
    EXEC sp_executesql @Sql, N'@API_Id INT', @API_Id = @API_Id;

    INSERT INTO [dbo].[API_Request_Data] ([API_Id], [Parameter_Json], [Status])
    OUTPUT INSERTED.[Request_Data_Id], INSERTED.[Parameter_Json], INSERTED.[Batch_Id]
    SELECT @API_Id, [Parameter_Json], 'Pending'
    FROM #TempResult;

    DROP TABLE #TempResult;
END
GO

-- ======================================================================
-- usp_InsertRequestLog
-- Purpose: Logs an outgoing API request.
-- ======================================================================
IF EXISTS (SELECT * FROM sys.objects WHERE name = 'usp_InsertRequestLog')
    DROP PROCEDURE [dbo].[usp_InsertRequestLog];
GO

CREATE PROCEDURE [dbo].[usp_InsertRequestLog]
    @API_Id          INT,
    @Request_Data_Id BIGINT = NULL,
    @Request_Url     NVARCHAR(2000),
    @Request_Method  NVARCHAR(10),
    @Request_Headers NVARCHAR(MAX) = NULL,
    @Request_Body    NVARCHAR(MAX) = NULL,
    @Batch_Id        UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [dbo].[API_Request_Log]
        ([API_Id], [Request_Data_Id], [Request_Url], [Request_Method],
         [Request_Headers], [Request_Body], [Batch_Id])
    VALUES
        (@API_Id, @Request_Data_Id, @Request_Url, @Request_Method,
         @Request_Headers, @Request_Body, @Batch_Id);

    SELECT SCOPE_IDENTITY() AS [Request_Log_Id];
END
GO

-- ======================================================================
-- usp_InsertResponseLog
-- Purpose: Logs an API response.
-- ======================================================================
IF EXISTS (SELECT * FROM sys.objects WHERE name = 'usp_InsertResponseLog')
    DROP PROCEDURE [dbo].[usp_InsertResponseLog];
GO

CREATE PROCEDURE [dbo].[usp_InsertResponseLog]
    @Request_Log_Id  BIGINT,
    @API_Id          INT,
    @HTTP_Status_Code INT = NULL,
    @Response_Body   NVARCHAR(MAX) = NULL,
    @Is_Success      BIT,
    @Error_Message   NVARCHAR(MAX) = NULL,
    @Duration_Ms     BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [dbo].[API_Response_Log]
        ([Request_Log_Id], [API_Id], [HTTP_Status_Code], [Response_Body],
         [Is_Success], [Error_Message], [Duration_Ms])
    VALUES
        (@Request_Log_Id, @API_Id, @HTTP_Status_Code, @Response_Body,
         @Is_Success, @Error_Message, @Duration_Ms);

    SELECT SCOPE_IDENTITY() AS [Response_Log_Id];
END
GO

-- ======================================================================
-- usp_SaveToken
-- Purpose: Saves or updates the access token for an API.
-- ======================================================================
IF EXISTS (SELECT * FROM sys.objects WHERE name = 'usp_SaveToken')
    DROP PROCEDURE [dbo].[usp_SaveToken];
GO

CREATE PROCEDURE [dbo].[usp_SaveToken]
    @API_Id       INT,
    @Access_Token NVARCHAR(MAX),
    @Token_Type   NVARCHAR(50) = NULL,
    @Expires_In   INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- Deactivate existing tokens
    UPDATE [dbo].[API_Token_Cache]
    SET [Is_Active] = 0
    WHERE [API_Id] = @API_Id AND [Is_Active] = 1;

    -- Insert new token
    INSERT INTO [dbo].[API_Token_Cache]
        ([API_Id], [Access_Token], [Token_Type], [Expires_In],
         [Expiry_Utc], [Created_Utc], [Is_Active])
    VALUES
        (@API_Id, @Access_Token, @Token_Type, @Expires_In,
         CASE WHEN @Expires_In IS NOT NULL
              THEN DATEADD(SECOND, @Expires_In, GETUTCDATE())
              ELSE NULL END,
         GETUTCDATE(), 1);

    -- Also update the API_Master table
    UPDATE [dbo].[API_Master]
    SET [Token] = @Access_Token,
        [Token_Expiry] = CASE WHEN @Expires_In IS NOT NULL
                             THEN DATEADD(SECOND, @Expires_In, GETDATE())
                             ELSE NULL END,
        [Modified_Date] = GETDATE()
    WHERE [API_Id] = @API_Id;
END
GO

-- ======================================================================
-- usp_GetValidToken
-- Purpose: Retrieves a valid (non-expired) token for an API.
-- ======================================================================
IF EXISTS (SELECT * FROM sys.objects WHERE name = 'usp_GetValidToken')
    DROP PROCEDURE [dbo].[usp_GetValidToken];
GO

CREATE PROCEDURE [dbo].[usp_GetValidToken]
    @API_Id INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP 1
        [Token_Id],
        [Access_Token],
        [Token_Type],
        [Expiry_Utc],
        [Created_Utc]
    FROM [dbo].[API_Token_Cache]
    WHERE [API_Id] = @API_Id
      AND [Is_Active] = 1
      AND ([Expiry_Utc] IS NULL OR [Expiry_Utc] > GETUTCDATE())
    ORDER BY [Token_Id] DESC;
END
GO

-- ======================================================================
-- usp_UpdateRequestDataStatus
-- Purpose: Updates the status of a request data record.
-- ======================================================================
IF EXISTS (SELECT * FROM sys.objects WHERE name = 'usp_UpdateRequestDataStatus')
    DROP PROCEDURE [dbo].[usp_UpdateRequestDataStatus];
GO

CREATE PROCEDURE [dbo].[usp_UpdateRequestDataStatus]
    @Request_Data_Id BIGINT,
    @Status          NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [dbo].[API_Request_Data]
    SET [Status] = @Status
    WHERE [Request_Data_Id] = @Request_Data_Id;
END
GO

-- ======================================================================
-- usp_LogError
-- Purpose: Logs an error to the error log table.
-- ======================================================================
IF EXISTS (SELECT * FROM sys.objects WHERE name = 'usp_LogError')
    DROP PROCEDURE [dbo].[usp_LogError];
GO

CREATE PROCEDURE [dbo].[usp_LogError]
    @API_Id       INT = NULL,
    @Error_Source NVARCHAR(200) = NULL,
    @Error_Message NVARCHAR(MAX) = NULL,
    @Stack_Trace  NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [dbo].[API_Error_Log]
        ([API_Id], [Error_Source], [Error_Message], [Stack_Trace])
    VALUES
        (@API_Id, @Error_Source, @Error_Message, @Stack_Trace);
END
GO

PRINT 'All stored procedures created successfully.';
GO
