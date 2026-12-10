using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Services;

public enum RegistrationAttemptStatus
{
    Success,
    Duplicate,
    Full,
    Unavailable,
    EventNotFound
}

public class RegistrationService
{
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;

    public RegistrationService(ApplicationDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<RegistrationAttemptStatus> TryRegisterAsync(string userId, int eventId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var eventItem = await EventWriteLock.LoadAsync(_context, eventId);

        if (eventItem is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return RegistrationAttemptStatus.EventNotFound;
        }

        var now = _timeProvider.GetLocalNow().DateTime;
        if (eventItem.Status != EventStatus.Published || eventItem.StartDateTime <= now)
        {
            await transaction.RollbackAsync(cancellationToken);
            return RegistrationAttemptStatus.Unavailable;
        }

        var alreadyRegistered = await _context.Registrations
            .AnyAsync(r => r.EventId == eventId && r.UserId == userId, cancellationToken);

        if (alreadyRegistered)
        {
            await transaction.RollbackAsync(cancellationToken);
            return RegistrationAttemptStatus.Duplicate;
        }

        var currentCount = await _context.Registrations
            .CountAsync(r => r.EventId == eventId, cancellationToken);

        if (currentCount >= eventItem.Capacity)
        {
            await transaction.RollbackAsync(cancellationToken);
            return RegistrationAttemptStatus.Full;
        }

        var registration = new Registration
        {
            UserId = userId,
            EventId = eventId,
            CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
        };

        _context.Registrations.Add(registration);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return RegistrationAttemptStatus.Success;
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            await transaction.RollbackAsync(cancellationToken);
            return RegistrationAttemptStatus.Duplicate;
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        for (Exception? current = ex; current is not null; current = current.InnerException)
        {
            if (current is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
            {
                return true;
            }
        }

        return false;
    }
}
