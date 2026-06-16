# Dynamic API Integration Windows Service

A production-grade Windows Service built with C# (.NET Framework 4.8) that dynamically integrates with multiple third-party REST APIs. All API configurations are stored in SQL Server, enabling zero-code changes when adding or modifying API integrations.

## Architecture

```
Windows Service (DynamicApiIntegrationService.exe)
│
├── Service Layer
│   └── DynamicApiIntegrationService.cs    — Windows Service lifecycle
│   └── Program.cs                         — Entry point (Service / Console mode)
│
├── Business Layer
│   ├── ApiProcessor.cs                    — Orchestrates API processing
│   ├── TokenManager.cs                    — OAuth/Bearer token lifecycle
│   └── RequestBuilder.cs                  — Dynamic JSON request construction
│
├── Data Access Layer
│   ├── SqlHelper.cs                       — ADO.NET wrapper (async)
│   └── ApiRepository.cs                   — All DB operations via SPs
│
├── Integration Layer
│   ├── HttpClientManager.cs               — HTTP client with retry logic
│   └── RetryHandler.cs                    — Exponential backoff retry
│
├── Logging
│   └── Logger.cs                          — File-based logging
│
└── Models
    ├── ApiConfiguration.cs                — API config + auth config models
    ├── ApiResponse.cs                     — Response model
    ├── TokenResponse.cs                   — Token model
    ├── ApiRequestLog.cs                   — Request log model
    └── ApiResponseLog.cs                  — Response log model
```

## Database Setup

1. Create a database named `DynamicApiIntegrationDb` (or your preferred name).
2. Execute `Database\01_Schema.sql` to create all tables.
3. Execute `Database\02_StoredProcedures.sql` to create all stored procedures.
4. (Optional) Execute `Database\03_SeedData.sql` for sample data.

Update `App.config` with your SQL Server connection string.

## Configuration

| AppSetting              | Description                                    | Default                          |
|-------------------------|------------------------------------------------|----------------------------------|
| LogLevel                | DEBUG, INFO, WARN, ERROR                       | INFO                             |
| LogFilePath             | Directory for log files                        | C:\ProgramData\...\Logs          |
| PollingIntervalSeconds  | Global processing interval                     | 60                               |
| RunAsConsole            | Run as console app for debugging (set to true) | true                             |

## Running & Debugging

**Console Mode** (default — for development/debugging):
```powershell
# Set RunAsConsole = true in App.config, then:
dotnet run
# Or run the built exe directly
```

**Windows Service Mode**:
```powershell
# 1. Set RunAsConsole = false in App.config
# 2. Build in Release mode
# 3. Run as Administrator:
powershell -ExecutionPolicy Bypass -File Installer\InstallService.ps1

# Uninstall:
powershell -ExecutionPolicy Bypass -File Installer\InstallService.ps1 -Uninstall
```

Or manually:
```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\InstallUtil.exe DynamicApiIntegrationService.exe
```

**Service Control**:
```powershell
Get-Service -Name DynamicApiIntegrationService
Stop-Service -Name DynamicApiIntegrationService
Start-Service -Name DynamicApiIntegrationService
```

## Database-Driven Configuration

Add a new API integration by inserting a row into `API_Master`:

```sql
INSERT INTO API_Master (
    API_Name, API_URL, HTTP_Method, Authentication_Type,
    Request_Body, Header_Details, StoredProcedure_Name,
    Polling_Interval_Sec, Retry_Count, Retry_Delay_Ms, Timeout_Sec, Is_Active
) VALUES (
    'My New API',
    'https://api.example.com/v1/endpoint',
    'POST',
    'Bearer',
    '{"key":"{Placeholder}"}',
    '{"Accept":"application/json"}',
    'usp_GenerateMyData',
    60, 3, 1000, 30, 1
);
```

### Request Body Placeholders

Use `{PlaceholderName}` in the `Request_Body` template. The service replaces them with values from the JSON returned by your stored procedure.

### Token Authentication

For Bearer/OAuth2 APIs, add an authentication config row in `API_Authentication`. The service automatically:
1. Calls the auth endpoint to obtain a token
2. Caches the token in `API_Token_Cache`
3. Refreshes the token when expired
4. Attaches the Bearer token to all API requests

## Adding a Custom Stored Procedure

Create a stored procedure that returns a result set with `Parameter_Json`:

```sql
CREATE PROCEDURE usp_GenerateMyData
    @API_Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT @API_Id AS [API_Id],
           (SELECT 'value1' AS [Placeholder]
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) AS [Parameter_Json];
END
```

## Monitoring

- **Request Logs**: `API_Request_Log` — every outgoing request
- **Response Logs**: `API_Response_Log` — every API response
- **Error Logs**: `API_Error_Log` — exceptions and failures
- **File Logs**: `C:\ProgramData\DynamicApiIntegrationService\Logs\ServiceLog_YYYYMMDD.log`

## Key Design Decisions

- **Async/Await everywhere** — non-blocking I/O for all HTTP and DB calls
- **Stored Procedures** — all DB access is through SPs for security and maintainability
- **Generic Token Manager** — supports any OAuth2/auth flow via configurable field paths
- **Built-in Retry** — configurable retry count and delay with linear backoff
- **Thread Safety** — SemaphoreSlim for token acquisition, no concurrent token refresh
- **Graceful Shutdown** — CancellationToken for clean service stop
- **Dual Mode** — runs as console app during development, Windows Service in production

## Project Structure

```
DynamicApiIntegrationService/
├── Business/             # Business logic
├── DataAccess/           # ADO.NET database layer
├── Database/             # SQL scripts (tables, SPs, seed data)
├── Installer/            # PowerShell deployment script
├── Integration/          # HTTP client + retry logic
├── Logging/              # File logger
├── Models/               # Data models
├── App.config            # Application configuration
├── DynamicApiIntegrationService.csproj
└── Program.cs            # Entry point
```
