using HotelPro.Domain.Constants;
using HotelPro.Domain.Entities.Finance;
using HotelPro.Domain.Entities.Hotel;
using HotelPro.Domain.Entities.HrInventory;
using HotelPro.Domain.Entities.Identity;
using HotelPro.Domain.Entities.Notifications;
using HotelPro.Domain.Entities.Operations;
using HotelPro.Domain.Entities.Reservations;
using HotelPro.Domain.Enums;
using HotelPro.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HotelPro.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task SeedAsync(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        bool isDevelopment)
    {
        if (!isDevelopment) return;

        // 1. Seed Roles
        foreach (var roleName in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole
                {
                    Name = roleName,
                    Description = $"{roleName} role"
                });
            }
        }

        // 2. Seed Permissions
        var existingCodes = await dbContext.Permissions.Select(p => p.Code).ToListAsync();
        var missingPermissions = PermissionsCatalog.All
            .Where(p => !existingCodes.Contains(p.Code))
            .Select(p => new Permission { Code = p.Code, Module = p.Module, Description = p.Description })
            .ToList();

        if (missingPermissions.Count > 0)
        {
            dbContext.Permissions.AddRange(missingPermissions);
            await dbContext.SaveChangesAsync();
        }

        // 3. Seed RolePermissions (idempotent)
        if (!await dbContext.RolePermissions.AnyAsync())
        {
            var allPerms = await dbContext.Permissions.ToDictionaryAsync(p => p.Code, p => p.Id);
            var roles = await dbContext.Roles.ToDictionaryAsync(r => r.Name!, r => r.Id);

            void Assign(string roleName, IEnumerable<string> codes)
            {
                if (!roles.TryGetValue(roleName, out var roleId)) return;
                foreach (var code in codes.Distinct())
                {
                    if (allPerms.TryGetValue(code, out var permId))
                    {
                        dbContext.RolePermissions.Add(new RolePermission { RoleId = roleId, PermissionId = permId });
                    }
                }
            }

            Assign(RoleNames.SuperAdmin, allPerms.Keys);

            Assign(RoleNames.HotelManager, allPerms.Keys.Where(c => c != PermissionsCatalog.Users.ManagePermissions));

            Assign(RoleNames.Receptionist, [
                PermissionsCatalog.Dashboard.View, PermissionsCatalog.Rooms.View, PermissionsCatalog.RoomTypes.View,
                PermissionsCatalog.Guests.View, PermissionsCatalog.Guests.Create, PermissionsCatalog.Guests.Update, PermissionsCatalog.Guests.ViewSensitive,
                PermissionsCatalog.Pricing.View, PermissionsCatalog.Reservations.View, PermissionsCatalog.Reservations.Create,
                PermissionsCatalog.Reservations.Update, PermissionsCatalog.Reservations.Cancel, PermissionsCatalog.Reservations.CheckIn, PermissionsCatalog.Reservations.CheckOut,
                PermissionsCatalog.GuestServices.View, PermissionsCatalog.GuestServices.Create, PermissionsCatalog.Housekeeping.View,
                PermissionsCatalog.Maintenance.View, PermissionsCatalog.Maintenance.Create,
                PermissionsCatalog.Invoices.View, PermissionsCatalog.Payments.View, PermissionsCatalog.Payments.ManagePayments,
                PermissionsCatalog.Notifications.View
            ]);

            Assign(RoleNames.Accountant, [
                PermissionsCatalog.Dashboard.View, PermissionsCatalog.Dashboard.ViewFinance,
                PermissionsCatalog.Reservations.View, PermissionsCatalog.Guests.View,
                PermissionsCatalog.Invoices.View, PermissionsCatalog.Invoices.Create, PermissionsCatalog.Invoices.Update, PermissionsCatalog.Invoices.Cancel,
                PermissionsCatalog.Payments.View, PermissionsCatalog.Payments.ManagePayments, PermissionsCatalog.Payments.ReversePayments,
                PermissionsCatalog.Expenses.View, PermissionsCatalog.Expenses.Create, PermissionsCatalog.Expenses.Update, PermissionsCatalog.Expenses.Approve,
                PermissionsCatalog.Reports.ViewReports, PermissionsCatalog.Reports.ExportReports,
                PermissionsCatalog.Notifications.View
            ]);

            Assign(RoleNames.HousekeepingSupervisor, [
                PermissionsCatalog.Dashboard.View, PermissionsCatalog.Rooms.View, PermissionsCatalog.Rooms.ManageStatus,
                PermissionsCatalog.Housekeeping.View, PermissionsCatalog.Housekeeping.Create, PermissionsCatalog.Housekeeping.Update,
                PermissionsCatalog.Housekeeping.Assign, PermissionsCatalog.Housekeeping.Cancel,
                PermissionsCatalog.Maintenance.Create, PermissionsCatalog.Notifications.View
            ]);

            Assign(RoleNames.HousekeepingStaff, [
                PermissionsCatalog.Dashboard.View, PermissionsCatalog.Rooms.View,
                PermissionsCatalog.Housekeeping.View, PermissionsCatalog.Housekeeping.Update,
                PermissionsCatalog.Notifications.View
            ]);

            Assign(RoleNames.MaintenanceManager, [
                PermissionsCatalog.Dashboard.View, PermissionsCatalog.Rooms.View, PermissionsCatalog.Rooms.ManageStatus,
                PermissionsCatalog.Maintenance.View, PermissionsCatalog.Maintenance.Create, PermissionsCatalog.Maintenance.Update,
                PermissionsCatalog.Maintenance.Assign, PermissionsCatalog.Maintenance.Approve,
                PermissionsCatalog.Notifications.View
            ]);

            Assign(RoleNames.MaintenanceTechnician, [
                PermissionsCatalog.Dashboard.View, PermissionsCatalog.Rooms.View,
                PermissionsCatalog.Maintenance.View, PermissionsCatalog.Maintenance.Update,
                PermissionsCatalog.Notifications.View
            ]);

            Assign(RoleNames.ServiceStaff, [
                PermissionsCatalog.Dashboard.View, PermissionsCatalog.Rooms.View,
                PermissionsCatalog.GuestServices.View, PermissionsCatalog.GuestServices.Update,
                PermissionsCatalog.Notifications.View
            ]);

            await dbContext.SaveChangesAsync();
        }

        // 4. Seed Demo Users (one per role)
        var demoUsers = new (string Email, string FullName, string Role)[]
        {
            ("superadmin@hotelpro.com", "System Super Admin", RoleNames.SuperAdmin),
            ("manager@hotelpro.com", "Sarah Al-Mansoor (Manager)", RoleNames.HotelManager),
            ("reception@hotelpro.com", "Omar Hassan (Receptionist)", RoleNames.Receptionist),
            ("accountant@hotelpro.com", "Nadia Karim (Accountant)", RoleNames.Accountant),
            ("hk.supervisor@hotelpro.com", "Layla Mahmoud (HK Supervisor)", RoleNames.HousekeepingSupervisor),
            ("hk.staff@hotelpro.com", "Amina Ali (HK Staff)", RoleNames.HousekeepingStaff),
            ("maint.manager@hotelpro.com", "Tariq Saleh (Maint. Manager)", RoleNames.MaintenanceManager),
            ("maint.tech@hotelpro.com", "Khaled Nasser (Technician)", RoleNames.MaintenanceTechnician),
            ("service@hotelpro.com", "Youssef Adel (Service Staff)", RoleNames.ServiceStaff)
        };

        foreach (var (email, fullName, role) in demoUsers)
        {
            if (await userManager.FindByEmailAsync(email) is null)
            {
                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true,
                    IsActive = true
                };
                var res = await userManager.CreateAsync(user, "HotelPro@2026!");
                if (res.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, role);
                }
            }
        }

        // 5. Seed Hotel Base Setup if empty
        if (!await dbContext.RoomTypes.AnyAsync())
        {
            dbContext.HotelSettings.Add(new HotelSettings
            {
                HotelName = "HotelPro Grand Palace",
                Address = "100 Corniche Boulevard",
                City = "Riyadh",
                Country = "Saudi Arabia",
                Phone = "+966 11 555 0100",
                Email = "concierge@hotelpro.com",
                CurrencyCode = "USD",
                CurrencySymbol = "$",
                TaxRatePercentage = 15.00m
            });

            var standard = new RoomType { Name = "Standard King", Code = "STD", MaxAdults = 2, MaxChildren = 1, BasePricePerNight = 140m, AreaSqm = 28m, Description = "Comfortable king room with city view" };
            var deluxe = new RoomType { Name = "Deluxe Twin", Code = "DLX", MaxAdults = 3, MaxChildren = 1, BasePricePerNight = 210m, AreaSqm = 38m, Description = "Spacious deluxe room with balcony" };
            var executive = new RoomType { Name = "Executive Suite", Code = "EXEC", MaxAdults = 3, MaxChildren = 2, BasePricePerNight = 350m, AreaSqm = 58m, Description = "Executive suite with lounge access" };
            var presidential = new RoomType { Name = "Presidential Suite", Code = "PRES", MaxAdults = 4, MaxChildren = 2, BasePricePerNight = 680m, AreaSqm = 110m, Description = "Luxury panoramic penthouse suite" };

            dbContext.RoomTypes.AddRange(standard, deluxe, executive, presidential);
            await dbContext.SaveChangesAsync();

            var rooms = new List<Room>();
            for (var floor = 1; floor <= 4; floor++)
            {
                for (var num = 1; num <= 5; num++)
                {
                    var roomNum = $"{floor}0{num}";
                    var rt = floor switch { 1 => standard, 2 => deluxe, 3 => executive, _ => presidential };
                    var status = (floor == 1 && num <= 3) || (floor == 2 && num == 1) || (floor == 3 && num == 1)
                        ? RoomStatus.Occupied
                        : (floor == 1 && num == 4) || (floor == 2 && num == 2)
                            ? RoomStatus.Cleaning
                            : (floor == 2 && num == 3) || (floor == 4 && num == 1)
                                ? RoomStatus.Reserved
                                : (floor == 3 && num == 5)
                                    ? RoomStatus.Maintenance
                                    : (floor == 1 && num == 5)
                                        ? RoomStatus.OutOfService
                                        : RoomStatus.Available;

                    var room = new Room
                    {
                        RoomNumber = roomNum,
                        Floor = floor,
                        RoomTypeId = rt.Id,
                        Capacity = rt.MaxAdults,
                        BasePrice = rt.BasePricePerNight,
                        Status = status,
                        Description = rt.Description
                    };
                    room.Amenities.Add(new RoomAmenity { Name = "Wi-Fi" });
                    room.Amenities.Add(new RoomAmenity { Name = "Smart TV" });
                    if (floor >= 2) room.Amenities.Add(new RoomAmenity { Name = "Minibar" });
                    if (floor >= 3) room.Amenities.Add(new RoomAmenity { Name = "Balcony" });
                    rooms.Add(room);
                }
            }
            dbContext.Rooms.AddRange(rooms);

            var guests = new List<Guest>
            {
                new() { FirstName = "Faisal", LastName = "Al-Harbi", Email = "faisal.harbi@example.com", Phone = "+966501112233", Nationality = "Saudi", NationalIdOrPassport = "1088223344", City = "Riyadh", Country = "Saudi Arabia", IsVip = true },
                new() { FirstName = "Emma", LastName = "Watson", Email = "emma.w@example.com", Phone = "+447700900123", Nationality = "British", NationalIdOrPassport = "UK9928172", City = "London", Country = "UK" },
                new() { FirstName = "Mohammed", LastName = "Al-Zahrani", Email = "m.zahrani@example.com", Phone = "+966552223344", Nationality = "Saudi", NationalIdOrPassport = "1044556677", City = "Jeddah", Country = "Saudi Arabia" },
                new() { FirstName = "Sophia", LastName = "Laurent", Email = "sophia.l@example.com", Phone = "+33612345678", Nationality = "French", NationalIdOrPassport = "FR445566", City = "Paris", Country = "France", IsVip = true },
                new() { FirstName = "Abdullah", LastName = "Al-Qahtani", Email = "a.qahtani@example.com", Phone = "+966503334455", Nationality = "Saudi", NationalIdOrPassport = "1099887766", City = "Dammam", Country = "Saudi Arabia", IsVip = true },
                new() { FirstName = "Liam", LastName = "O'Connor", Email = "liam.oc@example.com", Phone = "+353871234567", Nationality = "Irish", NationalIdOrPassport = "IE554433", City = "Dublin", Country = "Ireland" },
                new() { FirstName = "Noura", LastName = "Al-Dosari", Email = "noura.d@example.com", Phone = "+966544445566", Nationality = "Saudi", NationalIdOrPassport = "1077665544", City = "Riyadh", Country = "Saudi Arabia" },
                new() { FirstName = "Kenji", LastName = "Tanaka", Email = "k.tanaka@example.com", Phone = "+819012345678", Nationality = "Japanese", NationalIdOrPassport = "JP887766", City = "Tokyo", Country = "Japan", IsVip = true }
            };
            dbContext.Guests.AddRange(guests);

            var rackRate = new RatePlan { Name = "Standard Flexible", Code = "FLEX", DiscountType = DiscountType.Percentage, DiscountValue = 0m, WeekendMultiplier = 1.15m, IsActive = true };
            var corporateRate = new RatePlan { Name = "Corporate 15% Off", Code = "CORP15", DiscountType = DiscountType.Percentage, DiscountValue = 15m, WeekendMultiplier = 1.00m, MinNightsForLongStay = 5, LongStayDiscountPercentage = 5m, IsActive = true };
            var earlyBird = new RatePlan { Name = "Early Bird 10% Off", Code = "EARLY10", DiscountType = DiscountType.Percentage, DiscountValue = 10m, WeekendMultiplier = 1.10m, IsActive = true };
            dbContext.RatePlans.AddRange(rackRate, corporateRate, earlyBird);

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            dbContext.SeasonalRates.AddRange(
                new SeasonalRate { Name = "Winter Peak Season", StartDate = today.AddDays(-10), EndDate = today.AddDays(45), Multiplier = 1.20m, IsActive = true },
                new SeasonalRate { Name = "Riyadh Season Suites", RoomTypeId = executive.Id, StartDate = today.AddDays(-5), EndDate = today.AddDays(60), Multiplier = 1.25m, IsActive = true }
            );

            dbContext.GuestServices.AddRange(
                new GuestService { Name = "Airport Limousine Transfer", Category = "Transport", Price = 75m, IsActive = true },
                new GuestService { Name = "Spa Royal Massage (60m)", Category = "Wellness", Price = 120m, IsActive = true },
                new GuestService { Name = "Express Laundry", Category = "Laundry", Price = 25m, IsActive = true },
                new GuestService { Name = "Room Service Dinner", Category = "Dining", Price = 45m, IsActive = true },
                new GuestService { Name = "VIP Lounge Day Pass", Category = "Hospitality", Price = 60m, IsActive = true }
            );

            var expUtilities = new ExpenseCategory { Name = "Utilities & Energy", IsActive = true };
            var expSupplies = new ExpenseCategory { Name = "Housekeeping Supplies", IsActive = true };
            var expMaint = new ExpenseCategory { Name = "Maintenance & Repairs", IsActive = true };
            var expPayroll = new ExpenseCategory { Name = "Staff & Operations", IsActive = true };
            dbContext.ExpenseCategories.AddRange(expUtilities, expSupplies, expMaint, expPayroll);

            var deptFrontOffice = new Department { Name = "Front Office", Code = "FO" };
            var deptHk = new Department { Name = "Housekeeping", Code = "HK" };
            var deptMaint = new Department { Name = "Engineering & Maintenance", Code = "ENG" };
            var deptFinance = new Department { Name = "Finance & Accounting", Code = "FIN" };
            dbContext.Departments.AddRange(deptFrontOffice, deptHk, deptMaint, deptFinance);

            var invLinen = new InventoryCategory { Name = "Linens & Towels" };
            var invAmenities = new InventoryCategory { Name = "Guest Toiletries" };
            var invCleaning = new InventoryCategory { Name = "Cleaning Chemicals" };
            dbContext.InventoryCategories.AddRange(invLinen, invAmenities, invCleaning);

            await dbContext.SaveChangesAsync();
        }

        // 6. Rich Realistic Operational & Financial Demo Data (runs if fewer than 5 reservations exist)
        if (await dbContext.Reservations.CountAsync() < 5)
        {
            var rooms = await dbContext.Rooms.Include(r => r.RoomType).OrderBy(r => r.Id).ToListAsync();
            var guests = await dbContext.Guests.OrderBy(g => g.Id).ToListAsync();
            var ratePlans = await dbContext.RatePlans.OrderBy(rp => rp.Id).ToListAsync();
            var services = await dbContext.GuestServices.OrderBy(s => s.Id).ToListAsync();
            var expCats = await dbContext.ExpenseCategories.OrderBy(c => c.Id).ToListAsync();
            var depts = await dbContext.Departments.OrderBy(d => d.Id).ToListAsync();
            var invCats = await dbContext.InventoryCategories.OrderBy(c => c.Id).ToListAsync();
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var sampleBookings = new (string Num, int GuestIdx, int RoomIdx, int StartOffset, int Nights, ReservationStatus Status, decimal PaidRatio)[]
            {
                ("RES-2026-1001", 0, 0, -2, 5, ReservationStatus.CheckedIn, 0.50m),
                ("RES-2026-1002", 1, 1, -1, 4, ReservationStatus.CheckedIn, 1.00m),
                ("RES-2026-1003", 2, 2, 0, 3, ReservationStatus.CheckedIn, 0.40m),
                ("RES-2026-1004", 3, 5, -3, 5, ReservationStatus.CheckedIn, 1.00m),
                ("RES-2026-1005", 4, 10, -1, 4, ReservationStatus.CheckedIn, 0.75m),
                ("RES-2026-1006", 5, 7, 0, 4, ReservationStatus.Confirmed, 0.00m),
                ("RES-2026-1007", 6, 15, 0, 2, ReservationStatus.Confirmed, 0.50m),
                ("RES-2026-1008", 7, 16, 2, 5, ReservationStatus.Confirmed, 0.00m),
                ("RES-2026-1009", 0, 11, 5, 3, ReservationStatus.Pending, 0.00m),
                ("RES-2026-1010", 3, 6, -15, 4, ReservationStatus.CheckedOut, 1.00m),
                ("RES-2026-1011", 4, 12, -45, 5, ReservationStatus.CheckedOut, 1.00m),
                ("RES-2026-1012", 7, 17, -75, 3, ReservationStatus.CheckedOut, 1.00m)
            };

            foreach (var b in sampleBookings)
            {
                if (await dbContext.Reservations.AnyAsync(r => r.ReservationNumber == b.Num)) continue;

                var guest = guests[b.GuestIdx % guests.Count];
                var room = rooms[b.RoomIdx % rooms.Count];
                var checkIn = today.AddDays(b.StartOffset);
                var checkOut = checkIn.AddDays(b.Nights);
                var subTotal = room.BasePrice * b.Nights;
                var tax = Math.Round(subTotal * 0.15m, 2);
                var total = subTotal + tax;

                var res = new Reservation
                {
                    ReservationNumber = b.Num,
                    PrimaryGuestId = guest.Id,
                    RatePlanId = ratePlans[0].Id,
                    CheckInDate = checkIn,
                    CheckOutDate = checkOut,
                    Adults = 2,
                    Children = b.GuestIdx % 2,
                    Status = b.Status,
                    SubTotal = subTotal,
                    TaxAmount = tax,
                    TotalAmount = total,
                    Notes = b.Status == ReservationStatus.CheckedIn ? "VIP welcome amenities requested" : "Standard reservation"
                };
                res.ReservationRooms.Add(new ReservationRoom
                {
                    RoomId = room.Id,
                    RoomTypeId = room.RoomTypeId,
                    NightlyBasePrice = room.BasePrice,
                    TotalRoomAmount = subTotal
                });
                dbContext.Reservations.Add(res);
                await dbContext.SaveChangesAsync();

                var paidAmount = Math.Round(total * b.PaidRatio, 2);
                var invStatus = paidAmount >= total ? InvoiceStatus.Paid : paidAmount > 0 ? InvoiceStatus.PartiallyPaid : InvoiceStatus.Issued;
                var inv = new Invoice
                {
                    InvoiceNumber = b.Num.Replace("RES", "INV"),
                    ReservationId = res.Id,
                    GuestId = guest.Id,
                    IssuedAt = checkIn.ToDateTime(TimeOnly.MinValue),
                    DueDate = checkOut,
                    SubTotal = subTotal,
                    TaxAmount = tax,
                    TotalAmount = total,
                    PaidAmount = paidAmount,
                    Status = invStatus
                };
                inv.Items.Add(new InvoiceItem
                {
                    Description = $"Room {room.RoomNumber} ({room.RoomType.Name}) - {b.Nights} nights",
                    ItemType = "RoomCharge",
                    Quantity = b.Nights,
                    UnitPrice = room.BasePrice,
                    LineTotal = subTotal
                });
                dbContext.Invoices.Add(inv);
                await dbContext.SaveChangesAsync();

                if (paidAmount > 0)
                {
                    var pay = new Payment
                    {
                        PaymentNumber = b.Num.Replace("RES", "PAY"),
                        InvoiceId = inv.Id,
                        Amount = paidAmount,
                        PaymentMethod = b.GuestIdx % 2 == 0 ? PaymentMethod.Card : PaymentMethod.BankTransfer,
                        PaidAt = checkIn.ToDateTime(new TimeOnly(15, 0)),
                        IdempotencyKey = $"SEED-{b.Num}",
                        RecordedByUserId = 1,
                        ReferenceNumber = $"TXN-{b.Num[^4..]}"
                    };
                    dbContext.Payments.Add(pay);
                    await dbContext.SaveChangesAsync();

                    dbContext.RevenueRecords.Add(new RevenueRecord
                    {
                        RecordDate = checkIn,
                        Source = "Payment",
                        InvoiceId = inv.Id,
                        PaymentId = pay.Id,
                        Amount = paidAmount,
                        Notes = $"Payment for {b.Num}"
                    });
                }
            }

            // Historical 6-Month Revenue & Expenses for realistic Dashboard Charts
            for (var m = 5; m >= 0; m--)
            {
                var monthDate = new DateOnly(today.Year, today.Month, 15).AddMonths(-m);
                var revAmount = 14500m + ((5 - m) * 2100m) + (m % 2 == 0 ? 1800m : -900m);
                var expAmount = 6800m + ((5 - m) * 650m);

                dbContext.RevenueRecords.Add(new RevenueRecord
                {
                    RecordDate = monthDate,
                    Source = "RoomAndServices",
                    Amount = revAmount,
                    Notes = $"Monthly consolidated revenue ({monthDate:MMM yyyy})"
                });

                dbContext.Expenses.AddRange(
                    new Expense { ExpenseCategoryId = expCats[0].Id, Title = $"Electricity & Water - {monthDate:MMM}", Amount = Math.Round(expAmount * 0.45m, 2), ExpenseDate = monthDate, IsApproved = true, RecordedByUserId = 1 },
                    new Expense { ExpenseCategoryId = expCats[1].Id, Title = $"Housekeeping & Linens - {monthDate:MMM}", Amount = Math.Round(expAmount * 0.30m, 2), ExpenseDate = monthDate, IsApproved = true, RecordedByUserId = 1 },
                    new Expense { ExpenseCategoryId = expCats[2].Id, Title = $"Facility Maintenance - {monthDate:MMM}", Amount = Math.Round(expAmount * 0.25m, 2), ExpenseDate = monthDate, IsApproved = m > 0, RecordedByUserId = 1 }
                );
            }

            // Guest Service Requests
            var activeRes = await dbContext.Reservations.FirstOrDefaultAsync(r => r.Status == ReservationStatus.CheckedIn);
            if (activeRes is not null && services.Count >= 4 && !await dbContext.GuestServiceRequests.AnyAsync())
            {
                dbContext.GuestServiceRequests.AddRange(
                    new GuestServiceRequest { GuestServiceId = services[0].Id, ReservationId = activeRes.Id, RoomId = rooms[0].Id, Quantity = 1, UnitPrice = services[0].Price, TotalPrice = services[0].Price, Status = GuestServiceRequestStatus.Completed, CompletedAt = DateTime.UtcNow.AddHours(-3), AddedToInvoice = true },
                    new GuestServiceRequest { GuestServiceId = services[1].Id, ReservationId = activeRes.Id, RoomId = rooms[0].Id, Quantity = 2, UnitPrice = services[1].Price, TotalPrice = services[1].Price * 2, Status = GuestServiceRequestStatus.InProgress, AddedToInvoice = true },
                    new GuestServiceRequest { GuestServiceId = services[3].Id, ReservationId = activeRes.Id, RoomId = rooms[1].Id, Quantity = 1, UnitPrice = services[3].Price, TotalPrice = services[3].Price, Status = GuestServiceRequestStatus.Pending, AddedToInvoice = false }
                );
            }

            // Housekeeping & Maintenance
            if (await dbContext.HousekeepingTasks.CountAsync() < 3)
            {
                dbContext.HousekeepingTasks.AddRange(
                    new HousekeepingTask { RoomId = rooms[3].Id, Priority = TaskPriority.Urgent, Status = HousekeepingTaskStatus.Pending, ScheduledFor = DateTime.UtcNow, Notes = "VIP arrival turnover" },
                    new HousekeepingTask { RoomId = rooms[6].Id, Priority = TaskPriority.High, Status = HousekeepingTaskStatus.InProgress, StartedAt = DateTime.UtcNow.AddMinutes(-25), ScheduledFor = DateTime.UtcNow, AssignedToName = "Amina Ali", Notes = "Deep cleaning" },
                    new HousekeepingTask { RoomId = rooms[8].Id, Priority = TaskPriority.Medium, Status = HousekeepingTaskStatus.Completed, StartedAt = DateTime.UtcNow.AddHours(-2), CompletedAt = DateTime.UtcNow.AddHours(-1), AssignedToName = "Amina Ali", Notes = "Daily refresh completed" }
                );
            }

            if (await dbContext.MaintenanceRequests.CountAsync() < 3)
            {
                dbContext.MaintenanceRequests.AddRange(
                    new MaintenanceRequest { RoomId = rooms[4].Id, IssueType = "Plumbing", Description = "Bathroom mixer valve replacement", Priority = TaskPriority.High, Status = MaintenanceStatus.InProgress, RequiresOutOfService = true, AssignedTechnicianName = "Khaled Nasser" },
                    new MaintenanceRequest { RoomId = rooms[14].Id, IssueType = "HVAC", Description = "AC thermostat calibration", Priority = TaskPriority.Medium, Status = MaintenanceStatus.Open, RequiresOutOfService = false },
                    new MaintenanceRequest { RoomId = rooms[9].Id, IssueType = "Electrical", Description = "Smart bedside dimmer repaired", Priority = TaskPriority.Low, Status = MaintenanceStatus.Closed, ResolvedAt = DateTime.UtcNow.AddDays(-1), ClosedAt = DateTime.UtcNow.AddDays(-1), AssignedTechnicianName = "Khaled Nasser", ResolutionNotes = "Replaced dimmer module" }
                );
            }

            // HR Employees & Leaves
            if (await dbContext.Employees.CountAsync() < 5)
            {
                var emp3 = new Employee { EmployeeCode = "EMP-003", DepartmentId = depts[2].Id, FirstName = "Tariq", LastName = "Saleh", JobTitle = "Maintenance Manager", Email = "tariq.s@hotelpro.com", Phone = "+966500003333", HireDate = today.AddYears(-4), BaseSalary = 4100m };
                var emp4 = new Employee { EmployeeCode = "EMP-004", DepartmentId = depts[3 % depts.Count].Id, FirstName = "Nadia", LastName = "Karim", JobTitle = "Chief Accountant", Email = "nadia.k@hotelpro.com", Phone = "+966500004444", HireDate = today.AddYears(-2), BaseSalary = 4500m };
                var emp5 = new Employee { EmployeeCode = "EMP-005", DepartmentId = depts[1].Id, FirstName = "Amina", LastName = "Ali", JobTitle = "Room Attendant", Email = "amina.a@hotelpro.com", Phone = "+966500005555", HireDate = today.AddMonths(-10), BaseSalary = 2100m };
                dbContext.Employees.AddRange(emp3, emp4, emp5);
                await dbContext.SaveChangesAsync();

                dbContext.LeaveRequests.AddRange(
                    new LeaveRequest { EmployeeId = emp5.Id, LeaveType = "Annual", StartDate = today.AddDays(10), EndDate = today.AddDays(14), Reason = "Family travel", Status = LeaveRequestStatus.Pending },
                    new LeaveRequest { EmployeeId = emp3.Id, LeaveType = "Sick", StartDate = today.AddDays(-7), EndDate = today.AddDays(-6), Reason = "Medical checkup", Status = LeaveRequestStatus.Approved, ReviewedAt = DateTime.UtcNow.AddDays(-7) }
                );
            }

            // Inventory, Suppliers & Purchase Orders
            if (await dbContext.InventoryItems.CountAsync() < 4)
            {
                var i3 = new InventoryItem { Sku = "LIN-002", Name = "King Bed Sheet Set (400TC)", InventoryCategoryId = invCats[0].Id, Unit = "Set", QuantityOnHand = 45m, MinimumStockLevel = 20m, UnitCost = 38m };
                var i4 = new InventoryItem { Sku = "TOI-002", Name = "Dental & Vanity Kit", InventoryCategoryId = invCats[1].Id, Unit = "Box", QuantityOnHand = 12m, MinimumStockLevel = 25m, UnitCost = 14m };
                var i5 = new InventoryItem { Sku = "CLN-001", Name = "Hospital-Grade Surface Disinfectant 5L", InventoryCategoryId = invCats[2 % invCats.Count].Id, Unit = "Gallon", QuantityOnHand = 8m, MinimumStockLevel = 15m, UnitCost = 22m };
                dbContext.InventoryItems.AddRange(i3, i4, i5);

                var sup2 = new Supplier { Name = "Gulf Luxury Textiles", ContactPerson = "Sami Al-Harthi", Email = "orders@gultex.example.com", Phone = "+966126667788" };
                dbContext.Suppliers.Add(sup2);
                await dbContext.SaveChangesAsync();

                var po = new PurchaseOrder
                {
                    OrderNumber = "PO-2026-0001",
                    SupplierId = sup2.Id,
                    OrderDate = today.AddDays(-3),
                    ExpectedDeliveryDate = today.AddDays(2),
                    Status = PurchaseOrderStatus.Approved,
                    TotalAmount = 760m,
                    Notes = "Monthly linen restock"
                };
                po.Items.Add(new PurchaseOrderItem { InventoryItemId = i3.Id, QuantityOrdered = 20m, UnitPrice = 38m, LineTotal = 760m });
                dbContext.PurchaseOrders.Add(po);
            }

            // Notifications
            if (await dbContext.Notifications.CountAsync() < 3)
            {
                dbContext.Notifications.AddRange(
                    new Notification { Type = NotificationType.ExpectedArrival, Title = "VIP Arrival Today", Message = "Liam O'Connor & Noura Al-Dosari are scheduled to arrive today.", LinkUrl = "/front-desk" },
                    new Notification { Type = NotificationType.MaintenanceRequest, Title = "Room 105 Out of Service", Message = "Plumbing maintenance in progress in Room 105.", LinkUrl = "/maintenance" },
                    new Notification { Type = NotificationType.HousekeepingTask, Title = "Urgent Cleaning Needed", Message = "Room 104 requires urgent VIP turnover cleaning.", LinkUrl = "/housekeeping" }
                );
            }

            await dbContext.SaveChangesAsync();
        }
    }
}
