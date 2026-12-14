using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using SageAdminApi.AppFunctions.Interfaces;
using SageAdminApi.AppValidations;
using SageAdminApi.Globals;
using SageAdminApi.Models;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.AppFunctions;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.AppValidations;
using SageCommonLib.Globals;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SP = SageAdminApi.Globals.ApplicationDatabaseConstants.StoredProcedures;
using static SageCommonLib.AppFunctions.Sql;

namespace SageAdminApi.AppFunctions
{
    /// <summary>
    /// Product catalog: categories, products and plans (the price list the User Panel sells from).
    /// Writes go through stored procedures (duplicate checks under one lock, active-parent rules).
    /// </summary>
    public class ProductFunctions : IProductFunctions
    {
        // The three catalog tables are read whole (tens of rows) or by Id; the caller adds WHERE / ORDER BY.
        private const string CategoryColumns = " SELECT Id, Code, Name, Description, SortOrder, IsActive FROM dbo.ProductCategories ";
        private const string ProductColumns = " SELECT Id, CategoryId, Code, Name, Description, SortOrder, IsActive, UnitName, LogoPath, SolutionAreaId, DistributorId, "
                                            + " (SELECT m.Name FROM dbo.MasterValues m WHERE m.Id = dbo.Products.SolutionAreaId) AS SolutionAreaName, "
                                            + " (SELECT m.Name FROM dbo.MasterValues m WHERE m.Id = dbo.Products.DistributorId) AS DistributorName, "
                                            + " CAST(CASE WHEN Logo IS NULL AND LogoPath IS NULL THEN 0 ELSE 1 END AS BIT) AS HasLogo, LogoUpdatedAtUtc FROM dbo.Products ";
        internal const string ModuleColumns = " SELECT Id, ProductId, Name, SortOrder, IsActive, LogoPath, "
                                            + " CAST(CASE WHEN Logo IS NULL AND LogoPath IS NULL THEN 0 ELSE 1 END AS BIT) AS HasLogo, LogoUpdatedAtUtc FROM dbo.ProductModules ";
        private const string PlanColumns = " SELECT Id, ProductId, Name, Description, IncludedItemTitle, IncludedItemDescription, IncludedItemQuantity, DurationUnit, DurationCount, Price, Cost, SortOrder, IsActive, IncludedUnits, ExtraUnitPrice, ExtraUnitCost, PriceType, "
                                         + " CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.ProductPlanSeatPrices sp WHERE sp.PlanId = dbo.ProductPlans.Id) THEN 1 ELSE 0 END AS BIT) AS HasSeatPrices "
                                         + " FROM dbo.ProductPlans ";

        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;
        private readonly IAuditFunctions _auditFunctions;

        public ProductFunctions(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions, IAuditFunctions __auditFunctions)
        {
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
            _auditFunctions = __auditFunctions;
        }

        #region Helpers


        private static ProductCategoryDto MapCategory(DataRow _row) => new ProductCategoryDto
        {
            Id = _row.GetLong("Id"),
            Code = _row.GetText("Code"),
            Name = _row.GetText("Name"),
            Description = _row.GetText("Description"),
            SortOrder = _row.GetInt("SortOrder"),
            IsActive = _row.GetBool("IsActive")
        };

        private static ProductDto MapProduct(DataRow _row) => new ProductDto
        {
            Id = _row.GetLong("Id"),
            CategoryId = _row.GetLong("CategoryId"),
            Code = _row.GetText("Code"),
            Name = _row.GetText("Name"),
            Description = _row.GetText("Description"),
            SortOrder = _row.GetInt("SortOrder"),
            IsActive = _row.GetBool("IsActive"),
            UnitName = _row.GetText("UnitName"),
            SolutionAreaId = _row.GetNullableInt("SolutionAreaId"),
            SolutionAreaName = _row.GetText("SolutionAreaName"),
            DistributorId = _row.GetNullableInt("DistributorId"),
            DistributorName = _row.GetText("DistributorName"),
            HasLogo = _row.GetBool("HasLogo"),
            LogoPath = _row.GetText("LogoPath"),
            LogoVersion = LogoVersionOf(_row)
        };

        internal static ProductModuleDto MapModule(DataRow _row) => new ProductModuleDto
        {
            Id = _row.GetLong("Id"),
            ProductId = _row.GetLong("ProductId"),
            Name = _row.GetText("Name"),
            SortOrder = _row.GetInt("SortOrder"),
            IsActive = _row.GetBool("IsActive"),
            HasLogo = _row.GetBool("HasLogo"),
            LogoPath = _row.GetText("LogoPath"),
            LogoVersion = LogoVersionOf(_row)
        };

        internal static string LogoVersionOf(DataRow _row)
            => _row.GetBool("HasLogo") && _row["LogoUpdatedAtUtc"] != DBNull.Value ? _row.GetUtc("LogoUpdatedAtUtc").Ticks.ToString() : null;

        private static ProductPlanDto MapPlan(DataRow _row) => new ProductPlanDto
        {
            Id = _row.GetLong("Id"),
            ProductId = _row.GetLong("ProductId"),
            Name = _row.GetText("Name"),
            Description = _row.GetText("Description"),
            IncludedItemTitle = _row.GetText("IncludedItemTitle"),
            IncludedItemDescription = _row.GetText("IncludedItemDescription"),
            IncludedItemQuantity = _row.GetNullableInt("IncludedItemQuantity"),
            IncludedUnits = _row.GetNullableInt("IncludedUnits"),
            ExtraUnitPrice = _row.IsNull("ExtraUnitPrice") ? null : _row.GetDecimal("ExtraUnitPrice"),
            ExtraUnitCost = _row.IsNull("ExtraUnitCost") ? null : _row.GetDecimal("ExtraUnitCost"),
            PriceType = _row.GetText("PriceType"),
            DurationUnit = _row.GetText("DurationUnit"),
            DurationCount = _row.GetInt("DurationCount"),
            Price = _row.GetDecimal("Price"),
            Cost = _row.GetDecimal("Cost"),
            SortOrder = _row.GetInt("SortOrder"),
            IsActive = _row.GetBool("IsActive"),
            HasSeatPrices = _row.GetBool("HasSeatPrices")
        };

        /// <summary>A unit name as saved: tags removed, at most 30 characters, empty = null (Seat).</summary>
        private static string UnitName(string _value)
        {
            string _clean = Clean(_value);
            return string.IsNullOrEmpty(_clean) ? null : _clean.Length > 30 ? _clean[..30] : _clean;
        }

        /// <summary>A chosen list value: null when none (0 or less counts as none).</summary>
        private static int? ListValueId(int? _id) => _id.HasValue && _id.Value > 0 ? _id : null;

        /// <summary>Runs one catalog SELECT and maps its rows.</summary>
        private async Task<List<T>> ReadAsync<T>(string _sql, long? _id, Func<DataRow, T> _map, CancellationToken _ct)
        {
            (IFunctionReturn _functionReturn, DataTable _dataTable) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                _sql, _id.HasValue ? new[] { P("@id", _id.Value) } : null, "F:Product:Read", _ct);
            EnsureRead(_functionReturn);
            return _dataTable.MapRows(_map);
        }

        private async Task<ProductCategoryDto> GetCategoryByIdAsync(long _id, CancellationToken _ct)
            => (await ReadAsync(CategoryColumns + " WHERE Id = @id ", _id, MapCategory, _ct)).FirstOrDefault();

        private async Task<ProductDto> GetProductByIdAsync(long _id, CancellationToken _ct)
            => (await ReadAsync(ProductColumns + " WHERE Id = @id ", _id, MapProduct, _ct)).FirstOrDefault();

        private async Task<ProductPlanDto> GetPlanByIdAsync(long _id, CancellationToken _ct)
            => (await ReadAsync(PlanColumns + " WHERE Id = @id ", _id, MapPlan, _ct)).FirstOrDefault();

        // Audit snapshots: business fields only.
        private static object Snapshot(ProductCategoryDto c) => c == null ? null : new { c.Code, c.Name, c.Description, c.SortOrder, c.IsActive };
        private static object Snapshot(ProductDto p) => p == null ? null : new { p.CategoryId, p.Code, p.Name, p.Description, p.SortOrder, p.IsActive, p.UnitName, p.SolutionAreaName, p.DistributorName };
        private static object Snapshot(ProductPlanDto p) => p == null ? null : new { p.ProductId, p.Name, p.Description, p.IncludedItemTitle, p.IncludedItemDescription, p.IncludedItemQuantity, p.DurationUnit, p.DurationCount, p.Price, p.Cost, p.SortOrder, p.IsActive, p.IncludedUnits, p.ExtraUnitPrice, p.ExtraUnitCost, p.PriceType };

        private Task AuditAsync(long? _actorUserId, ApplicationEnumeration.AuditAction _action, ApplicationEnumeration.ObjectType _type, long _id, object _old, object _new, string _ipAddress, CancellationToken _ct)
            => _auditFunctions.LogAsync(_actorUserId, _action.ToString(), _type.ToString(), _id.ToString(), _old, _new, _ipAddress, _ct);

        private static FunctionReturn Ok(string _methodName, string _message, string _httpStatus = Constants.HttpStatusCodes.Ok)
            => new FunctionReturn { MethodName = _methodName, HttpStatusCode = _httpStatus, Message = new List<string> { _message } };

        #endregion

        public async Task<(List<ProductCategoryDto> catalog, IFunctionReturn functionReturn)> GetCatalogAsync(bool _includeInactive, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Product:GetCatalog";
            List<ProductCategoryDto> _catalog = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            List<ProductCategoryDto> _categories = null;
            List<ProductDto> _products = null;
            List<ProductPlanDto> _plans = null;
            List<ProductModuleDto> _modules = null;
            ILookup<long, ProductPlanDto> _plansByProduct = null;
            ILookup<long, ProductModuleDto> _modulesByProduct = null;
            ILookup<long, ProductDto> _productsByCategory = null;
            #endregion

            try
            {
                // The catalog is small (tens of products): read the tables and build the tree here.
                _categories = await ReadAsync(CategoryColumns + " ORDER BY SortOrder, Name ", null, MapCategory, _ct);
                _products = await ReadAsync(ProductColumns + " ORDER BY SortOrder, Name ", null, MapProduct, _ct);
                _plans = await ReadAsync(PlanColumns + " ORDER BY SortOrder, Price, Name ", null, MapPlan, _ct);

                _modules = await ReadAsync(ModuleColumns + " ORDER BY SortOrder, Name ", null, MapModule, _ct);

                _plansByProduct = _plans.Where(p => _includeInactive || p.IsActive).ToLookup(p => p.ProductId);
                _modulesByProduct = _modules.Where(m => _includeInactive || m.IsActive).ToLookup(m => m.ProductId);
                foreach (ProductDto _product in _products)
                {
                    _product.Plans = _plansByProduct[_product.Id].ToList();
                    _product.Modules = _modulesByProduct[_product.Id].ToList();
                }
                _productsByCategory = _products.Where(p => _includeInactive || p.IsActive).ToLookup(p => p.CategoryId);
                foreach (ProductCategoryDto _category in _categories) _category.Products = _productsByCategory[_category.Id].ToList();

                _catalog = _categories.Where(c => _includeInactive || c.IsActive).ToList();
                _functionReturn = new FunctionReturn { MethodName = _methodName };
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _catalog = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_catalog, _functionReturn);
        }

        public async Task<(ProductCategoryDto category, IFunctionReturn functionReturn)> CreateCategoryAsync(HttpProductCategoryPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Product:CreateCategory";
            IFunctionReturn _functionReturn;
            long _id;
            ProductCategoryDto _category = null;
            ProductCategoryDto _created = null;
            #endregion

            try
            {
                _functionReturn = ApplicationValidationFunctions.ValidateProductCategory(_params?.Code, true, _params?.Name, _params?.Description, _methodName);
                if (_functionReturn.Status == false)
                {
                    _category = null;
                }
                else
                {
                    (_functionReturn, _id) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.ProductCategoryCreate, new[]
                    {
                        P("@Code", _params.Code.Trim()), P("@Name", Clean(_params.Name)), P("@Description", Clean(_params.Description)), P("@SortOrder", _params.SortOrder), P("@ActorUserId", _actorUserId)
                    }, _methodName, null, _ct);
                    if (_functionReturn.Status == false)
                    {
                        _category = null;
                    }
                    else
                    {
                        _created = await GetCategoryByIdAsync(_id, _ct);
                        await AuditAsync(_actorUserId, ApplicationEnumeration.AuditAction.Create, ApplicationEnumeration.ObjectType.ProductCategory, _id, null, Snapshot(_created), _ipAddress, _ct);
                        _category = _created;
                        _functionReturn = Ok(_methodName, "Category created.", Constants.HttpStatusCodes.Created);
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _category = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_category, _functionReturn);
        }

        public async Task<(ProductCategoryDto category, IFunctionReturn functionReturn)> UpdateCategoryAsync(long _id, HttpProductCategoryPutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Product:UpdateCategory";
            IFunctionReturn _functionReturn;
            ProductCategoryDto _category = null;
            ProductCategoryDto _existing = null;
            ProductCategoryDto _updated = null;
            #endregion

            try
            {
                _functionReturn = ApplicationValidationFunctions.ValidateProductCategory(null, false, _params?.Name, _params?.Description, _methodName);
                if (_functionReturn.Status == false)
                {
                    _category = null;
                }
                else
                {
                    _existing = await GetCategoryByIdAsync(_id, _ct);
                    if (_existing == null)
                    {
                        _category = null;
                        _functionReturn = ApplicationCommonFunctions.NotFound(ApplicationConstants.ValidationMessages.CategoryNotFound, _methodName);
                    }
                    else
                    {
                        (_functionReturn, _) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.ProductCategoryUpdate, new[]
                        {
                            P("@Id", _id), P("@Name", Clean(_params.Name)), P("@Description", Clean(_params.Description)), P("@SortOrder", _params.SortOrder),
                            P("@IsActive", _params.IsActive), P("@ActorUserId", _actorUserId)
                        }, _methodName, null, _ct);
                        if (_functionReturn.Status == false)
                        {
                            _category = null;
                        }
                        else
                        {
                            _updated = await GetCategoryByIdAsync(_id, _ct);
                            await AuditAsync(_actorUserId, _existing.IsActive != _updated.IsActive ? ApplicationEnumeration.AuditAction.StatusChange : ApplicationEnumeration.AuditAction.Update,
                                ApplicationEnumeration.ObjectType.ProductCategory, _id, Snapshot(_existing), Snapshot(_updated), _ipAddress, _ct);
                            _category = _updated;
                            _functionReturn = Ok(_methodName, "Category updated.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _category = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_category, _functionReturn);
        }

        public async Task<(ProductOptions options, IFunctionReturn functionReturn)> GetProductOptionsAsync(CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Product:GetOptions";
            ProductOptions _options = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            DataTable _dataTable = null;
            #endregion

            try
            {
                (_functionReturn, _dataTable) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                    " SELECT Id, MasterType, Name, IsActive FROM dbo.MasterValues WHERE MasterType IN ('SolutionArea', 'Distributor') ORDER BY SortOrder, Name ",
                    null, _methodName, _ct);
                if (_functionReturn.Status == false)
                {
                    _options = null;
                }
                else
                {
                    _options = new ProductOptions();
                    foreach (DataRow _row in _dataTable.Rows)
                    {
                        var _value = new ProductListOption { Id = _row.GetInt("Id"), Name = _row.GetText("Name"), IsActive = _row.GetBool("IsActive") };
                        (_row.GetText("MasterType") == "SolutionArea" ? _options.SolutionAreas : _options.Distributors).Add(_value);
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _options = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_options, _functionReturn);
        }

        public async Task<(ProductDto product, IFunctionReturn functionReturn)> CreateProductAsync(HttpProductPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Product:CreateProduct";
            IFunctionReturn _functionReturn;
            long _id;
            ProductDto _product = null;
            ProductDto _created = null;
            #endregion

            try
            {
                _functionReturn = ApplicationValidationFunctions.ValidateProduct(_params?.CategoryId ?? 0, _params?.Code, true, _params?.Name, _params?.Description, _methodName);
                if (_functionReturn.Status == false)
                {
                    _product = null;
                }
                else
                {
                    // The procedure checks the category (exists, active) and duplicates under one lock.
                    (_functionReturn, _id) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.ProductCreate, new[]
                    {
                        P("@CategoryId", _params.CategoryId), P("@Code", _params.Code.Trim()), P("@Name", Clean(_params.Name)), P("@Description", Clean(_params.Description)),
                        P("@SortOrder", _params.SortOrder), P("@ActorUserId", _actorUserId), P("@UnitName", UnitName(_params.UnitName)),
                        P("@SolutionAreaId", ListValueId(_params.SolutionAreaId)), P("@DistributorId", ListValueId(_params.DistributorId))
                    }, _methodName, null, _ct);
                    if (_functionReturn.Status == false)
                    {
                        _product = null;
                    }
                    else
                    {
                        _created = await GetProductByIdAsync(_id, _ct);
                        await AuditAsync(_actorUserId, ApplicationEnumeration.AuditAction.Create, ApplicationEnumeration.ObjectType.Product, _id, null, Snapshot(_created), _ipAddress, _ct);
                        _product = _created;
                        _functionReturn = Ok(_methodName, "Product created.", Constants.HttpStatusCodes.Created);
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _product = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_product, _functionReturn);
        }

        public async Task<(ProductDto product, IFunctionReturn functionReturn)> UpdateProductAsync(long _id, HttpProductPutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Product:UpdateProduct";
            IFunctionReturn _functionReturn;
            ProductDto _product = null;
            ProductDto _existing = null;
            ProductDto _updated = null;
            #endregion

            try
            {
                _functionReturn = ApplicationValidationFunctions.ValidateProduct(_params?.CategoryId ?? 0, null, false, _params?.Name, _params?.Description, _methodName);
                if (_functionReturn.Status == false)
                {
                    _product = null;
                }
                else
                {
                    _existing = await GetProductByIdAsync(_id, _ct);
                    if (_existing == null)
                    {
                        _product = null;
                        _functionReturn = ApplicationCommonFunctions.NotFound(ApplicationConstants.ValidationMessages.ProductNotFound, _methodName);
                    }
                    else
                    {
                        (_functionReturn, _) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.ProductUpdate, new[]
                        {
                            P("@Id", _id), P("@CategoryId", _params.CategoryId), P("@Name", Clean(_params.Name)), P("@Description", Clean(_params.Description)),
                            P("@SortOrder", _params.SortOrder), P("@IsActive", _params.IsActive), P("@ActorUserId", _actorUserId), P("@UnitName", UnitName(_params.UnitName)),
                            P("@SolutionAreaId", ListValueId(_params.SolutionAreaId)), P("@DistributorId", ListValueId(_params.DistributorId))
                        }, _methodName, null, _ct);
                        if (_functionReturn.Status == false)
                        {
                            _product = null;
                        }
                        else
                        {
                            _updated = await GetProductByIdAsync(_id, _ct);
                            await AuditAsync(_actorUserId, _existing.IsActive != _updated.IsActive ? ApplicationEnumeration.AuditAction.StatusChange : ApplicationEnumeration.AuditAction.Update,
                                ApplicationEnumeration.ObjectType.Product, _id, Snapshot(_existing), Snapshot(_updated), _ipAddress, _ct);
                            _product = _updated;
                            _functionReturn = Ok(_methodName, "Product updated.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _product = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_product, _functionReturn);
        }

        public async Task<(ProductPlanDto plan, IFunctionReturn functionReturn)> CreatePlanAsync(long _productId, HttpProductPlanPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Product:CreatePlan";
            IFunctionReturn _functionReturn;
            long _id;
            ProductPlanDto _plan = null;
            ProductPlanDto _created = null;
            #endregion

            try
            {
                _functionReturn = ApplicationValidationFunctions.ValidateProductPlan(_params?.Name, _params?.Description, _params?.DurationUnit, _params?.DurationCount ?? 0, _params?.Price, _params?.Cost, _methodName,
                    _params?.IncludedItemTitle, _params?.IncludedItemDescription, _params?.IncludedItemQuantity);
                if (_functionReturn.Status == false)
                {
                    _plan = null;
                }
                else
                {
                    (_functionReturn, _id) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.ProductPlanCreate, new[]
                    {
                        P("@ProductId", _productId), P("@Name", Clean(_params.Name)), P("@Description", Clean(_params.Description)), P("@DurationUnit", _params.DurationUnit),
                        P("@IncludedItemTitle", Clean(_params.IncludedItemTitle)), P("@IncludedItemDescription", Clean(_params.IncludedItemDescription)),
                        P("@IncludedItemQuantity", _params.IncludedItemQuantity),
                        P("@IncludedUnits", _params.IncludedUnits), P("@ExtraUnitPrice", _params.IncludedUnits.HasValue ? _params.ExtraUnitPrice : null),
                        P("@ExtraUnitCost", _params.IncludedUnits.HasValue ? _params.ExtraUnitCost : null),
                        P("@PriceType", string.IsNullOrWhiteSpace(_params.PriceType) ? null : _params.PriceType.Trim()),
                        P("@DurationCount", _params.DurationCount), Money("@Price", _params.Price.Value), Money("@Cost", _params.Cost.Value), P("@SortOrder", _params.SortOrder), P("@ActorUserId", _actorUserId)
                    }, _methodName, null, _ct);
                    if (_functionReturn.Status == false)
                    {
                        _plan = null;
                    }
                    else
                    {
                        _created = await GetPlanByIdAsync(_id, _ct);
                        await AuditAsync(_actorUserId, ApplicationEnumeration.AuditAction.Create, ApplicationEnumeration.ObjectType.ProductPlan, _id, null, Snapshot(_created), _ipAddress, _ct);
                        _plan = _created;
                        _functionReturn = Ok(_methodName, "Plan created.", Constants.HttpStatusCodes.Created);
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _plan = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_plan, _functionReturn);
        }

        public async Task<(ProductPlanDto plan, IFunctionReturn functionReturn)> UpdatePlanAsync(long _id, HttpProductPlanPutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Product:UpdatePlan";
            IFunctionReturn _functionReturn;
            ProductPlanDto _plan = null;
            ProductPlanDto _existing = null;
            ProductPlanDto _updated = null;
            #endregion

            try
            {
                _functionReturn = ApplicationValidationFunctions.ValidateProductPlan(_params?.Name, _params?.Description, _params?.DurationUnit, _params?.DurationCount ?? 0, _params?.Price, _params?.Cost, _methodName,
                    _params?.IncludedItemTitle, _params?.IncludedItemDescription, _params?.IncludedItemQuantity);
                if (_functionReturn.Status == false)
                {
                    _plan = null;
                }
                else
                {
                    _existing = await GetPlanByIdAsync(_id, _ct);
                    if (_existing == null)
                    {
                        _plan = null;
                        _functionReturn = ApplicationCommonFunctions.NotFound(ApplicationConstants.ValidationMessages.PlanNotFound, _methodName);
                    }
                    else
                    {
                        (_functionReturn, _) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.ProductPlanUpdate, new[]
                        {
                            P("@Id", _id), P("@Name", Clean(_params.Name)), P("@Description", Clean(_params.Description)), P("@DurationUnit", _params.DurationUnit),
                            P("@IncludedItemTitle", Clean(_params.IncludedItemTitle)), P("@IncludedItemDescription", Clean(_params.IncludedItemDescription)),
                            P("@IncludedItemQuantity", _params.IncludedItemQuantity),
                            P("@IncludedUnits", _params.IncludedUnits), P("@ExtraUnitPrice", _params.IncludedUnits.HasValue ? _params.ExtraUnitPrice : null),
                            P("@ExtraUnitCost", _params.IncludedUnits.HasValue ? _params.ExtraUnitCost : null),
                            P("@PriceType", string.IsNullOrWhiteSpace(_params.PriceType) ? null : _params.PriceType.Trim()),
                            P("@DurationCount", _params.DurationCount), Money("@Price", _params.Price.Value), Money("@Cost", _params.Cost.Value),
                            P("@SortOrder", _params.SortOrder), P("@IsActive", _params.IsActive), P("@ActorUserId", _actorUserId)
                        }, _methodName, null, _ct);
                        if (_functionReturn.Status == false)
                        {
                            _plan = null;
                        }
                        else
                        {
                            // Price-list changes are audited with the old and new price and cost.
                            _updated = await GetPlanByIdAsync(_id, _ct);
                            await AuditAsync(_actorUserId, _existing.IsActive != _updated.IsActive ? ApplicationEnumeration.AuditAction.StatusChange : ApplicationEnumeration.AuditAction.Update,
                                ApplicationEnumeration.ObjectType.ProductPlan, _id, Snapshot(_existing), Snapshot(_updated), _ipAddress, _ct);
                            _plan = _updated;
                            _functionReturn = Ok(_methodName, "Plan updated.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _plan = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_plan, _functionReturn);
        }

        /// <summary>Reads a plan's seat ranges, grouped by financial year (newest first).</summary>
        private async Task<List<PlanSeatPriceYear>> ReadSeatPricesAsync(long _planId, int? _fiscalYear, CancellationToken _ct)
        {
            StringBuilder _sqlQuery = new StringBuilder();
            _sqlQuery.Append(" SELECT FiscalYear, MinSeats, MaxSeats, Price, Cost FROM dbo.ProductPlanSeatPrices ");
            _sqlQuery.Append(" WHERE PlanId = @planId ");
            if (_fiscalYear.HasValue) _sqlQuery.Append(" AND FiscalYear = @fiscalYear ");
            _sqlQuery.Append(" ORDER BY FiscalYear DESC, MinSeats ");

            var _parameters = new List<SqlParameter> { P("@planId", _planId) };
            if (_fiscalYear.HasValue) _parameters.Add(P("@fiscalYear", _fiscalYear.Value));

            (IFunctionReturn _functionReturn, DataTable _dataTable) = await _databaseFunctions.ExecuteSelectDataTableAsync(_sqlQuery.ToString(), _parameters.ToArray(), "F:Product:ReadSeatPrices", _ct);
            EnsureRead(_functionReturn);

            var _rows = _dataTable.MapRows(_row => new
            {
                FiscalYear = _row.GetInt("FiscalYear"),
                Range = new SeatPriceRange
                {
                    MinSeats = _row.GetInt("MinSeats"),
                    MaxSeats = _row.GetNullableInt("MaxSeats"),
                    Price = _row.GetDecimal("Price"),
                    Cost = _row.GetNullableDecimal("Cost")
                }
            });
            return _rows.GroupBy(x => x.FiscalYear)
                        .Select(g => new PlanSeatPriceYear { FiscalYear = g.Key, Ranges = g.Select(x => x.Range).ToList() })
                        .ToList();
        }

        public async Task<(List<PlanSeatPriceYear> years, IFunctionReturn functionReturn)> GetSeatPricesAsync(long _planId, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Product:GetSeatPrices";
            List<PlanSeatPriceYear> _years = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            #endregion

            try
            {
                if (await GetPlanByIdAsync(_planId, _ct) == null)
                {
                    _years = null;
                    _functionReturn = ApplicationCommonFunctions.NotFound(ApplicationConstants.ValidationMessages.PlanNotFound, _methodName);
                }
                else
                {
                    _years = await ReadSeatPricesAsync(_planId, null, _ct);
                    _functionReturn = new FunctionReturn { MethodName = _methodName };
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _years = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_years, _functionReturn);
        }

        public async Task<(PlanSeatPriceYear year, IFunctionReturn functionReturn)> SaveSeatPricesAsync(long _planId, int _fiscalYear, HttpPlanSeatPricesPutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Product:SaveSeatPrices";
            IFunctionReturn _functionReturn;
            PlanSeatPriceYear _year = null;
            PlanSeatPriceYear _before = null;
            string _ranges = null;
            PlanSeatPriceYear _after = null;
            #endregion

            try
            {
                _functionReturn = ApplicationValidationFunctions.ValidateSeatPrices(_fiscalYear, _params?.Ranges, _methodName);
                if (_functionReturn.Status == false)
                {
                    _year = null;
                }
                else if (await GetPlanByIdAsync(_planId, _ct) == null)
                {
                    _year = null;
                    _functionReturn = ApplicationCommonFunctions.NotFound(ApplicationConstants.ValidationMessages.PlanNotFound, _methodName);
                }
                else
                {
                    _before = (await ReadSeatPricesAsync(_planId, _fiscalYear, _ct)).FirstOrDefault();

                    // The procedure checks that the ranges start at 1 and follow on without gaps or overlaps, then replaces the year.
                    _ranges = JsonSerializer.Serialize(_params.Ranges.Select(r => new { minSeats = r.MinSeats, maxSeats = r.MaxSeats, price = r.Price, cost = r.Cost }));
                    (_functionReturn, _) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.ProductPlanSeatPriceSaveYear, new[]
                    {
                        P("@PlanId", _planId), P("@FiscalYear", _fiscalYear), P("@Ranges", _ranges), P("@ActorUserId", _actorUserId)
                    }, _methodName, null, _ct);
                    if (_functionReturn.Status == false)
                    {
                        _year = null;
                    }
                    else
                    {
                        _after = (await ReadSeatPricesAsync(_planId, _fiscalYear, _ct)).FirstOrDefault()
                                                   ?? new PlanSeatPriceYear { FiscalYear = _fiscalYear };
                        await AuditAsync(_actorUserId, ApplicationEnumeration.AuditAction.Update, ApplicationEnumeration.ObjectType.ProductPlan, _planId,
                            _before == null ? null : new { SeatPrices = _before }, new { SeatPrices = _after }, _ipAddress, _ct);
                        _year = _after;
                        _functionReturn = Ok(_methodName, _after.Ranges.Count == 0 ? $"Seat prices for FY{_fiscalYear % 100:00} removed." : $"Seat prices for FY{_fiscalYear % 100:00} saved.");
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _year = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_year, _functionReturn);
        }
    }
}
