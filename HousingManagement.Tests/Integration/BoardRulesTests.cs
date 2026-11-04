using System.Net;
using HousingManagement.Models;

namespace HousingManagement.Tests.Integration;

/// <summary>Tablica zgłoszeń: SLA (terminy), awarie zbiorcze, filtr osiedli, statystyki.</summary>
[Collection("Integration")]
public class BoardRulesTests(TestApp app)
{
    private async Task<(int UserId, int EstateId, string Email)> NewUserAsync(string suffix = "A")
    {
        var estate = await app.EstateIdAsync(suffix);
        var email = TestApp.UniqueEmail();
        return (await app.CreateUserAsync(email, estate), estate, email);
    }

    // ---------- SLA ----------

    [Fact]
    public async Task Overdue_filter_lists_only_incidents_past_their_deadline()
    {
        var (userId, estateId, _) = await NewUserAsync();
        var late = TestApp.UniqueText("Spoznione");
        var fresh = TestApp.UniqueText("Swieze");
        var closed = TestApp.UniqueText("Zamkniete");
        await app.CreateIncidentAsync(estateId, userId, late, createdAt: DateTime.UtcNow.AddDays(-30));
        await app.CreateIncidentAsync(estateId, userId, fresh, createdAt: DateTime.UtcNow.AddMinutes(-5));
        await app.CreateIncidentAsync(estateId, userId, closed, createdAt: DateTime.UtcNow.AddDays(-30),
            status: IncidentStatus.Resolved);
        var admin = await app.LoginAdminAsync();

        var html = await app.GetHtmlAsync(admin, "/Incidents?Overdue=true");

        Assert.Contains(late, html);
        Assert.DoesNotContain(fresh, html);
        Assert.DoesNotContain(closed, html);
    }

    [Fact]
    public async Task Board_shows_remaining_time_for_fresh_and_overdue_tickets()
    {
        var (userId, estateId, email) = await NewUserAsync();
        var late = TestApp.UniqueText("Spoznione");
        var fresh = TestApp.UniqueText("Swieze");
        await app.CreateIncidentAsync(estateId, userId, late, createdAt: DateTime.UtcNow.AddDays(-30));
        await app.CreateIncidentAsync(estateId, userId, fresh, createdAt: DateTime.UtcNow.AddMinutes(-5));
        var client = await app.LoginAsync(email);

        var html = await app.GetHtmlAsync(client, "/Incidents");

        Assert.Contains("Termin przekroczony o", html);
        Assert.Contains("na rozwiązanie", html);
    }

    // ---------- Awarie zbiorcze ----------

    private async Task<(string Address, int Estate, int UserId, int[] Ids)> CreateOutageAsync(int count = 3)
    {
        var (userId, estateId, _) = await NewUserAsync();
        var address = "ul. Awaryjna " + TestApp.UniqueText("a");
        var ids = new List<int>();
        for (var i = 0; i < count; i++)
            ids.Add(await app.CreateIncidentAsync(estateId, userId, $"Brak prądu w mieszkaniu {i}",
                "Nie ma prądu od rana", address, $"mieszkanie {i}"));
        return (address, estateId, userId, ids.ToArray());
    }

    [Fact]
    public async Task Three_power_outage_reports_from_one_address_are_flagged_as_a_mass_outage_and_escalated()
    {
        var (_, estateId, _, ids) = await CreateOutageAsync();
        var admin = await app.LoginAdminAsync();

        var details = await app.GetHtmlAsync(admin, $"/Incidents/Details/{ids[0]}");
        var board = await app.GetHtmlAsync(admin, "/Incidents");

        Assert.Contains("Awaria zbiorcza", details);
        Assert.Contains("Awaria zbiorcza", board);
        Assert.Contains("Wykryto awarie zbiorcze", board);
    }

    [Fact]
    public async Task Two_reports_are_not_enough_for_a_mass_outage()
    {
        var (_, _, _, ids) = await CreateOutageAsync(2);
        var admin = await app.LoginAdminAsync();

        var details = await app.GetHtmlAsync(admin, $"/Incidents/Details/{ids[0]}");

        Assert.DoesNotContain("⚠ Awaria zbiorcza", details);
    }

    [Fact]
    public async Task Outage_banner_is_visible_only_to_admins()
    {
        var (_, estateId, _, _) = await CreateOutageAsync();
        var email = TestApp.UniqueEmail();
        await app.CreateUserAsync(email, estateId);
        var user = await app.LoginAsync(email);

        var board = await app.GetHtmlAsync(user, "/Incidents");

        Assert.DoesNotContain("Wykryto awarie zbiorcze", board);
    }

    // ---------- Filtr osiedli (admin) ----------

    [Fact]
    public async Task Admin_can_filter_the_board_by_several_estates()
    {
        var a = await app.EstateIdAsync("A");
        var b = await app.EstateIdAsync("B");
        var c = await app.EstateIdAsync("C");
        var userA = await app.CreateUserAsync(TestApp.UniqueEmail(), a);
        var userB = await app.CreateUserAsync(TestApp.UniqueEmail(), b);
        var userC = await app.CreateUserAsync(TestApp.UniqueEmail(), c);
        var titleA = TestApp.UniqueText("FiltrA");
        var titleB = TestApp.UniqueText("FiltrB");
        var titleC = TestApp.UniqueText("FiltrC");
        await app.CreateIncidentAsync(a, userA, titleA);
        await app.CreateIncidentAsync(b, userB, titleB);
        await app.CreateIncidentAsync(c, userC, titleC);
        var admin = await app.LoginAdminAsync();

        var html = await app.GetHtmlAsync(admin, $"/Incidents?EstateIds={a}&EstateIds={c}");

        Assert.Contains(titleA, html);
        Assert.Contains(titleC, html);
        Assert.DoesNotContain(titleB, html);
    }

    // ---------- Statystyki ----------

    [Fact]
    public async Task Stats_page_shows_sla_and_outage_cards_to_admins()
    {
        await CreateOutageAsync();
        var admin = await app.LoginAdminAsync();

        var response = await admin.GetAsync("/Admin/Stats");
        var html = await TestApp.ReadHtmlAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Po terminie", html);
        Assert.Contains("Awarie zbiorcze", html);
    }

    // ---------- Osiedle użytkownika na tablicy ----------

    [Fact]
    public async Task Board_shows_the_users_own_estate_name()
    {
        var (_, _, email) = await NewUserAsync("B");
        var client = await app.LoginAsync(email);

        var html = await app.GetHtmlAsync(client, "/Incidents");

        Assert.Contains("Osiedle Testowe B", html);
        Assert.DoesNotContain("Osiedle Testowe A", html);
    }
}
