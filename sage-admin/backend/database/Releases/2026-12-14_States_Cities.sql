-- =====================================================================================================
-- Sage release 2026-12-14: States and cities (Admin Panel > Settings > States and cities).
--   DDL 059   dbo.States and dbo.Cities.
--   Seed 024  the 36 states / union territories, their main cities, and the cities companies already use.
--   Procs     usp_State_GetAll, usp_State_Save, usp_City_GetByState, usp_City_GetPaged, usp_City_Save, usp_Place_Check.
-- With the User Panel signing in from Sage's own database, Add company and the lead pages pick State and City from these
-- lists, and the User API accepts only them for a new company (or a changed state / city).
-- Run on the server's database (BACK IT UP FIRST), then deploy both APIs and both panels.
-- Safe to run twice: recorded in dbo.SchemaVersions; the seed adds only missing values.
-- =====================================================================================================
SET XACT_ABORT ON;
GO
-- ---- DDL/059_Create_States_Cities.sql ----
-- 059: India's states / union territories and their cities (Admin Panel > Settings > States and cities).
--   The User Panel's Add company and lead pages pick State and City from these lists when it signs in from Sage's own
--   database (AuthSettings:LoginSource = Database); with i2k2 sign-in the lists come from i2k2 instead.
--   A company or lead keeps the names (Customers.State / City, Leads.ClientState / ClientCity), so renaming or turning
--   off a value never changes saved records. Values are turned off, never deleted. Starting values: SeedData/024.
IF OBJECT_ID(N'dbo.States', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.States
    (
        Id            INT            IDENTITY(1, 1) NOT NULL CONSTRAINT PK_States PRIMARY KEY,
        Name          NVARCHAR(100)  NOT NULL,
        SortOrder     INT            NOT NULL CONSTRAINT DF_States_SortOrder DEFAULT (0),
        IsActive      BIT            NOT NULL CONSTRAINT DF_States_IsActive DEFAULT (1),
        CreatedAtUtc  DATETIME2(3)   NOT NULL CONSTRAINT DF_States_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc  DATETIME2(3)   NULL,
        UpdatedBy     BIGINT         NULL,
        CONSTRAINT UQ_States_Name UNIQUE (Name)
    );
END
GO

IF OBJECT_ID(N'dbo.Cities', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Cities
    (
        Id            INT            IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Cities PRIMARY KEY,
        StateId       INT            NOT NULL CONSTRAINT FK_Cities_State FOREIGN KEY REFERENCES dbo.States (Id),
        Name          NVARCHAR(100)  NOT NULL,
        IsActive      BIT            NOT NULL CONSTRAINT DF_Cities_IsActive DEFAULT (1),
        CreatedAtUtc  DATETIME2(3)   NOT NULL CONSTRAINT DF_Cities_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc  DATETIME2(3)   NULL,
        UpdatedBy     BIGINT         NULL,
        CONSTRAINT UQ_Cities_State_Name UNIQUE (StateId, Name)
    );
    CREATE INDEX IX_Cities_Name ON dbo.Cities (Name) INCLUDE (StateId, IsActive);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'DDL/059_Create_States_Cities.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'DDL/059_Create_States_Cities.sql', '158385e0d44ff69f586a64fef43a050576a6d5312063427831a308d95fc5bb3d');
GO

-- ---- StoredProcedures/usp_State_GetAll.sql ----
-- States and union territories (DDL 059). Admin Panel > Settings > States and cities (@ActiveOnly = 0: every state, with
-- how many cities it has and how many companies use it) and the User Panel's State drop-down (@ActiveOnly = 1).
CREATE OR ALTER PROCEDURE dbo.usp_State_GetAll
    @ActiveOnly  BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT s.Id, s.Name, s.SortOrder, s.IsActive, s.UpdatedAtUtc,
           (SELECT COUNT(*) FROM dbo.Cities c WHERE c.StateId = s.Id) AS CityCount,
           (SELECT COUNT(*) FROM dbo.Cities c WHERE c.StateId = s.Id AND c.IsActive = 1) AS ActiveCityCount,
           (SELECT COUNT(*) FROM dbo.Customers cu WHERE cu.State = s.Name) AS UsedBy
    FROM dbo.States s
    WHERE @ActiveOnly = 0 OR s.IsActive = 1
    ORDER BY s.SortOrder, s.Name;
END
GO

-- ---- StoredProcedures/usp_State_Save.sql ----
-- Admin Panel > Settings > States and cities: adds (@Id NULL) or changes one state / union territory (DDL 059).
-- A state is turned off rather than deleted: companies keep its name, and its cities are no longer offered.
-- Raises 50404 (not found), 50409 (same name already in the list) or 50400. Returns the state's Id.
CREATE OR ALTER PROCEDURE dbo.usp_State_Save
    @Id           INT            = NULL,
    @Name         NVARCHAR(100),
    @SortOrder    INT            = 0,
    @IsActive     BIT            = 1,
    @ActorUserId  BIGINT         = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Name = NULLIF(LTRIM(RTRIM(@Name)), N'');
    IF @Name IS NULL
        THROW 50400, 'Name is required', 1;

    BEGIN TRAN;

    IF @Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.States WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id)
        THROW 50404, 'State not found', 1;
    IF EXISTS (SELECT 1 FROM dbo.States WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND (@Id IS NULL OR Id <> @Id))
        THROW 50409, 'A state with this name already exists', 1;

    IF @Id IS NULL
    BEGIN
        INSERT dbo.States (Name, SortOrder, IsActive, UpdatedBy) VALUES (@Name, @SortOrder, @IsActive, @ActorUserId);
        SET @Id = SCOPE_IDENTITY();
    END
    ELSE
        UPDATE dbo.States SET Name = @Name, SortOrder = @SortOrder, IsActive = @IsActive,
            UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId
        WHERE Id = @Id;

    COMMIT;

    SELECT CAST(@Id AS BIGINT);
END
GO

-- ---- StoredProcedures/usp_City_GetByState.sql ----
-- The User Panel's City drop-down: the active cities of one active state (DDL 059), by name.
CREATE OR ALTER PROCEDURE dbo.usp_City_GetByState
    @StateId  INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT c.Id, c.Name
    FROM dbo.Cities c
    JOIN dbo.States s ON s.Id = c.StateId
    WHERE c.StateId = @StateId AND c.IsActive = 1 AND s.IsActive = 1
    ORDER BY c.Name;
END
GO

-- ---- StoredProcedures/usp_City_GetPaged.sql ----
-- Admin Panel > Settings > States and cities: one page of cities (DDL 059), by state then name. Filters: one state,
-- a name search (@Search is a LIKE pattern, already escaped), Active / Inactive. Paging happens here, never in the browser.
-- UsedBy = companies whose saved state and city are this one's names. @Id: just that city (the API reads a saved one back).
CREATE OR ALTER PROCEDURE dbo.usp_City_GetPaged
    @Id          INT            = NULL,
    @StateId     INT            = NULL,
    @Search      NVARCHAR(210)  = NULL,
    @Status      VARCHAR(10)    = NULL,
    @Offset      INT            = 0,
    @PageSize    INT            = 20,
    @TotalCount  INT            OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT @TotalCount = COUNT(*)
    FROM dbo.Cities c
    WHERE (@Id IS NULL OR c.Id = @Id)
      AND (@StateId IS NULL OR c.StateId = @StateId)
      AND (@Search IS NULL OR c.Name LIKE @Search ESCAPE '\')
      AND (@Status IS NULL OR c.IsActive = CASE WHEN @Status = 'Active' THEN 1 ELSE 0 END)
    OPTION (RECOMPILE);

    SELECT c.Id, c.StateId, s.Name AS StateName, s.IsActive AS StateIsActive, c.Name, c.IsActive, c.UpdatedAtUtc,
           (SELECT COUNT(*) FROM dbo.Customers cu WHERE cu.State = s.Name AND cu.City = c.Name) AS UsedBy
    FROM dbo.Cities c
    JOIN dbo.States s ON s.Id = c.StateId
    WHERE (@Id IS NULL OR c.Id = @Id)
      AND (@StateId IS NULL OR c.StateId = @StateId)
      AND (@Search IS NULL OR c.Name LIKE @Search ESCAPE '\')
      AND (@Status IS NULL OR c.IsActive = CASE WHEN @Status = 'Active' THEN 1 ELSE 0 END)
    ORDER BY s.Name, c.Name, c.Id
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);
END
GO

-- ---- StoredProcedures/usp_City_Save.sql ----
-- Admin Panel > Settings > States and cities: adds (@Id NULL) or changes one city (DDL 059). The state must be active,
-- or the one the city already has. A city is turned off rather than deleted: companies keep its name.
-- Raises 50404 (not found), 50409 (the state already has a city with this name) or 50400. Returns the city's Id.
CREATE OR ALTER PROCEDURE dbo.usp_City_Save
    @Id           INT            = NULL,
    @StateId      INT,
    @Name         NVARCHAR(100),
    @IsActive     BIT            = 1,
    @ActorUserId  BIGINT         = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Name = NULLIF(LTRIM(RTRIM(@Name)), N'');
    IF @Name IS NULL
        THROW 50400, 'Name is required', 1;

    BEGIN TRAN;

    IF @Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Cities WITH (UPDLOCK, HOLDLOCK) WHERE Id = @Id)
        THROW 50404, 'City not found', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.States s WHERE s.Id = @StateId
            AND (s.IsActive = 1 OR EXISTS (SELECT 1 FROM dbo.Cities c WHERE c.Id = @Id AND c.StateId = @StateId)))
        THROW 50400, 'Choose an active state', 1;
    IF EXISTS (SELECT 1 FROM dbo.Cities WITH (UPDLOCK, HOLDLOCK) WHERE StateId = @StateId AND Name = @Name AND (@Id IS NULL OR Id <> @Id))
        THROW 50409, 'This state already has a city with this name', 1;

    IF @Id IS NULL
    BEGIN
        INSERT dbo.Cities (StateId, Name, IsActive, UpdatedBy) VALUES (@StateId, @Name, @IsActive, @ActorUserId);
        SET @Id = SCOPE_IDENTITY();
    END
    ELSE
        UPDATE dbo.Cities SET StateId = @StateId, Name = @Name, IsActive = @IsActive,
            UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @ActorUserId
        WHERE Id = @Id;

    COMMIT;

    SELECT CAST(@Id AS BIGINT);
END
GO

-- ---- StoredProcedures/usp_Place_Check.sql ----
-- User Panel > Add company (sign-in from Sage's own database): is this state / city pair in the lists (DDL 059)?
-- Names are compared without case. Returns one row: StateName and CityName as the lists spell them (NULL = not an
-- active value; the city must be an active city of that state).
CREATE OR ALTER PROCEDURE dbo.usp_Place_Check
    @State  NVARCHAR(100),
    @City   NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @stateId INT, @stateName NVARCHAR(100), @cityName NVARCHAR(100);

    SELECT TOP (1) @stateId = s.Id, @stateName = s.Name
    FROM dbo.States s
    WHERE s.IsActive = 1 AND s.Name = LTRIM(RTRIM(@State));

    IF @stateId IS NOT NULL
        SELECT TOP (1) @cityName = c.Name
        FROM dbo.Cities c
        WHERE c.StateId = @stateId AND c.IsActive = 1 AND c.Name = LTRIM(RTRIM(@City));

    SELECT @stateName AS StateName, @cityName AS CityName;
END
GO

-- ---- SeedData/024_Seed_States_Cities.sql ----
-- The 28 states and 8 union territories of India, the main cities of each (DDL 059), and the cities companies already
-- use (dbo.Customers, where the state is one of these names). Only missing values are added, so values an admin added,
-- renamed or turned off later are kept. More cities: Admin Panel > Settings > States and cities.
SET NOCOUNT ON;

INSERT dbo.States (Name, SortOrder)
SELECT s.Name, 0
FROM (VALUES
    (N'Andaman and Nicobar Islands'), (N'Andhra Pradesh'), (N'Arunachal Pradesh'), (N'Assam'), (N'Bihar'), (N'Chandigarh'),
    (N'Chhattisgarh'), (N'Dadra and Nagar Haveli and Daman and Diu'), (N'Delhi'), (N'Goa'), (N'Gujarat'), (N'Haryana'),
    (N'Himachal Pradesh'), (N'Jammu and Kashmir'), (N'Jharkhand'), (N'Karnataka'), (N'Kerala'), (N'Ladakh'), (N'Lakshadweep'),
    (N'Madhya Pradesh'), (N'Maharashtra'), (N'Manipur'), (N'Meghalaya'), (N'Mizoram'), (N'Nagaland'), (N'Odisha'),
    (N'Puducherry'), (N'Punjab'), (N'Rajasthan'), (N'Sikkim'), (N'Tamil Nadu'), (N'Telangana'), (N'Tripura'),
    (N'Uttar Pradesh'), (N'Uttarakhand'), (N'West Bengal')
) AS s (Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.States x WHERE x.Name = s.Name);

INSERT dbo.Cities (StateId, Name)
SELECT st.Id, c.City
FROM (VALUES
    (N'Andaman and Nicobar Islands', N'Port Blair'),
    (N'Andhra Pradesh', N'Visakhapatnam'), (N'Andhra Pradesh', N'Vijayawada'), (N'Andhra Pradesh', N'Guntur'), (N'Andhra Pradesh', N'Nellore'),
    (N'Andhra Pradesh', N'Kurnool'), (N'Andhra Pradesh', N'Tirupati'), (N'Andhra Pradesh', N'Kakinada'), (N'Andhra Pradesh', N'Rajahmundry'),
    (N'Andhra Pradesh', N'Kadapa'), (N'Andhra Pradesh', N'Anantapur'), (N'Andhra Pradesh', N'Amaravati'),
    (N'Arunachal Pradesh', N'Itanagar'), (N'Arunachal Pradesh', N'Naharlagun'), (N'Arunachal Pradesh', N'Pasighat'), (N'Arunachal Pradesh', N'Tawang'),
    (N'Assam', N'Guwahati'), (N'Assam', N'Dispur'), (N'Assam', N'Dibrugarh'), (N'Assam', N'Silchar'), (N'Assam', N'Jorhat'),
    (N'Assam', N'Tezpur'), (N'Assam', N'Nagaon'),
    (N'Bihar', N'Patna'), (N'Bihar', N'Gaya'), (N'Bihar', N'Bhagalpur'), (N'Bihar', N'Muzaffarpur'), (N'Bihar', N'Darbhanga'),
    (N'Bihar', N'Purnia'), (N'Bihar', N'Begusarai'), (N'Bihar', N'Arrah'),
    (N'Chandigarh', N'Chandigarh'),
    (N'Chhattisgarh', N'Raipur'), (N'Chhattisgarh', N'Bhilai'), (N'Chhattisgarh', N'Bilaspur'), (N'Chhattisgarh', N'Korba'),
    (N'Chhattisgarh', N'Durg'), (N'Chhattisgarh', N'Rajnandgaon'),
    (N'Dadra and Nagar Haveli and Daman and Diu', N'Silvassa'), (N'Dadra and Nagar Haveli and Daman and Diu', N'Daman'),
    (N'Dadra and Nagar Haveli and Daman and Diu', N'Diu'),
    (N'Delhi', N'New Delhi'), (N'Delhi', N'Delhi'),
    (N'Goa', N'Panaji'), (N'Goa', N'Margao'), (N'Goa', N'Vasco da Gama'), (N'Goa', N'Mapusa'), (N'Goa', N'Ponda'),
    (N'Gujarat', N'Ahmedabad'), (N'Gujarat', N'Surat'), (N'Gujarat', N'Vadodara'), (N'Gujarat', N'Rajkot'), (N'Gujarat', N'Gandhinagar'),
    (N'Gujarat', N'Bhavnagar'), (N'Gujarat', N'Jamnagar'), (N'Gujarat', N'Junagadh'), (N'Gujarat', N'Anand'), (N'Gujarat', N'Vapi'),
    (N'Gujarat', N'Bharuch'), (N'Gujarat', N'Gandhidham'),
    (N'Haryana', N'Gurugram'), (N'Haryana', N'Faridabad'), (N'Haryana', N'Panipat'), (N'Haryana', N'Ambala'), (N'Haryana', N'Karnal'),
    (N'Haryana', N'Hisar'), (N'Haryana', N'Rohtak'), (N'Haryana', N'Sonipat'), (N'Haryana', N'Panchkula'), (N'Haryana', N'Yamunanagar'),
    (N'Haryana', N'Bahadurgarh'), (N'Haryana', N'Rewari'),
    (N'Himachal Pradesh', N'Shimla'), (N'Himachal Pradesh', N'Dharamshala'), (N'Himachal Pradesh', N'Solan'), (N'Himachal Pradesh', N'Mandi'),
    (N'Himachal Pradesh', N'Baddi'), (N'Himachal Pradesh', N'Kullu'), (N'Himachal Pradesh', N'Manali'),
    (N'Jammu and Kashmir', N'Srinagar'), (N'Jammu and Kashmir', N'Jammu'), (N'Jammu and Kashmir', N'Anantnag'), (N'Jammu and Kashmir', N'Baramulla'),
    (N'Jammu and Kashmir', N'Kathua'),
    (N'Jharkhand', N'Ranchi'), (N'Jharkhand', N'Jamshedpur'), (N'Jharkhand', N'Dhanbad'), (N'Jharkhand', N'Bokaro Steel City'),
    (N'Jharkhand', N'Hazaribagh'), (N'Jharkhand', N'Deoghar'),
    (N'Karnataka', N'Bengaluru'), (N'Karnataka', N'Mysuru'), (N'Karnataka', N'Mangaluru'), (N'Karnataka', N'Hubballi'), (N'Karnataka', N'Dharwad'),
    (N'Karnataka', N'Belagavi'), (N'Karnataka', N'Kalaburagi'), (N'Karnataka', N'Ballari'), (N'Karnataka', N'Davanagere'), (N'Karnataka', N'Shivamogga'),
    (N'Karnataka', N'Tumakuru'), (N'Karnataka', N'Udupi'),
    (N'Kerala', N'Thiruvananthapuram'), (N'Kerala', N'Kochi'), (N'Kerala', N'Kozhikode'), (N'Kerala', N'Thrissur'), (N'Kerala', N'Kollam'),
    (N'Kerala', N'Kannur'), (N'Kerala', N'Palakkad'), (N'Kerala', N'Alappuzha'), (N'Kerala', N'Kottayam'), (N'Kerala', N'Malappuram'),
    (N'Ladakh', N'Leh'), (N'Ladakh', N'Kargil'),
    (N'Lakshadweep', N'Kavaratti'),
    (N'Madhya Pradesh', N'Bhopal'), (N'Madhya Pradesh', N'Indore'), (N'Madhya Pradesh', N'Jabalpur'), (N'Madhya Pradesh', N'Gwalior'),
    (N'Madhya Pradesh', N'Ujjain'), (N'Madhya Pradesh', N'Sagar'), (N'Madhya Pradesh', N'Rewa'), (N'Madhya Pradesh', N'Satna'),
    (N'Madhya Pradesh', N'Ratlam'), (N'Madhya Pradesh', N'Dewas'),
    (N'Maharashtra', N'Mumbai'), (N'Maharashtra', N'Pune'), (N'Maharashtra', N'Nagpur'), (N'Maharashtra', N'Thane'), (N'Maharashtra', N'Navi Mumbai'),
    (N'Maharashtra', N'Pimpri-Chinchwad'), (N'Maharashtra', N'Nashik'), (N'Maharashtra', N'Aurangabad'), (N'Maharashtra', N'Solapur'),
    (N'Maharashtra', N'Kolhapur'), (N'Maharashtra', N'Amravati'), (N'Maharashtra', N'Nanded'), (N'Maharashtra', N'Sangli'),
    (N'Maharashtra', N'Jalgaon'), (N'Maharashtra', N'Akola'), (N'Maharashtra', N'Latur'), (N'Maharashtra', N'Ahmednagar'),
    (N'Maharashtra', N'Kalyan'), (N'Maharashtra', N'Vasai-Virar'), (N'Maharashtra', N'Panvel'),
    (N'Manipur', N'Imphal'), (N'Manipur', N'Thoubal'), (N'Manipur', N'Churachandpur'),
    (N'Meghalaya', N'Shillong'), (N'Meghalaya', N'Tura'), (N'Meghalaya', N'Jowai'),
    (N'Mizoram', N'Aizawl'), (N'Mizoram', N'Lunglei'),
    (N'Nagaland', N'Kohima'), (N'Nagaland', N'Dimapur'), (N'Nagaland', N'Mokokchung'),
    (N'Odisha', N'Bhubaneswar'), (N'Odisha', N'Cuttack'), (N'Odisha', N'Rourkela'), (N'Odisha', N'Berhampur'), (N'Odisha', N'Sambalpur'),
    (N'Odisha', N'Puri'), (N'Odisha', N'Balasore'),
    (N'Puducherry', N'Puducherry'), (N'Puducherry', N'Karaikal'), (N'Puducherry', N'Mahe'), (N'Puducherry', N'Yanam'),
    (N'Punjab', N'Ludhiana'), (N'Punjab', N'Amritsar'), (N'Punjab', N'Jalandhar'), (N'Punjab', N'Patiala'), (N'Punjab', N'Bathinda'),
    (N'Punjab', N'Mohali'), (N'Punjab', N'Hoshiarpur'), (N'Punjab', N'Pathankot'), (N'Punjab', N'Moga'),
    (N'Rajasthan', N'Jaipur'), (N'Rajasthan', N'Jodhpur'), (N'Rajasthan', N'Udaipur'), (N'Rajasthan', N'Kota'), (N'Rajasthan', N'Ajmer'),
    (N'Rajasthan', N'Bikaner'), (N'Rajasthan', N'Bhilwara'), (N'Rajasthan', N'Alwar'), (N'Rajasthan', N'Sikar'), (N'Rajasthan', N'Bharatpur'),
    (N'Rajasthan', N'Bhiwadi'), (N'Rajasthan', N'Neemrana'),
    (N'Sikkim', N'Gangtok'), (N'Sikkim', N'Namchi'),
    (N'Tamil Nadu', N'Chennai'), (N'Tamil Nadu', N'Coimbatore'), (N'Tamil Nadu', N'Madurai'), (N'Tamil Nadu', N'Tiruchirappalli'),
    (N'Tamil Nadu', N'Salem'), (N'Tamil Nadu', N'Tirunelveli'), (N'Tamil Nadu', N'Tiruppur'), (N'Tamil Nadu', N'Vellore'),
    (N'Tamil Nadu', N'Erode'), (N'Tamil Nadu', N'Thoothukudi'), (N'Tamil Nadu', N'Hosur'), (N'Tamil Nadu', N'Kanchipuram'),
    (N'Telangana', N'Hyderabad'), (N'Telangana', N'Secunderabad'), (N'Telangana', N'Warangal'), (N'Telangana', N'Karimnagar'),
    (N'Telangana', N'Nizamabad'), (N'Telangana', N'Khammam'),
    (N'Tripura', N'Agartala'), (N'Tripura', N'Dharmanagar'),
    (N'Uttar Pradesh', N'Lucknow'), (N'Uttar Pradesh', N'Noida'), (N'Uttar Pradesh', N'Greater Noida'), (N'Uttar Pradesh', N'Ghaziabad'),
    (N'Uttar Pradesh', N'Kanpur'), (N'Uttar Pradesh', N'Agra'), (N'Uttar Pradesh', N'Varanasi'), (N'Uttar Pradesh', N'Prayagraj'),
    (N'Uttar Pradesh', N'Meerut'), (N'Uttar Pradesh', N'Aligarh'), (N'Uttar Pradesh', N'Bareilly'), (N'Uttar Pradesh', N'Moradabad'),
    (N'Uttar Pradesh', N'Gorakhpur'), (N'Uttar Pradesh', N'Jhansi'), (N'Uttar Pradesh', N'Mathura'), (N'Uttar Pradesh', N'Saharanpur'),
    (N'Uttarakhand', N'Dehradun'), (N'Uttarakhand', N'Haridwar'), (N'Uttarakhand', N'Roorkee'), (N'Uttarakhand', N'Haldwani'),
    (N'Uttarakhand', N'Rudrapur'), (N'Uttarakhand', N'Rishikesh'), (N'Uttarakhand', N'Nainital'),
    (N'West Bengal', N'Kolkata'), (N'West Bengal', N'Howrah'), (N'West Bengal', N'Durgapur'), (N'West Bengal', N'Asansol'),
    (N'West Bengal', N'Siliguri'), (N'West Bengal', N'Kharagpur'), (N'West Bengal', N'Haldia'), (N'West Bengal', N'Bardhaman')
) AS c (StateName, City)
JOIN dbo.States st ON st.Name = c.StateName
WHERE NOT EXISTS (SELECT 1 FROM dbo.Cities x WHERE x.StateId = st.Id AND x.Name = c.City);

-- The cities companies already use, so a company's saved city is in the list when it is edited.
INSERT dbo.Cities (StateId, Name)
SELECT DISTINCT st.Id, LTRIM(RTRIM(cu.City))
FROM dbo.Customers cu
JOIN dbo.States st ON st.Name = LTRIM(RTRIM(cu.State))
WHERE NULLIF(LTRIM(RTRIM(cu.City)), N'') IS NOT NULL
  AND LEN(LTRIM(RTRIM(cu.City))) <= 100
  AND NOT EXISTS (SELECT 1 FROM dbo.Cities x WHERE x.StateId = st.Id AND x.Name = LTRIM(RTRIM(cu.City)));
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = N'SeedData/024_Seed_States_Cities.sql')
    INSERT dbo.SchemaVersions (ScriptName, Checksum) VALUES (N'SeedData/024_Seed_States_Cities.sql', 'c50d4af75aabfc787b641017e2a7de31224c0dbf614f17a3ebca05862a6199e8');
GO

SELECT (SELECT COUNT(*) FROM dbo.States) AS States, (SELECT COUNT(*) FROM dbo.Cities) AS Cities;
PRINT 'Release 2026-12-14_States_Cities applied.';
GO
