using System.Net;
using System.Text.Json;
using HousingManagement.Models;

namespace HousingManagement.Tests.Integration;

/// <summary>Zgłaszanie incydentów, zmiana statusów (wymóg komentarza), przypisywanie pracowników.</summary>
[Collection("Integration")]
public class IncidentWorkflowTests(TestApp app)
{
    private static int IdFromLocation(HttpResponseMessage r) =>
        int.Parse(r.Headers.Location!.ToString().Split('/').Last().Split('?')[0]);

    private async Task<(HttpClient Client, int UserId, int EstateId)> NewUserAsync(string suffix = "A")
    {
        var estate = await app.EstateIdAsync(suffix);
        var email = TestApp.UniqueEmail();
        var id = await app.CreateUserAsync(email, estate);
        return (await app.LoginAsync(email), id, estate);
    }

    private Task<HttpResponseMessage> StatusAsync(HttpClient admin, int incidentId, string status, string comment) =>
        app.PostFormAsync(admin, "/Incidents/Create", $"/Incidents/Details/{incidentId}?handler=Status",
            new Dictionary<string, string> { ["newStatus"] = status, ["comment"] = comment });

    // ---------- Tworzenie zgłoszenia i priorytet ----------

    [Theory]
    [InlineData("Wyciek gazu na klatce", "Czuć silny zapach gazu", IncidentPriority.Critical)]
    [InlineData("Graffiti na elewacji", "Ktoś pomalował ścianę sprayem", IncidentPriority.Low)]
    [InlineData("Przepalona żarówka", "Nie działa oświetlenie na korytarzu", IncidentPriority.Normal)]
    public async Task Creating_an_incident_sets_priority_automatically(string title, string description, IncidentPriority expected)
    {
        var (client, userId, estateId) = await NewUserAsync();
        var uniqueTitle = $"{title} {TestApp.UniqueText("t")}";

        var response = await app.PostFormAsync(client, "/Incidents/Create", "/Incidents/Create", new Dictionary<string, string>
        {
            ["Input.Title"] = uniqueTitle,
            ["Input.Description"] = description,
            ["Input.Address"] = "ul. Testowa 5",
            ["Input.Location"] = "klatka B"
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var incident = await app.GetIncidentAsync(IdFromLocation(response));
        Assert.NotNull(incident);
        Assert.Equal(expected, incident!.Priority);
        Assert.True(incident.PriorityIsAuto);
        Assert.Equal(IncidentStatus.Created, incident.Status);
        Assert.Equal(userId, incident.ReporterId);
        Assert.Equal(estateId, incident.EstateId);
    }

    [Fact]
    public async Task Creating_an_incident_without_required_fields_is_rejected()
    {
        var (client, _, _) = await NewUserAsync();

        var response = await app.PostFormAsync(client, "/Incidents/Create", "/Incidents/Create", new Dictionary<string, string>
        {
            ["Input.Title"] = "",
            ["Input.Description"] = "",
            ["Input.Address"] = "",
            ["Input.Location"] = ""
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Podaj tytuł", await TestApp.ReadHtmlAsync(response));
    }

    [Fact]
    public async Task Post_without_antiforgery_token_is_rejected()
    {
        var (client, _, _) = await NewUserAsync();

        var response = await client.PostAsync("/Incidents/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Title"] = "Bez tokenu",
            ["Input.Description"] = "x",
            ["Input.Address"] = "x",
            ["Input.Location"] = "x"
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- Podgląd: priorytet i duplikaty ----------

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;

    [Fact]
    public async Task Preview_suggests_priority_and_finds_duplicates_in_own_estate_only()
    {
        var (client, userId, estateId) = await NewUserAsync("A");
        var otherEstate = await app.EstateIdAsync("B");
        var otherUser = await app.CreateUserAsync(TestApp.UniqueEmail(), otherEstate);
        var address = "ul. Duplikatowa " + TestApp.UniqueText("n");

        var sameEstate = await app.CreateIncidentAsync(estateId, userId, "Zepsuta winda w bloku", "x", address, "winda przy wejściu");
        await app.CreateIncidentAsync(otherEstate, otherUser, "Zepsuta winda w bloku", "x", address, "winda przy wejściu");
        await app.CreateIncidentAsync(estateId, userId, "Zepsuta winda w bloku", "x", address, "winda przy wejściu",
            status: IncidentStatus.Resolved);

        var url = "/Incidents/Create?handler=Preview&title=" + Uri.EscapeDataString("Zepsuta winda") +
                  "&description=" + Uri.EscapeDataString("Winda nie działa") +
                  "&address=" + Uri.EscapeDataString(address) +
                  "&location=" + Uri.EscapeDataString("winda przy wejściu");
        var json = await ReadJsonAsync(await client.GetAsync(url));

        var ids = json.GetProperty("duplicates").EnumerateArray().Select(d => d.GetProperty("id").GetInt32()).ToList();
        Assert.Equal(new[] { sameEstate }, ids); // ani inne osiedle, ani zamknięte
    }

    [Fact]
    public async Task Preview_marks_a_gas_leak_as_critical()
    {
        var (client, _, _) = await NewUserAsync();

        var json = await ReadJsonAsync(await client.GetAsync(
            "/Incidents/Create?handler=Preview&title=" + Uri.EscapeDataString("Wyciek gazu") +
            "&description=" + Uri.EscapeDataString("zapach gazu w piwnicy")));

        Assert.Equal("Critical", json.GetProperty("priority").GetString());
    }

    // ---------- Statusy i wymóg komentarza ----------

    [Theory]
    [InlineData("Resolved")]
    [InlineData("Cancelled")]
    public async Task Closing_an_incident_requires_a_comment(string status)
    {
        var (_, userId, estateId) = await NewUserAsync();
        var incidentId = await app.CreateIncidentAsync(estateId, userId, TestApp.UniqueText("Zamykane"));
        var admin = await app.LoginAdminAsync();

        foreach (var comment in new[] { "", "   " })
        {
            var response = await StatusAsync(admin, incidentId, status, comment);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        var incident = await app.GetIncidentAsync(incidentId);
        Assert.Equal(IncidentStatus.Created, incident!.Status);
        Assert.Empty(incident.Comments);
    }

    [Theory]
    [InlineData("Resolved", IncidentStatus.Resolved)]
    [InlineData("Cancelled", IncidentStatus.Cancelled)]
    public async Task Closing_an_incident_with_a_comment_succeeds_and_saves_the_comment(string status, IncidentStatus expected)
    {
        var (_, userId, estateId) = await NewUserAsync();
        var incidentId = await app.CreateIncidentAsync(estateId, userId, TestApp.UniqueText("Zamykane"));
        var admin = await app.LoginAdminAsync();

        var response = await StatusAsync(admin, incidentId, status, "Usterka usunięta przez konserwatora");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var incident = await app.GetIncidentAsync(incidentId);
        Assert.Equal(expected, incident!.Status);
        var comment = Assert.Single(incident.Comments);
        Assert.Equal("Usterka usunięta przez konserwatora", comment.Text);
    }

    [Fact]
    public async Task Moving_to_in_progress_does_not_require_a_comment()
    {
        var (_, userId, estateId) = await NewUserAsync();
        var incidentId = await app.CreateIncidentAsync(estateId, userId, TestApp.UniqueText("WToku"));
        var admin = await app.LoginAdminAsync();

        await StatusAsync(admin, incidentId, "InProgress", "");

        var incident = await app.GetIncidentAsync(incidentId);
        Assert.Equal(IncidentStatus.InProgress, incident!.Status);
        Assert.Empty(incident.Comments);
    }

    [Fact]
    public async Task Rejected_status_change_shows_an_error_on_the_details_page()
    {
        var (_, userId, estateId) = await NewUserAsync();
        var incidentId = await app.CreateIncidentAsync(estateId, userId, TestApp.UniqueText("Blad"));
        var admin = await app.LoginAdminAsync();

        await StatusAsync(admin, incidentId, "Resolved", "");
        var html = await app.GetHtmlAsync(admin, $"/Incidents/Details/{incidentId}");

        Assert.Contains("komentarz", html, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Pracownicy ----------

    [Fact]
    public async Task Admin_can_assign_and_unassign_a_worker()
    {
        var (_, userId, estateId) = await NewUserAsync();
        var incidentId = await app.CreateIncidentAsync(estateId, userId, TestApp.UniqueText("Przypisanie"));
        var workerId = await app.CreateWorkerAsync("Adam", "Nowak", WorkerSpecialty.General);
        var admin = await app.LoginAdminAsync();

        await app.PostFormAsync(admin, "/Incidents/Create", $"/Incidents/Details/{incidentId}?handler=Assign",
            new Dictionary<string, string> { ["workerId"] = workerId.ToString() });
        Assert.Equal(workerId, (await app.GetIncidentAsync(incidentId))!.WorkerId);

        await app.PostFormAsync(admin, "/Incidents/Create", $"/Incidents/Details/{incidentId}?handler=Assign");
        Assert.Null((await app.GetIncidentAsync(incidentId))!.WorkerId);
    }

    [Fact]
    public async Task Suggested_worker_is_the_matching_specialist_with_the_fewest_open_incidents()
    {
        await app.ResetWorkersAsync();
        var (_, userId, estateId) = await NewUserAsync();
        var busy = await app.CreateWorkerAsync("Piotr", "Zajęty", WorkerSpecialty.Plumber);
        var free = await app.CreateWorkerAsync("Zenon", "Wolny", WorkerSpecialty.Plumber);
        await app.CreateWorkerAsync("Ela", "Elektryk", WorkerSpecialty.Electrician);
        await app.CreateIncidentAsync(estateId, userId, TestApp.UniqueText("Zajmuje"), workerId: busy);
        var incidentId = await app.CreateIncidentAsync(estateId, userId, "Cieknie rura w łazience",
            "Woda kapie z rury pod zlewem");
        var admin = await app.LoginAdminAsync();

        await app.PostFormAsync(admin, "/Incidents/Create", $"/Incidents/Details/{incidentId}?handler=AssignSuggested");

        Assert.Equal(free, (await app.GetIncidentAsync(incidentId))!.WorkerId);
    }

    [Fact]
    public async Task Assigning_a_suggested_worker_without_any_workers_leaves_the_incident_unassigned()
    {
        await app.ResetWorkersAsync();
        var (_, userId, estateId) = await NewUserAsync();
        var incidentId = await app.CreateIncidentAsync(estateId, userId, TestApp.UniqueText("BezPracownikow"));
        var admin = await app.LoginAdminAsync();

        var response = await app.PostFormAsync(admin, "/Incidents/Create", $"/Incidents/Details/{incidentId}?handler=AssignSuggested");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Null((await app.GetIncidentAsync(incidentId))!.WorkerId);
    }

    // ---------- Priorytet ręczny / automatyczny ----------

    [Fact]
    public async Task Admin_can_override_priority_and_restore_the_automatic_one()
    {
        var (_, userId, estateId) = await NewUserAsync();
        var incidentId = await app.CreateIncidentAsync(estateId, userId, "Graffiti na ścianie", "Ktoś pomalował sprayem");
        var admin = await app.LoginAdminAsync();

        await app.PostFormAsync(admin, "/Incidents/Create", $"/Incidents/Details/{incidentId}?handler=Priority",
            new Dictionary<string, string> { ["priority"] = "High" });
        var manual = await app.GetIncidentAsync(incidentId);
        Assert.Equal(IncidentPriority.High, manual!.Priority);
        Assert.False(manual.PriorityIsAuto);

        await app.PostFormAsync(admin, "/Incidents/Create", $"/Incidents/Details/{incidentId}?handler=AutoPriority");
        var auto = await app.GetIncidentAsync(incidentId);
        Assert.Equal(IncidentPriority.Low, auto!.Priority);
        Assert.True(auto.PriorityIsAuto);
    }

    [Fact]
    public async Task Admin_can_delete_an_incident()
    {
        var (_, userId, estateId) = await NewUserAsync();
        var incidentId = await app.CreateIncidentAsync(estateId, userId, TestApp.UniqueText("Usun"));
        var admin = await app.LoginAdminAsync();

        await app.PostFormAsync(admin, "/Incidents/Create", $"/Incidents/Details/{incidentId}?handler=Delete");

        Assert.Null(await app.GetIncidentAsync(incidentId));
    }
}
