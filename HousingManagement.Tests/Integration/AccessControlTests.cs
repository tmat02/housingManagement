using System.Net;
using HousingManagement.Models;

namespace HousingManagement.Tests.Integration;

/// <summary>
/// Ryzyko: ktoś zobaczy lub zmieni cudze dane (inne osiedle), ominie akceptację konta albo wykona akcje administratora.
/// </summary>
[Collection("Integration")]
public class AccessControlTests(TestApp app)
{
    private static void AssertRedirectsTo(HttpResponseMessage response, string expectedFragment)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains(expectedFragment, response.Headers.Location!.ToString());
    }

    // ---------- Logowanie ----------

    [Theory]
    [InlineData("/Incidents")]
    [InlineData("/Incidents/Create")]
    [InlineData("/Admin/Stats")]
    public async Task Anonymous_user_is_redirected_to_login(string url)
    {
        var response = await app.CreateAnonymousClient().GetAsync(url);

        AssertRedirectsTo(response, "/Account/Login");
    }

    [Fact]
    public async Task Unapproved_user_cannot_log_in()
    {
        var email = TestApp.UniqueEmail();
        await app.CreateUserAsync(email, await app.EstateIdAsync("A"), approved: false);

        var attempt = await app.TryLoginAsync(email, TestApp.UserPassword);

        Assert.Equal(HttpStatusCode.OK, attempt.Response.StatusCode);
        Assert.Contains("oczekuje na akceptację", attempt.Html);
        AssertRedirectsTo(await attempt.Client.GetAsync("/Incidents"), "/Account/Login");
    }

    [Fact]
    public async Task Blocked_user_cannot_log_in_and_sees_a_blocked_message()
    {
        var email = TestApp.UniqueEmail();
        await app.CreateUserAsync(email, await app.EstateIdAsync("A"), approved: true, blocked: true);

        var attempt = await app.TryLoginAsync(email, TestApp.UserPassword);

        Assert.Equal(HttpStatusCode.OK, attempt.Response.StatusCode);
        Assert.Contains("zablokowane", attempt.Html);
        AssertRedirectsTo(await attempt.Client.GetAsync("/Incidents"), "/Account/Login");
    }

    [Fact]
    public async Task Wrong_password_does_not_log_in()
    {
        var email = TestApp.UniqueEmail();
        await app.CreateUserAsync(email, await app.EstateIdAsync("A"));

        var attempt = await app.TryLoginAsync(email, "ZleHaslo123!");

        Assert.Equal(HttpStatusCode.OK, attempt.Response.StatusCode);
        Assert.Contains("Nieprawidłowy e-mail lub hasło", attempt.Html);
    }

    [Fact]
    public async Task Blocking_a_logged_in_user_ends_their_session()
    {
        var email = TestApp.UniqueEmail();
        var userId = await app.CreateUserAsync(email, await app.EstateIdAsync("A"));
        var client = await app.LoginAsync(email);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Incidents")).StatusCode);

        await app.SetBlockedAsync(userId, true);

        AssertRedirectsTo(await client.GetAsync("/Incidents"), "/Account/Login");
    }

    // ---------- Rejestracja ----------

    [Fact]
    public async Task Registration_creates_only_an_unapproved_regular_user_even_if_role_is_tampered()
    {
        var email = TestApp.UniqueEmail("nowy");
        var estateId = await app.EstateIdAsync("A");
        var client = app.CreateAnonymousClient();

        var response = await app.PostFormAsync(client, "/Account/Register", "/Account/Register", new Dictionary<string, string>
        {
            ["Input.EstateId"] = estateId.ToString(),
            ["Input.FirstName"] = "Jan",
            ["Input.LastName"] = "Testowy",
            ["Input.Address"] = "ul. Testowa 1",
            ["Input.Phone"] = "500100200",
            ["Input.Email"] = email,
            ["Input.Password"] = "Haslo1234!",
            ["Input.ConfirmPassword"] = "Haslo1234!",
            // próba podniesienia uprawnień – te pola nie powinny mieć żadnego znaczenia
            ["Input.Role"] = "Admin",
            ["Role"] = "Admin",
            ["Input.IsApproved"] = "true"
        });

        AssertRedirectsTo(response, "/Account/Login");
        var user = await app.FindUserAsync(email);
        Assert.NotNull(user);
        Assert.Equal(Roles.User, user!.Role);
        Assert.False(user.IsApproved);
        Assert.Equal(estateId, user.EstateId);
    }

    [Fact]
    public async Task Registration_rejects_an_already_used_email()
    {
        var email = TestApp.UniqueEmail();
        var estateId = await app.EstateIdAsync("A");
        await app.CreateUserAsync(email, estateId);

        var response = await app.PostFormAsync(app.CreateAnonymousClient(), "/Account/Register", "/Account/Register", new Dictionary<string, string>
        {
            ["Input.EstateId"] = estateId.ToString(),
            ["Input.FirstName"] = "Jan",
            ["Input.LastName"] = "Testowy",
            ["Input.Address"] = "ul. Testowa 1",
            ["Input.Phone"] = "500100200",
            ["Input.Email"] = email,
            ["Input.Password"] = "Haslo1234!",
            ["Input.ConfirmPassword"] = "Haslo1234!"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("już istnieje", await TestApp.ReadHtmlAsync(response));
    }

    // ---------- Izolacja osiedli ----------

    [Fact]
    public async Task User_sees_only_incidents_from_own_estate()
    {
        var a = await app.EstateIdAsync("A");
        var b = await app.EstateIdAsync("B");
        var emailA = TestApp.UniqueEmail();
        var userA = await app.CreateUserAsync(emailA, a);
        var userB = await app.CreateUserAsync(TestApp.UniqueEmail(), b);
        var titleA = TestApp.UniqueText("IncydentA");
        var titleB = TestApp.UniqueText("IncydentB");
        await app.CreateIncidentAsync(a, userA, titleA);
        await app.CreateIncidentAsync(b, userB, titleB);

        var client = await app.LoginAsync(emailA);
        var html = await app.GetHtmlAsync(client, "/Incidents");

        Assert.Contains(titleA, html);
        Assert.DoesNotContain(titleB, html);
    }

    [Fact]
    public async Task User_cannot_widen_the_board_to_other_estates_with_a_query_string()
    {
        var a = await app.EstateIdAsync("A");
        var b = await app.EstateIdAsync("B");
        var emailA = TestApp.UniqueEmail();
        await app.CreateUserAsync(emailA, a);
        var userB = await app.CreateUserAsync(TestApp.UniqueEmail(), b);
        var titleB = TestApp.UniqueText("IncydentB");
        await app.CreateIncidentAsync(b, userB, titleB);

        var client = await app.LoginAsync(emailA);
        var html = await app.GetHtmlAsync(client, $"/Incidents?EstateIds={b}");

        Assert.DoesNotContain(titleB, html);
    }

    [Fact]
    public async Task User_cannot_open_an_incident_from_another_estate()
    {
        var a = await app.EstateIdAsync("A");
        var b = await app.EstateIdAsync("B");
        var emailA = TestApp.UniqueEmail();
        await app.CreateUserAsync(emailA, a);
        var userB = await app.CreateUserAsync(TestApp.UniqueEmail(), b);
        var incidentB = await app.CreateIncidentAsync(b, userB, TestApp.UniqueText("IncydentB"));

        var client = await app.LoginAsync(emailA);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/Incidents/Details/{incidentB}")).StatusCode);
    }

    [Fact]
    public async Task Photos_are_only_available_to_the_same_estate_and_admins()
    {
        var a = await app.EstateIdAsync("A");
        var b = await app.EstateIdAsync("B");
        var emailA = TestApp.UniqueEmail();
        var emailB = TestApp.UniqueEmail();
        await app.CreateUserAsync(emailA, a);
        var userB = await app.CreateUserAsync(emailB, b);
        var incidentB = await app.CreateIncidentAsync(b, userB, TestApp.UniqueText("IncydentB"));
        var photoId = await app.CreatePhotoAsync(incidentB);

        AssertRedirectsTo(await app.CreateAnonymousClient().GetAsync($"/files/{photoId}"), "/Account/Login");
        AssertRedirectsTo(await (await app.LoginAsync(emailA)).GetAsync($"/files/{photoId}"), "/Account/AccessDenied");

        var own = await (await app.LoginAsync(emailB)).GetAsync($"/files/{photoId}");
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        Assert.Equal("image/png", own.Content.Headers.ContentType!.MediaType);

        var admin = await (await app.LoginAdminAsync()).GetAsync($"/files/{photoId}");
        Assert.Equal(HttpStatusCode.OK, admin.StatusCode);
    }

    // ---------- Uprawnienia administratora ----------

    [Theory]
    [InlineData("/Admin/Users")]
    [InlineData("/Admin/Estates")]
    [InlineData("/Admin/Workers")]
    [InlineData("/Admin/Stats")]
    public async Task Regular_user_cannot_open_admin_pages(string url)
    {
        var email = TestApp.UniqueEmail();
        await app.CreateUserAsync(email, await app.EstateIdAsync("A"));
        var client = await app.LoginAsync(email);

        AssertRedirectsTo(await client.GetAsync(url), "/Account/AccessDenied");
    }

    [Theory]
    [InlineData("Status", "newStatus=Resolved&comment=nie-powinno-przejsc")]
    [InlineData("Priority", "priority=Low")]
    [InlineData("AutoPriority", "")]
    [InlineData("Assign", "workerId=1")]
    [InlineData("AssignSuggested", "")]
    [InlineData("Comment", "text=komentarz")]
    [InlineData("Delete", "")]
    public async Task Regular_user_cannot_run_admin_actions_on_an_incident(string handler, string fields)
    {
        var a = await app.EstateIdAsync("A");
        var email = TestApp.UniqueEmail();
        var userId = await app.CreateUserAsync(email, a);
        var incidentId = await app.CreateIncidentAsync(a, userId, TestApp.UniqueText("MojeZgloszenie"));
        var client = await app.LoginAsync(email);

        var response = await app.PostFormAsync(client, "/Incidents/Create",
            $"/Incidents/Details/{incidentId}?handler={handler}", TestApp.Fields(fields));

        AssertRedirectsTo(response, "/Account/AccessDenied");
        var incident = await app.GetIncidentAsync(incidentId);
        Assert.NotNull(incident);
        Assert.Equal(IncidentStatus.Created, incident!.Status);
        Assert.Equal(IncidentPriority.Normal, incident.Priority);
        Assert.Null(incident.WorkerId);
        Assert.Empty(incident.Comments);
    }

    [Fact]
    public async Task Admin_can_approve_a_pending_account_and_the_user_can_then_log_in()
    {
        var email = TestApp.UniqueEmail();
        var userId = await app.CreateUserAsync(email, await app.EstateIdAsync("A"), approved: false);
        var admin = await app.LoginAdminAsync();

        var response = await app.PostFormAsync(admin, "/Incidents/Create", $"/Admin/Users?handler=Approve&id={userId}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.True((await app.FindUserAsync(email))!.IsApproved);
        await app.LoginAsync(email); // nie rzuca – logowanie się udaje
    }

    [Fact]
    public async Task Admin_can_block_a_user_who_then_cannot_log_in()
    {
        var email = TestApp.UniqueEmail();
        var userId = await app.CreateUserAsync(email, await app.EstateIdAsync("A"));
        var admin = await app.LoginAdminAsync();

        await app.PostFormAsync(admin, "/Incidents/Create", $"/Admin/Users?handler=Block&id={userId}");

        Assert.True((await app.FindUserAsync(email))!.IsBlocked);
        var attempt = await app.TryLoginAsync(email, TestApp.UserPassword);
        Assert.Contains("zablokowane", attempt.Html);
    }

    [Fact]
    public async Task Admin_deleting_a_user_also_removes_their_incidents()
    {
        var a = await app.EstateIdAsync("A");
        var email = TestApp.UniqueEmail();
        var userId = await app.CreateUserAsync(email, a);
        var incidentId = await app.CreateIncidentAsync(a, userId, TestApp.UniqueText("DoUsuniecia"));
        var admin = await app.LoginAdminAsync();

        await app.PostFormAsync(admin, "/Incidents/Create", $"/Admin/Users?handler=Delete&id={userId}");

        Assert.Null(await app.FindUserAsync(email));
        Assert.Null(await app.GetIncidentAsync(incidentId));
    }

    [Theory]
    [InlineData("Block")]
    [InlineData("Delete")]
    public async Task Admin_accounts_cannot_be_blocked_or_deleted(string handler)
    {
        var email = TestApp.UniqueEmail("admin2");
        var otherAdminId = await app.CreateUserAsync(email, await app.EstateIdAsync("A"), role: Roles.Admin);
        var admin = await app.LoginAdminAsync();

        var response = await app.PostFormAsync(admin, "/Incidents/Create", $"/Admin/Users?handler={handler}&id={otherAdminId}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var user = await app.FindUserAsync(email);
        Assert.NotNull(user);
        Assert.False(user!.IsBlocked);
    }
}
