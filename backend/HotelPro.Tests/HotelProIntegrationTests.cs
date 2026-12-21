using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HotelPro.Application.Features.Auth;
using HotelPro.Application.Features.Finance;
using HotelPro.Application.Features.HrInventory;
using HotelPro.Application.Features.Operations;
using HotelPro.Application.Features.Reservations;
using HotelPro.Domain.Enums;

namespace HotelPro.Tests;

public class HotelProIntegrationTests : IClassFixture<HotelProWebApplicationFactory>
{
    private readonly HotelProWebApplicationFactory _factory;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public HotelProIntegrationTests(HotelProWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<AuthResponse> LoginAsync(HttpClient client, string email, string password = "HotelPro@2026!")
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);
        Assert.NotNull(auth);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return auth;
    }

    [Fact]
    public async Task Auth_Login_RefreshRotation_ReuseDetection_And_Logout_Work()
    {
        var client = _factory.CreateClient();

        // Unauthenticated access blocked
        var unauthRes = await client.GetAsync("/api/dashboard/summary");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthRes.StatusCode);

        // Invalid credentials
        var badLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("superadmin@hotelpro.com", "WrongPass1!"));
        Assert.Equal(HttpStatusCode.Unauthorized, badLogin.StatusCode);

        // Valid login
        var auth1 = await LoginAsync(client, "superadmin@hotelpro.com");
        Assert.NotEmpty(auth1.AccessToken);
        Assert.NotEmpty(auth1.RefreshToken);

        // Refresh Token Rotation
        var refreshRes = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequest(auth1.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, refreshRes.StatusCode);
        var auth2 = await refreshRes.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);
        Assert.NotNull(auth2);
        Assert.NotEqual(auth1.RefreshToken, auth2.RefreshToken);

        // Refresh Token Reuse Detection: replaying auth1.RefreshToken must fail and revoke family
        var reuseRes = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequest(auth1.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, reuseRes.StatusCode);

        // Family is now revoked, so auth2.RefreshToken must also be rejected
        var familyRevokedRes = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequest(auth2.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, familyRevokedRes.StatusCode);
    }

    [Fact]
    public async Task Authorization_Enforces_RBAC_Permissions_Across_Roles()
    {
        var hkClient = _factory.CreateClient();
        await LoginAsync(hkClient, "hk.staff@hotelpro.com");

        // HousekeepingStaff can view housekeeping
        var hkRes = await hkClient.GetAsync("/api/housekeeping");
        Assert.Equal(HttpStatusCode.OK, hkRes.StatusCode);

        // HousekeepingStaff cannot view users or invoices
        Assert.Equal(HttpStatusCode.Forbidden, (await hkClient.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await hkClient.GetAsync("/api/billing/invoices")).StatusCode);

        // Receptionist can view reservations & guests, but cannot reverse payments
        var recClient = _factory.CreateClient();
        await LoginAsync(recClient, "reception@hotelpro.com");
        Assert.Equal(HttpStatusCode.OK, (await recClient.GetAsync("/api/reservations")).StatusCode);
        var revRes = await recClient.PostAsJsonAsync("/api/billing/payments/1/reverse", new ReversePaymentRequest("Test"));
        Assert.Equal(HttpStatusCode.Forbidden, revRes.StatusCode);
    }

    [Fact]
    public async Task Reservations_Prevent_DoubleBooking_And_Calculate_DynamicPricing()
    {
        var client = _factory.CreateClient();
        await LoginAsync(client, "reception@hotelpro.com");

        var checkIn = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(20));
        var checkOut = checkIn.AddDays(3);

        // Find available rooms
        var availRes = await client.GetFromJsonAsync<List<JsonElement>>($"/api/rooms/available?checkIn={checkIn:yyyy-MM-dd}&checkOut={checkOut:yyyy-MM-dd}");
        Assert.NotNull(availRes);
        Assert.NotEmpty(availRes);
        var roomId = availRes[0].GetProperty("id").GetInt32();

        // Create first reservation
        var createReq = new CreateReservationRequest(1, [roomId], checkIn, checkOut, 2, 0, null, "Test booking", null);
        var res1 = await client.PostAsJsonAsync("/api/reservations", createReq);
        Assert.Equal(HttpStatusCode.Created, res1.StatusCode);
        var created = await res1.Content.ReadFromJsonAsync<ReservationDto>(JsonOpts);
        Assert.NotNull(created);
        Assert.True(created.TotalAmount > 0);

        // Attempt double-booking on overlapping dates -> 409 Conflict
        var overlapReq = new CreateReservationRequest(2, [roomId], checkIn.AddDays(1), checkOut.AddDays(1), 1, 0, null, "Overlap", null);
        var overlapRes = await client.PostAsJsonAsync("/api/reservations", overlapReq);
        Assert.Equal(HttpStatusCode.Conflict, overlapRes.StatusCode);

        // Cancel reservation
        var cancelRes = await client.PostAsJsonAsync($"/api/reservations/{created.Id}/cancel", new CancelReservationRequest("Guest changed plans"));
        Assert.Equal(HttpStatusCode.OK, cancelRes.StatusCode);
    }

    [Fact]
    public async Task Billing_IdempotencyKey_And_PaymentReversal_Work()
    {
        var client = _factory.CreateClient();
        await LoginAsync(client, "accountant@hotelpro.com");

        // Record payment with IdempotencyKey on seeded invoice 1 (total 644, paid 300, balance 344)
        var idempKey = $"TEST-IDEMP-{Guid.NewGuid():N}";
        var payReq = new RecordPaymentRequest(1, 100m, PaymentMethod.Card, idempKey, "REF-100", "Partial");

        var p1 = await client.PostAsJsonAsync("/api/billing/payments", payReq);
        Assert.Equal(HttpStatusCode.OK, p1.StatusCode);
        var pay1 = await p1.Content.ReadFromJsonAsync<PaymentDto>(JsonOpts);

        // Replay same IdempotencyKey -> returns exact same payment, no duplicate!
        var p2 = await client.PostAsJsonAsync("/api/billing/payments", payReq);
        Assert.Equal(HttpStatusCode.OK, p2.StatusCode);
        var pay2 = await p2.Content.ReadFromJsonAsync<PaymentDto>(JsonOpts);
        Assert.Equal(pay1!.Id, pay2!.Id);

        // Reverse payment
        var revRes = await client.PostAsJsonAsync($"/api/billing/payments/{pay1.Id}/reverse", new ReversePaymentRequest("Duplicate charge"));
        Assert.Equal(HttpStatusCode.OK, revRes.StatusCode);
        var reversed = await revRes.Content.ReadFromJsonAsync<PaymentDto>(JsonOpts);
        Assert.True(reversed!.IsReversed);
    }

    [Fact]
    public async Task Inventory_Prevents_NegativeStock_And_Receives_PurchaseOrders()
    {
        var client = _factory.CreateClient();
        await LoginAsync(client, "manager@hotelpro.com");

        // Attempt to withdraw 99999 units from item 1 -> 422 BusinessRuleException
        var badTx = await client.PostAsJsonAsync("/api/inventory/transactions",
            new RecordStockTransactionRequest(1, StockTransactionType.Usage, 99999m, "TEST", "Too much"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, badTx.StatusCode);

        // Create and receive Purchase Order
        var poReq = new CreatePurchaseOrderRequest(1, DateOnly.FromDateTime(DateTime.UtcNow), null, "Restock",
            [new CreatePurchaseOrderItemRequest(1, 10m, 12m)]);
        var poRes = await client.PostAsJsonAsync("/api/inventory/purchase-orders", poReq);
        Assert.Equal(HttpStatusCode.OK, poRes.StatusCode);
        var po = await poRes.Content.ReadFromJsonAsync<PurchaseOrderDto>(JsonOpts);

        var recRes = await client.PostAsync($"/api/inventory/purchase-orders/{po!.Id}/receive", null);
        Assert.Equal(HttpStatusCode.OK, recRes.StatusCode);
        var receivedPo = await recRes.Content.ReadFromJsonAsync<PurchaseOrderDto>(JsonOpts);
        Assert.Equal(PurchaseOrderStatus.Received, receivedPo!.Status);
    }

    [Fact]
    public async Task Dashboard_And_Reports_Return_Real_Data_And_Csv()
    {
        var client = _factory.CreateClient();
        await LoginAsync(client, "manager@hotelpro.com");

        var dashRes = await client.GetAsync("/api/dashboard/summary");
        Assert.Equal(HttpStatusCode.OK, dashRes.StatusCode);

        var repRes = await client.GetAsync("/api/reports/occupancy");
        Assert.Equal(HttpStatusCode.OK, repRes.StatusCode);

        var csvRes = await client.GetAsync("/api/reports/occupancy/export");
        Assert.Equal(HttpStatusCode.OK, csvRes.StatusCode);
        Assert.Equal("text/csv", csvRes.Content.Headers.ContentType?.MediaType);
    }
}
