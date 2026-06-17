-- ======================================================================
-- MoveInSync API Configuration
-- ======================================================================
-- Inserts the MoveInSync API and its OAuth2 client_credentials auth
-- config into API_Master (all columns in a single table).
--
-- The service will:
--   1. Request a token from https://api.moveinsync.in/auth/token
--      using Basic auth (username: tpuat, password: dd7bMV0ybRvjfgwO)
--   2. Use the returned bearer token for subsequent API calls
-- ======================================================================

-- ======================================================================
-- API Master record (includes auth columns)
--    Replace API_URL with the actual endpoint you want to call after
--    obtaining the token.
-- ======================================================================
INSERT INTO [dbo].[API_Master]
    ([API_Name], [API_URL], [HTTP_Method], [Authentication_Type],
     [Request_Body], [Header_Details], [StoredProcedure_Name],

     -- Auth endpoint configuration (stored directly in API_Master)
     [Auth_URL], [Auth_HTTP_Method],
     [Username], [Password],
     [Auth_GrantType], [Auth_RequestBody],
     [Token_Field_Path], [Expiry_Field_Path],

     [Polling_Interval_Sec], [Retry_Count], [Retry_Delay_Ms], [Timeout_Sec],
     [Is_Active])
VALUES
    ('MoveInSync API',
     'https://api.moveinsync.in/YOUR_ENDPOINT_HERE',  -- <-- Replace with actual API endpoint
     'POST',                                            -- <-- Change to GET/PUT/PATCH as needed
     'Bearer',                                          -- Token will be sent as Bearer in API calls
     '{}',                                              -- <-- Replace with actual request body template
     '{"Accept": "application/json", "Content-Type": "application/json"}',
     NULL,

     -- Auth config: OAuth2 client_credentials with Basic auth
     'https://api.moveinsync.in/auth/token',
     'POST',
     'tpuat',                                           -- Basic auth username for token endpoint
     'dd7bMV0ybRvjfgwO',                                -- Basic auth password for token endpoint
     'client_credentials',
     'grant_type={GrantType}',                          -- application/x-www-form-urlencoded body
     'access_token',                                    -- JSON path to token in response
     'expires_in',                                      -- JSON path to expiry in response

     60, 3, 1000, 30, 1);

PRINT 'MoveInSync API configuration inserted.';
PRINT '  IMPORTANT: Update API_URL in API_Master to the actual MoveInSync endpoint.';
GO
