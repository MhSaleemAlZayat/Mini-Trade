using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Domain.Common;

namespace MiniTrade.Application.Features.Items;

public sealed record ArchiveItemCommand(Guid Id, bool IsActive);

public sealed class ArchiveItemHandler(
    IItemRepository items,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser)
{
    public async Task<Result<ItemSummaryDto>> HandleAsync(ArchiveItemCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var item = await items.GetByIdAsync(command.Id, ct);
        if (item is null) return Error.NotFound("Inventory.ItemNotFound", "Item was not found.");

        item.SetActive(command.IsActive);
        await unitOfWork.SaveChangesAsync(ct);
        return item.ToDto();
    }
}
