using FluentValidation;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Abstractions.Time;
using MiniTrade.Application.Common;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Validators;
using MiniTrade.Domain.Common;
using MiniTrade.Domain.Entities;

namespace MiniTrade.Application.Features.Contacts;

public sealed record ListStoresQuery(string? Search = null, bool IncludeInactive = false);
public sealed record CreateStoreCommand(string Name, string? Phone = null, string? Address = null, string? Notes = null);
public sealed record UpdateStoreCommand(Guid Id, string Name, string? Phone = null, string? Address = null, string? Notes = null);
public sealed record ArchiveStoreCommand(Guid Id, bool IsActive);
public sealed record DeleteStoreCommand(Guid Id);
public sealed record GetStoreStatementQuery(Guid StoreId);

public sealed class ListStoresHandler(IStoreRepository stores, ICurrentUserService currentUser)
{
    public async Task<Result<IReadOnlyList<ContactSummaryDto>>> HandleAsync(ListStoresQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        return Result.Success(await stores.ListSummariesAsync(query.Search, query.IncludeInactive, ct));
    }
}

public sealed class CreateStoreHandler(
    IStoreRepository stores,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IValidator<CreateStoreCommand> validator)
{
    public async Task<Result<ContactSummaryDto>> HandleAsync(CreateStoreCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var storeResult = Store.Create(command.Name, command.Phone, command.Address, command.Notes, clock.UtcNow);
        if (storeResult.IsFailure) return storeResult.Error;

        if (await stores.GetByNormalizedNameAsync(storeResult.Value.NormalizedName, ct) is not null)
        {
            return Error.Conflict("Contacts.DuplicateName", "A store with this name already exists.");
        }

        await stores.AddAsync(storeResult.Value, ct);
        await unitOfWork.SaveChangesAsync(ct);

        var s = storeResult.Value;
        return new ContactSummaryDto(s.Id, s.Name, s.Phone, s.Address, s.Notes, s.IsActive, 0m, 0m, 0m, s.CreatedAtUtc);
    }
}

public sealed class UpdateStoreHandler(
    IStoreRepository stores,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IValidator<UpdateStoreCommand> validator)
{
    public async Task<Result<ContactSummaryDto>> HandleAsync(UpdateStoreCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var store = await stores.GetByIdAsync(command.Id, ct);
        if (store is null) return Error.NotFound("Contacts.StoreNotFound", "Store was not found.");

        var normalized = command.Name.Trim().ToUpperInvariant();
        var conflict = await stores.GetByNormalizedNameAsync(normalized, ct);
        if (conflict is not null && conflict.Id != store.Id)
        {
            return Error.Conflict("Contacts.DuplicateName", "A store with this name already exists.");
        }

        var update = store.Update(command.Name, command.Phone, command.Address, command.Notes);
        if (update.IsFailure) return update.Error;

        await unitOfWork.SaveChangesAsync(ct);
        var statement = await stores.GetStatementAsync(store.Id, ct);
        return statement?.Contact
            ?? new ContactSummaryDto(store.Id, store.Name, store.Phone, store.Address, store.Notes, store.IsActive, 0m, 0m, 0m, store.CreatedAtUtc);
    }
}

public sealed class ArchiveStoreHandler(
    IStoreRepository stores,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser)
{
    public async Task<Result> HandleAsync(ArchiveStoreCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth;

        var store = await stores.GetByIdAsync(command.Id, ct);
        if (store is null) return Error.NotFound("Contacts.StoreNotFound", "Store was not found.");

        store.SetActive(command.IsActive);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed class DeleteStoreHandler(
    IStoreRepository stores,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser)
{
    public async Task<Result> HandleAsync(DeleteStoreCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth;

        var store = await stores.GetByIdAsync(command.Id, ct);
        if (store is null) return Error.NotFound("Contacts.StoreNotFound", "Store was not found.");

        if (await stores.HasOperationalHistoryAsync(store.Id, ct))
        {
            return Error.Conflict("Contacts.HasHistory", "Cannot delete a store with existing invoices or payments. Archive it instead.");
        }

        stores.Remove(store);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed class GetStoreStatementHandler(IStoreRepository stores, ICurrentUserService currentUser)
{
    public async Task<Result<ContactStatementDto>> HandleAsync(GetStoreStatementQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var statement = await stores.GetStatementAsync(query.StoreId, ct);
        return statement is null
            ? Error.NotFound("Contacts.StoreNotFound", "Store was not found.")
            : statement;
    }
}
