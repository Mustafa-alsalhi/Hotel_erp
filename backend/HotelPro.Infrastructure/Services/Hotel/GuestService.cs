using HotelPro.Application.Common.Models;
using HotelPro.Application.Features.Hotel;
using HotelPro.Domain.Entities.Hotel;
using HotelPro.Domain.Exceptions;
using HotelPro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HotelPro.Infrastructure.Services.Hotel;

public class GuestService : IGuestService
{
    private readonly ApplicationDbContext _dbContext;

    public GuestService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<GuestDto>> GetGuestsAsync(PaginationQuery query, bool includeSensitive = true, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Guests.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(g => g.FirstName.Contains(term)
                             || g.LastName.Contains(term)
                             || g.Email.Contains(term)
                             || g.Phone.Contains(term)
                             || (g.NationalIdOrPassport != null && g.NationalIdOrPassport.Contains(term)));
        }

        var totalCount = await q.CountAsync(cancellationToken);
        var guests = await q
            .OrderByDescending(g => g.CreatedAt)
            .Skip((query.NormalizedPageNumber - 1) * query.NormalizedPageSize)
            .Take(query.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        var guestIds = guests.Select(g => g.Id).ToList();
        var resCounts = await _dbContext.Reservations
            .AsNoTracking()
            .Where(r => guestIds.Contains(r.PrimaryGuestId))
            .GroupBy(r => r.PrimaryGuestId)
            .Select(g => new { GuestId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GuestId, x => x.Count, cancellationToken);

        var items = guests.Select(g => MapToDto(g, includeSensitive, resCounts.GetValueOrDefault(g.Id))).ToList();

        return new PagedResult<GuestDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.NormalizedPageNumber,
            PageSize = query.NormalizedPageSize
        };
    }

    public async Task<GuestDto> GetGuestByIdAsync(int id, bool includeSensitive = true, CancellationToken cancellationToken = default)
    {
        var guest = await _dbContext.Guests.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, cancellationToken)
            ?? throw new NotFoundException("Guest", id);

        var resCount = await _dbContext.Reservations.CountAsync(r => r.PrimaryGuestId == id, cancellationToken);
        return MapToDto(guest, includeSensitive, resCount);
    }

    public async Task<GuestDto> CreateGuestAsync(UpsertGuestRequest request, CancellationToken cancellationToken = default)
    {
        var guest = new Guest
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            Phone = request.Phone.Trim(),
            Nationality = request.Nationality?.Trim(),
            NationalIdOrPassport = request.NationalIdOrPassport?.Trim(),
            DateOfBirth = request.DateOfBirth,
            Address = request.Address?.Trim(),
            City = request.City?.Trim(),
            Country = request.Country?.Trim(),
            Notes = request.Notes?.Trim(),
            IsVip = request.IsVip
        };

        _dbContext.Guests.Add(guest);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(guest, true, 0);
    }

    public async Task<GuestDto> UpdateGuestAsync(int id, UpsertGuestRequest request, CancellationToken cancellationToken = default)
    {
        var guest = await _dbContext.Guests.FirstOrDefaultAsync(g => g.Id == id, cancellationToken)
            ?? throw new NotFoundException("Guest", id);

        guest.FirstName = request.FirstName.Trim();
        guest.LastName = request.LastName.Trim();
        guest.Email = request.Email.Trim();
        guest.Phone = request.Phone.Trim();
        guest.Nationality = request.Nationality?.Trim();
        guest.NationalIdOrPassport = request.NationalIdOrPassport?.Trim();
        guest.DateOfBirth = request.DateOfBirth;
        guest.Address = request.Address?.Trim();
        guest.City = request.City?.Trim();
        guest.Country = request.Country?.Trim();
        guest.Notes = request.Notes?.Trim();
        guest.IsVip = request.IsVip;
        guest.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        var resCount = await _dbContext.Reservations.CountAsync(r => r.PrimaryGuestId == id, cancellationToken);
        return MapToDto(guest, true, resCount);
    }

    public async Task DeleteGuestAsync(int id, CancellationToken cancellationToken = default)
    {
        var guest = await _dbContext.Guests.FirstOrDefaultAsync(g => g.Id == id, cancellationToken)
            ?? throw new NotFoundException("Guest", id);

        var hasReservations = await _dbContext.Reservations.AnyAsync(r => r.PrimaryGuestId == id, cancellationToken);
        if (hasReservations)
            throw new BusinessRuleException("Cannot delete a guest who has existing reservations.");

        _dbContext.Guests.Remove(guest);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static GuestDto MapToDto(Guest g, bool includeSensitive, int totalReservations) => new(
        g.Id,
        g.FirstName,
        g.LastName,
        g.FullName,
        g.Email,
        g.Phone,
        g.Nationality,
        includeSensitive ? g.NationalIdOrPassport : MaskId(g.NationalIdOrPassport),
        includeSensitive ? g.DateOfBirth : null,
        g.Address,
        g.City,
        g.Country,
        g.Notes,
        g.IsVip,
        totalReservations);

    private static string? MaskId(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length <= 4) return "****";
        return new string('*', value.Length - 4) + value[^4..];
    }
}
