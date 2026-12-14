namespace SageUserApi.Globals
{
    public class ApplicationConstants
    {
        public static class Api
        {
            /// <summary>Route prefix for all User Panel API controllers.</summary>
            public const string RoutePrefix = "api/user";
        }

        public static class Auth
        {
            /// <summary>Different from the Admin API's cookie so both panels can be signed in side by side.</summary>
            public const string RefreshCookieName = "sage_user_rt";
            public const string RefreshCookiePath = "/api/user/auth";
            public const string RateLimitPolicy = "auth";
            public const string InvalidCredentials = "Invalid username or password.";
            public const string AccountLocked = "Too many failed attempts. The account is temporarily locked; try again later.";
            public const string InvalidRefreshToken = "Invalid or expired session. Please sign in again.";
            public const string CurrentPasswordIncorrect = "Current password is incorrect.";
            public const string NewPasswordSameAsCurrent = "New password must be different from the current password.";
            public const string PasswordChanged = "Password changed. Please sign in again.";
            public const string LoggedOut = "Logged out.";
            public const string RateLimited = "Too many requests. Please try again later.";
            public const string PasswordMismatch = "Password and confirm password do not match";
            public const string ForgotPasswordGeneric = "If the email belongs to an active account, a reset link has been sent.";
            public const string InvalidResetToken = "This reset link is invalid or has expired. Ask for a new one.";
            public const string PasswordResetDone = "Password reset. Please sign in.";
            public const string PasswordManagedByCompanyApi = "Passwords are managed in i2k2: change or reset your password there.";
            public const string CompanyApiUnavailable = "The i2k2 sign-in service is not answering. Please try again in a few minutes.";
            public const string CompanyApiNotSetUp = "Sign-in through i2k2 is not set up on the server (CompanyApi settings).";
        }

        /// <summary>AuthSettings:LoginSource: where the sales user's password is checked.</summary>
        public static class LoginSources
        {
            /// <summary>Sage's own database (dbo.SalesUsers password hash). Used when LoginSource is missing.</summary>
            public const string Database = "Database";
            /// <summary>The i2k2 company API login (AuthenticationUserLogin.php); the person still needs an active Sage sales user.
            /// The value in appsettings.json.</summary>
            public const string CompanyApi = "CompanyApi";
        }

        public static class Messages
        {
            public const string CustomerNameRequired = "Company name is required.";
            public const string CustomerNameTooLong = "Company name must be 255 characters or fewer.";
            public const string ContactPersonTooLong = "Contact name must be 50 characters or fewer.";
            public const string ContactDesignationTooLong = "Designation must be 100 characters or fewer.";
            public const string InvalidEmail = "Enter a valid email address.";
            public const string InvalidPhone = "Enter a 10-digit phone number (digits only, +91 optional).";
            public const string InvalidGstin = "Enter a valid 15-character GSTIN (e.g. 27AAPFU0939F1ZV).";
            public const string AddressTooLong = "Address must be 500 characters or fewer.";
            public const string PlaceTooLong = "City, state and country must be 100 characters or fewer.";
            public const string ChooseState = "Choose the state from the list.";
            public const string ChooseCity = "Choose the city from the list of {0}. A missing city is added by an admin (Admin Panel > Settings > States and cities).";
            public const string CustomerCreated = "Company added.";
            public const string CustomerCreatedInI2k2 = "Company added in i2k2 and Sage.";
            public const string I2k2SignInNeeded = "Your i2k2 sign-in has ended (it is kept until the API restarts or it expires). Sign out and sign in again.";
            public const string I2k2ChooseFromList = "Choose the {0} from the i2k2 list.";
            public const string I2k2Unavailable = "i2k2 is not answering: {0}";
            public const string I2k2Refused = "i2k2 did not add the company: {0}";
            public const string I2k2SearchOff = "Companies are searched in i2k2 only when signing in through i2k2.";
            public const string I2k2CompanyNotFound = "i2k2 has no such company.";
            public const string I2k2CompanyNoName = "i2k2 sent this company without a name.";
            public const string I2k2SavedOnlyThere = "The company was added in i2k2 (company id {0}) but could not be saved in Sage: {1} Ask an admin to add it in Sage with that i2k2 company id.";
            public const string CustomerNotFound = "Company not found.";

            public const string CustomerRequired = "Choose a company.";
            public const string PlanRequired = "Choose a plan.";
            public const string StartDateRequired = "Start date is required.";
            public const string StartDateTooFarAhead = "The start date cannot be more than a year ahead.";
            public const string AmountDecimals = "Amounts can have at most 2 decimal places.";
            public const string NotesTooLong = "Notes must be 1000 characters or fewer.";
            public const string SaleCreated = "Sale recorded.";
            public const string SaleNotFound = "Sale not found.";
            public const string CancelReasonRequired = "Enter a reason for cancelling (up to 500 characters).";
            public const string SaleCancelled = "Sale cancelled.";
            public const string ManagersOnly = "Only sales managers can see team sales.";
            public const string ManagersOnlyCancel = "Only your manager can cancel a sale. Use Request cancellation, or ask your manager.";
            public const string ManagersOnlyTeam = "Only sales managers can manage a team.";
            public const string RequestNotAllowed = "Your manager has not allowed you to request cancellations.";
            public const string ReasonRequired = "Enter a reason (up to 500 characters).";
            public const string NoteTooLong = "The note must be 500 characters or fewer.";
            public const string CancelRequested = "Cancellation requested. Your manager will approve or reject it.";
            public const string RequestApproved = "Request approved: the sale is cancelled.";
            public const string RequestRejected = "Request rejected: the sale stays active.";
            public const string PermissionSaved = "Saved.";
        }

        public static class ConfigSettingNames
        {
            public const string DatabaseSettings = "DatabaseSettings";
            public const string CorsAllowedOrigins = "Cors:AllowedOrigins";
            public const string AuthSettings = "AuthSettings";
            public const string RateLimitAuthPermit = "RateLimiting:AuthPermitPerMinute";
            public const string OrderFormPdf = "OrderFormPdf";
        }

        public static class SeriLog
        {
            public const string ConfigSectionName = "Serilog";
            public const string FilePath = "FilePath";
            public const string FileName = "FileName";
            public const string MinimumLevel = "MinimumLevel";
        }
    }

    public class ApplicationDatabaseConstants
    {
        /// <summary>Stored procedures (sage-admin/backend/database/StoredProcedures). Never build a name from input.</summary>
        public static class StoredProcedures
        {
            public const string SalesUserRecordLogin = "dbo.usp_SalesUser_RecordLogin";
            public const string SalesUserChangeOwnPassword = "dbo.usp_SalesUser_ChangeOwnPassword";
            public const string SalesUserPasswordResetTokenCreate = "dbo.usp_SalesUserPasswordResetToken_Create";
            public const string SalesUserResetPasswordWithToken = "dbo.usp_SalesUser_ResetPasswordWithToken";
            public const string SalesUserRefreshTokenRotate = "dbo.usp_SalesUserRefreshToken_Rotate";
            public const string CustomerCreate = "dbo.usp_Customer_Create";
            public const string StateGetAll = "dbo.usp_State_GetAll";
            public const string CityGetByState = "dbo.usp_City_GetByState";
            public const string PlaceCheck = "dbo.usp_Place_Check";
            public const string LeadProductForSale = "dbo.usp_LeadProduct_ForSale";
            public const string SettingGetValue = "dbo.usp_Setting_GetValue";
            public const string CustomerSaveI2k2Details = "dbo.usp_Customer_SaveI2k2Details";
            public const string SalesUserSyncI2k2 = "dbo.usp_SalesUser_SyncI2k2";
            public const string MasterValueEnsureI2k2 = "dbo.usp_MasterValue_EnsureI2k2";
            public const string CustomerUpdateDetails = "dbo.usp_Customer_UpdateDetails";
            public const string CustomerGetPaged = "dbo.usp_Customer_GetPaged";
            public const string SaleCreate = "dbo.usp_Sale_Create";
            public const string SaleOrderCreate = "dbo.usp_SaleOrder_Create";
            public const string SaleOrderUpdate = "dbo.usp_SaleOrder_Update";
            public const string SaleOrderSetTracking = "dbo.usp_SaleOrder_SetTracking";
            public const string QuotationSetStatus = "dbo.usp_Quotation_SetStatus";
            public const string QuotationCommentAdd = "dbo.usp_QuotationComment_Add";
            public const string QuotationUpdateGetPaged = "dbo.usp_QuotationUpdate_GetPaged";
            public const string LeadGetPaged = "dbo.usp_Lead_GetPaged";
            public const string LeadSummary = "dbo.usp_Lead_Summary";
            public const string SaleCancelRequestGetPaged = "dbo.usp_SaleCancelRequest_GetPaged";
            public const string LeadSave = "dbo.usp_Lead_Save";
            public const string LeadDelete = "dbo.usp_Lead_Delete";
            public const string LeadCommentAdd = "dbo.usp_LeadComment_Add";
            public const string LeadCommentGetPaged = "dbo.usp_LeadComment_GetPaged";
            public const string LeadUpdateGetPaged = "dbo.usp_LeadUpdate_GetPaged";
            public const string SaleCancel = "dbo.usp_Sale_Cancel";
            public const string SaleGetPaged = "dbo.usp_Sale_GetPaged";
            public const string SaleCancelRequestCreate = "dbo.usp_SaleCancelRequest_Create";
            public const string SalesUserCreate = "dbo.usp_SalesUser_Create";
            public const string SalesUserSetStatus = "dbo.usp_SalesUser_SetStatus";
            public const string SaleCancelRequestDecide = "dbo.usp_SaleCancelRequest_Decide";
            public const string SalesUserSetCancelPermission = "dbo.usp_SalesUser_SetCancelPermission";
        }

        public static class SaleStatus
        {
            public const string Active = "Active";
            public const string Cancelled = "Cancelled";
        }

        public static class SaleScope
        {
            public const string Mine = "mine";
            public const string Team = "team";
        }

        public static class Status
        {
            public const string Active = "Active";
        }

        public static class SalesRoles
        {
            public const string SalesPerson = "SalesPerson";
            public const string SalesManager = "SalesManager";
        }
    }
}
