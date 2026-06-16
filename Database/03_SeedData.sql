-- ======================================================================
-- Sample Seed Data for Dynamic API Integration
-- ======================================================================

-- Sample API 1: Simple GET API - No Authentication
-- Replace URL with a real endpoint in production
INSERT INTO [dbo].[API_Master]
    ([API_Name], [API_URL], [HTTP_Method], [Authentication_Type],
     [Request_Body], [Header_Details], [StoredProcedure_Name],
     [Polling_Interval_Sec], [Retry_Count], [Retry_Delay_Ms], [Timeout_Sec],
     [Is_Active])
VALUES
    ('Sample Public API',
     'https://jsonplaceholder.typicode.com/posts',
     'GET',
     'None',
     NULL,
     '{"Accept": "application/json", "User-Agent": "DynamicIntegrationService/1.0"}',
     NULL,
     60, 3, 1000, 30, 1);
GO

-- Sample API 2: POST API with Bearer Token Authentication
-- Replace with your actual auth API credentials
INSERT INTO [dbo].[API_Master]
    ([API_Name], [API_URL], [HTTP_Method], [Authentication_Type],
     [Request_Body], [Header_Details], [StoredProcedure_Name],
     [Polling_Interval_Sec], [Retry_Count], [Retry_Delay_Ms], [Timeout_Sec],
     [Is_Active])
VALUES
    ('Authenticated Data API',
     'https://api.example.com/v1/data/submit',
     'POST',
     'Bearer',
     '{"transactionId": "{TransactionId}", "amount": {Amount}, "currency": "{Currency}", "timestamp": "{Timestamp}"}',
     '{"Accept": "application/json", "Content-Type": "application/json"}',
     'usp_GeneratePaymentData',
     120, 3, 2000, 60, 1);
GO

-- Authentication config for Sample API 2
INSERT INTO [dbo].[API_Authentication]
    ([API_Id], [Auth_Type], [Auth_URL], [Auth_HTTP_Method],
     [Auth_Username], [Auth_Password], [Auth_ClientId], [Auth_ClientSecret],
     [Auth_Scope], [Auth_GrantType], [Auth_RequestBody],
     [Token_Field_Path], [Expiry_Field_Path], [Is_Active])
SELECT
    [API_Id], 'Bearer', 'https://api.example.com/v1/auth/token', 'POST',
    'service_user', 'encrypted_password_here', 'client_id_here', 'client_secret_here',
    'api_access', 'client_credentials',
    '{"client_id":"{ClientId}","client_secret":"{ClientSecret}","grant_type":"{GrantType}"}',
    'access_token', 'expires_in', 1
FROM [dbo].[API_Master]
WHERE [API_Name] = 'Authenticated Data API';
GO

-- ======================================================================
-- Sample Stored Procedure: Generates payment data for API request
-- ======================================================================
IF EXISTS (SELECT * FROM sys.objects WHERE name = 'usp_GeneratePaymentData')
    DROP PROCEDURE [dbo].[usp_GeneratePaymentData];
GO

CREATE PROCEDURE [dbo].[usp_GeneratePaymentData]
    @API_Id INT
AS
BEGIN
    SET NOCOUNT ON;

    -- In a real scenario, this would fetch data from business tables
    -- and return rows that need to be sent to the API
    SELECT
        @API_Id AS [API_Id],
        (
            SELECT
                NEWID() AS [TransactionId],
                CAST(ROUND(RAND() * 1000, 2) AS DECIMAL(10,2)) AS [Amount],
                'USD' AS [Currency],
                FORMAT(GETUTCDATE(), 'yyyy-MM-ddTHH:mm:ssZ') AS [Timestamp]
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
        ) AS [Parameter_Json];
END
GO

-- ======================================================================
-- Cleanup old logs stored procedure (call on schedule)
-- ======================================================================
IF EXISTS (SELECT * FROM sys.objects WHERE name = 'usp_PurgeOldLogs')
    DROP PROCEDURE [dbo].[usp_PurgeOldLogs];
GO

CREATE PROCEDURE [dbo].[usp_PurgeOldLogs]
    @RetentionDays INT = 30
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM [dbo].[API_Response_Log] WHERE [Response_Time] < DATEADD(DAY, -@RetentionDays, GETDATE());
    DELETE FROM [dbo].[API_Request_Log] WHERE [Request_Time] < DATEADD(DAY, -@RetentionDays, GETDATE());
    DELETE FROM [dbo].[API_Error_Log] WHERE [Logged_At] < DATEADD(DAY, -@RetentionDays, GETDATE());
    DELETE FROM [dbo].[API_Request_Data] WHERE [Created_Date] < DATEADD(DAY, -@RetentionDays, GETDATE());

    PRINT 'Purged logs older than ' + CAST(@RetentionDays AS NVARCHAR(10)) + ' days.';
END
GO

PRINT 'Seed data and sample procedures created.';
GO
