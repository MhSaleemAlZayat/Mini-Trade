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

public sealed record ListClientsQuery(string? Search = null, bool IncludeInactive = false);
public sealed record CreateClientCommand(string Name, string? Phone = null, string? Address = null, string? Notes = null);
public sealed record UpdateClientCommand(Guid Id, string Name, string? Phone = null, string? Address = null, string? Notes = null);
public sealed record ArchiveClientCommand(Guid Id, bool IsActive);
public sealed record DeleteClientCommand(Guid Id);
public sealed record GetClientStatementQuery(Guid ClientId);

public sealed class ListClientsHandler(IClientRepository clients, ICurrentUserService currentUser)
{
    public async Task<Result<IReadOnlyList<ContactSummaryDto>>> HandleAsync(ListClientsQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        return Result.Success(await clients.ListSummariesAsync(query.Search, query.IncludeInactive, ct));
    }
}

public sealed class CreateClientHandler(
    IClientRepository clients,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IValidator<CreateClientCommand> validator)
{
    public async Task<Result<ContactSummaryDto>> HandleAsync(CreateClientCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var clientResult = Client.Create(command.Name, command.Phone, command.Address, command.Notes, clock.UtcNow);
        if (clientResult.IsFailure) return clientResult.Error;

        if (await clients.GetByNormalizedNameAsync(clientResult.Value.NormalizedName, ct) is not null)
        {
            return Error.Conflict("Contacts.DuplicateName", "A client with this name already exists.");
        }

        await clients.AddAsync(clientResult.Value, ct);
        await unitOfWork.SaveChangesAsync(ct);

        var c = clientResult.Value;
        return new ContactSummaryDto(c.Id, c.Name, c.Phone, c.Address, c.Notes, c.IsActive, 0m, 0m, 0m, c.CreatedAtUtc);
    }
}

public sealed class UpdateClientHandler(
    IClientRepository clients,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IValidator<UpdateClientCommand> validator)
{
    public async Task<Result<ContactSummaryDto>> HandleAsync(UpdateClientCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var validation = await validator.ValidateToResultAsync(command, ct);
        if (validation.IsFailure) return validation.Error;

        var client = await clients.GetByIdAsync(command.Id, ct);
        if (client is null) return Error.NotFound("Contacts.ClientNotFound", "Client was not found.");

        var normalized = command.Name.Trim().ToUpperInvariant();
        var conflict = await clients.GetByNormalizedNameAsync(normalized, ct);
        if (conflict is not null && conflict.Id != client.Id)
        {
            return Error.Conflict("Contacts.DuplicateName", "A client with this name already exists.");
        }

        var update = client.Update(command.Name, command.Phone, command.Address, command.Notes);
        if (update.IsFailure) return update.Error;

        await unitOfWork.SaveChangesAsync(ct);
        var statement = await clients.GetStatementAsync(client.Id, ct);
        return statement?.Contact
            ?? new ContactSummaryDto(client.Id, client.Name, client.Phone, client.Address, client.Notes, client.IsActive, 0m, 0m, 0m, client.CreatedAtUtc);
    }
}

public sealed class ArchiveClientHandler(
    IClientRepository clients,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser)
{
    public async Task<Result> HandleAsync(ArchiveClientCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth;

        var client = await clients.GetByIdAsync(command.Id, ct);
        if (client is null) return Error.NotFound("Contacts.ClientNotFound", "Client was not found.");

        client.SetActive(command.IsActive);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed class DeleteClientHandler(
    IClientRepository clients,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser)
{
    public async Task<Result> HandleAsync(DeleteClientCommand command, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth;

        var client = await clients.GetByIdAsync(command.Id, ct);
        if (client is null) return Error.NotFound("Contacts.ClientNotFound", "Client was not found.");

        if (await clients.HasOperationalHistoryAsync(client.Id, ct))
        {
            return Error.Conflict("Contacts.HasHistory", "Cannot delete a client with existing invoices or payments. Archive it instead.");
        }

        clients.Remove(client);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public sealed class GetClientStatementHandler(IClientRepository clients, ICurrentUserService currentUser)
{
    public async Task<Result<ContactStatementDto>> HandleAsync(GetClientStatementQuery query, CancellationToken ct)
    {
        var auth = AuthGuard.EnsureAuthenticated(currentUser);
        if (auth.IsFailure) return auth.Error;

        var statement = await clients.GetStatementAsync(query.ClientId, ct);
        return statement is null
            ? Error.NotFound("Contacts.ClientNotFound", "Client was not found.")
            : statement;
    }
}
