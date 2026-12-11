using System.Net;
using System.Text.Json;
using SageUserApi.Tests.Infrastructure;
using Shouldly;

namespace SageUserApi.Tests.IntegrationTests;

/// <summary>
/// Signing in through i2k2 saves i2k2's user id on the sales user (one Sage sales user per i2k2 user) and brings the
/// name, role and manager in line with i2k2's login answer; the old values go to the audit log (Admin Panel history).
/// A stand-in i2k2 server here, never the real one.
/// </summary>
[Collection(UserApiFixture.CollectionName)]
public class I2k2SalesUserSyncApiTests
{
    private readonly UserApiFixture _fx;
    public I2k2SalesUserSyncApiTests(UserApiFixture fx) { _fx = fx; }

    private sealed record I2k2User(long Id, string Name, bool IsManager, long ManagerId);

    private static string Login(string email, I2k2User u) =>
        "{\"ResponseCode\":[{\"response_code\":1,\"response_msg\":\"Success\"}],\"userInfoDetails\":[{" +
        $"\"user_id\":\"{u.Id}\",\"name\":\"{u.Name}\",\"email_address\":\"{email}\",\"login_token\":\"i2k2-secret-token\"," +
        $"\"is_manager\":\"{(u.IsManager ? "Yes" : "No")}\",\"manager_id\":\"{u.ManagerId}\"}}]}}";

    private async Task<(long? i2k2, string first, string last, string role, long? managerId)> Row(long id)
    {
        var rows = await _fx.Db.QueryAsync("SELECT I2k2UserId, FirstName, LastName, Role, ManagerId FROM dbo.SalesUsers WHERE Id = @id",
            r => (r.IsDBNull(0) ? (long?)null : r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.IsDBNull(4) ? (long?)null : r.GetInt64(4)),
            new[] { TestDb.P("@id", id) });
        return rows[0];
    }

    private Task<int> Audits(Guid publicId) => _fx.Db.ExecuteScalarAsync<int>(
        "SELECT COUNT(*) FROM dbo.AuditLogs WHERE EntityType = 'SalesUser' AND Action = 'I2k2Sync' AND EntityId = @p", new[] { TestDb.P("@p", publicId.ToString()) });

    [Fact]
    public async Task SignIn_SavesTheI2k2UserId_AndBringsNameRoleAndManagerInLine_KeepingTheOldValuesInTheAuditLog()
    {
        var stub = new I2k2Stub();
        await using var factory = I2k2Stub.Factory(_fx, stub);
        var c = I2k2Stub.Client(factory);
        long baseId = Random.Shared.NextInt64(10_000_000, 4_000_000_000);
        var answers = new Dictionary<string, I2k2User>(StringComparer.OrdinalIgnoreCase);
        stub.Reply = (page, json) =>
        {
            if (page != "AuthenticationUserLogin.php") return (HttpStatusCode.NotFound, "<html>Not Found</html>");
            string email = json.GetProperty("username").GetString()!;
            return (HttpStatusCode.OK, Login(email, answers[email]));
        };
        string EmailOf(SalesUserRow u) => $"{u.Username}@sales.example.com";
        async Task SignIn(SalesUserRow u) => (await UserHttp.LoginAsync(c, EmailOf(u), "i2k2-password")).Status.ShouldBe(200);

        // A manager: i2k2 id, name and role saved; the old values in the audit log.
        var manager = await SalesData.CreateAsync(_fx.Db, "SalesPerson");
        answers[EmailOf(manager)] = new I2k2User(baseId, "Asha Rao", true, 0);
        await SignIn(manager);
        (await Row(manager.Id)).ShouldBe(((long?)baseId, "Asha", "Rao", "SalesManager", (long?)null));
        (await Audits(manager.PublicId)).ShouldBe(1);
        (await _fx.Db.ExecuteScalarAsync<string>(
            "SELECT TOP 1 JSON_VALUE(OldValues, '$.FirstName') FROM dbo.AuditLogs WHERE Action = 'I2k2Sync' AND EntityId = @p",
            new[] { TestDb.P("@p", manager.PublicId.ToString()) })).ShouldBe("Sam");

        // A sales person: the manager is the Sage sales manager with i2k2's manager_id; signing in again changes nothing.
        var person = await SalesData.CreateAsync(_fx.Db, "SalesPerson");
        answers[EmailOf(person)] = new I2k2User(baseId + 1, "Vikram Singh Rathore", false, baseId);
        await SignIn(person);
        (await Row(person.Id)).ShouldBe(((long?)(baseId + 1), "Vikram", "Singh Rathore", "SalesPerson", (long?)manager.Id));
        await SignIn(person);
        (await Audits(person.PublicId)).ShouldBe(1);

        // An i2k2 manager id no Sage manager has yet: the manager is kept.
        answers[EmailOf(person)] = new I2k2User(baseId + 1, "Vikram Singh Rathore", false, baseId + 99);
        await SignIn(person);
        (await Row(person.Id)).managerId.ShouldBe(manager.Id);

        // One Sage sales user per i2k2 user: another sales user with the same i2k2 id keeps none.
        var other = await SalesData.CreateAsync(_fx.Db, "SalesPerson");
        answers[EmailOf(other)] = new I2k2User(baseId + 1, "Someone Else", false, 0);
        await SignIn(other);
        (await Row(other.Id)).i2k2.ShouldBeNull();

        // A manager whose Sage team is still active stays a manager when i2k2 says otherwise.
        answers[EmailOf(manager)] = new I2k2User(baseId, "Asha Rao", false, 0);
        await SignIn(manager);
        (await Row(manager.Id)).role.ShouldBe("SalesManager");
    }
}
