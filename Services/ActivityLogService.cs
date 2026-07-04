using SmartPOS.Models;
using SmartPOS.Repositories;

namespace SmartPOS.Services;

public interface IActivityLogService
{
    Task LogAsync(string userId, string action, string description, string? entityType = null, int? entityId = null);
}

public class ActivityLogService : IActivityLogService
{
    private readonly IUnitOfWork _unitOfWork;

    public ActivityLogService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task LogAsync(string userId, string action, string description, string? entityType = null, int? entityId = null)
    {
        var log = new ActivityLog
        {
            UserId = userId,
            Action = action,
            Description = description,
            EntityType = entityType,
            EntityId = entityId,
            Timestamp = DateTime.Now
        };

        await _unitOfWork.ActivityLogs.AddAsync(log);
        await _unitOfWork.SaveAsync();
    }
}
