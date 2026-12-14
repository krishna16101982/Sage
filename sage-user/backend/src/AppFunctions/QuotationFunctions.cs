using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using SageCommonLib.AppFunctions;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.AppValidations;
using SageCommonLib.Globals;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;
using SageCommonLib.Security;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.AppValidations;
using SageUserApi.Models;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models.Filter;
using SP = SageUserApi.Globals.ApplicationDatabaseConstants.StoredProcedures;
using static SageCommonLib.AppFunctions.Sql;

namespace SageUserApi.AppFunctions
{
    /// <summary>
    /// Quotations (DDL 056). Lead Records > Generate Quote (a Proposal lead) saves the order form as a quotation: QT number,
    /// Quotation Status Pending, not an order yet. The seller or their manager sets it to Approved (it gets an order number,
    /// shows in Order forms and its lead becomes Won) or Rejected. Each quotation has a log (who approved / rejected and
    /// when) and comments, in dbo.QuotationUpdates.
    /// </summary>
    public class QuotationFunctions : IQuotationFunctions
    {
        private const int MaxCommentLength = 2000;
        private static readonly string[] Decisions = { "Approved", "Rejected" };

        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;
        private readonly ISaleFunctions _saleFunctions;

        public QuotationFunctions(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions, ISaleFunctions __saleFunctions)
        {
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
            _saleFunctions = __saleFunctions;
        }

        private static string Clean(string _value)
            => string.IsNullOrWhiteSpace(_value) ? null : Sanitization.Sanitize(_value.Replace("\r\n", "\n").Trim());

        private static IFunctionReturn Invalid(string _message, string _methodName)
            => new FunctionReturn { Status = false, MessageType = Constants.ReturnMessageTypes.ValidationError, Message = new List<string> { _message }, HttpStatusCode = Constants.HttpStatusCodes.BadRequest, MethodName = _methodName };

        public async Task<(SaleDto sale, IFunctionReturn functionReturn)> SetStatusAsync(Guid _saleId, HttpQuotationStatusParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Quotation:SetStatus";
            SaleDto _sale = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            string _status = null;
            string _comment = null;
            string _message = null;
            bool _isDone = false;
            #endregion

            try
            {
                _status = Array.Find(Decisions, d => string.Equals(d, _params?.Status?.Trim(), StringComparison.OrdinalIgnoreCase));
                if (_status == null)
                {
                    _sale = null;
                    _functionReturn = Invalid("Choose Approved or Rejected.", _methodName);
                }
                else
                {
                    _comment = Clean(_params.Comment);
                    if (_comment != null && _comment.Length > MaxCommentLength)
                    {
                        _sale = null;
                        _functionReturn = Invalid($"A comment must be {MaxCommentLength} characters or fewer.", _methodName);
                    }
                    else
                    {
                        try
                        {
                            await _databaseFunctions.ExecuteProcedureScalarAsync<Guid>(SP.QuotationSetStatus, new[]
                            {
                                P("@SalePublicId", _saleId), P("@Status", _status), P("@ActorSalesUserId", _user.Id), P("@Comment", _comment)
                            }, _ct);
                        }
                        catch (AppException ex)
                        {
                            _sale = null;
                            _functionReturn = FunctionReturn.Fail(ex.MessageType, ex.Message, ex.HttpStatusCode, _methodName);
                            _isDone = true;
                        }

                        if (_isDone == false)
                        {
                            (_sale, _functionReturn) = await _saleFunctions.GetSaleAsync(_saleId, _user, _ct);
                            if (_functionReturn.Status == false)
                            {
                                _sale = null;
                            }
                            else
                            {
                                await SalesAudit.LogAsync(_databaseFunctions, _loggerFunctions, _status == "Approved" ? "ApproveQuotation" : "RejectQuotation", "Sale", _saleId, _user,
                                    new { _sale.QuoteNumber, OrderNumber = _status == "Approved" ? _sale.SaleNumber : null, Comment = _comment }, _ipAddress, _ct);
                                _message = _status == "Approved" ? $"Quotation approved. It is now order {_sale.SaleNumber} in Order forms." : "Quotation rejected.";
                                _functionReturn = new FunctionReturn { MethodName = _methodName, Message = new List<string> { _message } };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _sale = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_sale, _functionReturn);
        }

        public async Task<(QuotationUpdateDto comment, IFunctionReturn functionReturn)> AddCommentAsync(Guid _saleId, HttpQuotationCommentParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Quotation:AddComment";
            QuotationUpdateDto _returnComment = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            string _comment = null;
            long _id = 0;
            bool _isDone = false;
            #endregion

            try
            {
                _comment = Clean(_params?.Comment);
                if (_comment == null)
                {
                    _returnComment = null;
                    _functionReturn = Invalid("Write a comment.", _methodName);
                }
                else if (_comment.Length > MaxCommentLength)
                {
                    _returnComment = null;
                    _functionReturn = Invalid($"A comment must be {MaxCommentLength} characters or fewer.", _methodName);
                }
                else
                {
                    try
                    {
                        _id = await _databaseFunctions.ExecuteProcedureScalarAsync<long>(SP.QuotationCommentAdd, new[]
                        {
                            P("@SalePublicId", _saleId), P("@ActorSalesUserId", _user.Id), P("@Comment", _comment)
                        }, _ct);
                    }
                    catch (AppException ex)
                    {
                        _returnComment = null;
                        _functionReturn = FunctionReturn.Fail(ex.MessageType, ex.Message, ex.HttpStatusCode, _methodName);
                        _isDone = true;
                    }
                    if (_isDone == false)
                    {
                        await SalesAudit.LogAsync(_databaseFunctions, _loggerFunctions, "CommentQuotation", "Sale", _saleId, _user, new { CommentId = _id, Comment = _comment }, _ipAddress, _ct);
                        _returnComment = new QuotationUpdateDto { Id = _id, Kind = "Comment", NewValue = _comment, ById = _user.PublicId, ByName = _user.Name, CreatedAtUtc = DateTime.UtcNow };
                        _functionReturn = new FunctionReturn { MethodName = _methodName, HttpStatusCode = Constants.HttpStatusCodes.Created, Message = new List<string> { "Comment posted." } };
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _returnComment = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_returnComment, _functionReturn);
        }

        public async Task<(PagedResult<QuotationUpdateDto> result, IFunctionReturn functionReturn)> GetUpdatesAsync(Guid _saleId, string _kind, HttpPaging _paging, SalesUserContext _user, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Quotation:GetUpdates";
            PagedResult<QuotationUpdateDto> _result = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            PaginationParams _p = null;
            Microsoft.Data.SqlClient.SqlParameter _totalCount = null;
            DataTable _dataTable = null;
            #endregion

            try
            {
                _p = new Pagination().GetPagingParams(_paging ?? new HttpPaging(), new[] { "newest" }, "newest");
                _totalCount = IntOut("@TotalCount");
                (_functionReturn, _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.QuotationUpdateGetPaged, new[]
                {
                    P("@SalePublicId", _saleId), P("@ActorSalesUserId", _user.Id),
                    P("@Kind", string.Equals(_kind, "Comment", StringComparison.OrdinalIgnoreCase) ? "Comment" : null),
                    P("@Offset", _p.Offset), P("@PageSize", _p.PageSize), _totalCount
                }, _methodName, _ct);
                if (_functionReturn.Status == false)
                {
                    _result = null;
                }
                else
                {
                    _result = new PagedResult<QuotationUpdateDto>
                    {
                        Items = _dataTable.MapRows(_row => new QuotationUpdateDto
                        {
                            Id = _row.GetLong("Id"), Kind = _row.GetText("Kind"), OldValue = _row.GetText("OldValue"), NewValue = _row.GetText("NewValue"),
                            Note = _row.GetText("Note"), ById = _row.GetGuid("ByPublicId"), ByName = _row.GetText("ByName"), CreatedAtUtc = _row.GetUtc("CreatedAtUtc")
                        }),
                        Page = _p.Page,
                        PageSize = _p.PageSize,
                        TotalCount = OutInt(_totalCount)
                    };
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _result = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_result, _functionReturn);
        }
    }
}
