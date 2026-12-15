using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.Application.Features.Auth;
using MiniTrade.Application.Features.Contacts;
using MiniTrade.Application.Features.Items;
using MiniTrade.Application.Features.Manufacturing;
using MiniTrade.Application.Features.Payments;
using MiniTrade.Application.Features.Purchases;
using MiniTrade.Application.Features.Reports;
using MiniTrade.Application.Features.Sales;
using MiniTrade.Application.Features.Settings;
using MiniTrade.Application.Validators;

namespace MiniTrade.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateInitialAdminCommandValidator>();

        services.AddTransient<HasAnyUsersHandler>();
        services.AddTransient<CreateInitialAdminHandler>();
        services.AddTransient<LoginHandler>();
        services.AddTransient<ChangePasswordHandler>();
        services.AddTransient<CreateUserHandler>();
        services.AddTransient<ToggleUserActiveHandler>();
        services.AddTransient<ListUsersHandler>();

        services.AddTransient<GetAppSettingsHandler>();
        services.AddTransient<UpdateAppSettingsHandler>();
        services.AddTransient<GetSystemHealthHandler>();
        services.AddTransient<BackupDatabaseHandler>();
        services.AddTransient<ValidateBackupHandler>();
        services.AddTransient<RestoreDatabaseHandler>();

        services.AddTransient<ListCategoriesHandler>();
        services.AddTransient<CreateCategoryHandler>();
        services.AddTransient<GetOrCreateCategoryHandler>();
        services.AddTransient<UpdateCategoryHandler>();
        services.AddTransient<ArchiveCategoryHandler>();
        services.AddTransient<DeleteCategoryHandler>();

        services.AddTransient<ListItemTypesHandler>();
        services.AddTransient<CreateItemTypeHandler>();
        services.AddTransient<GetOrCreateItemTypeHandler>();
        services.AddTransient<UpdateItemTypeHandler>();
        services.AddTransient<ArchiveItemTypeHandler>();
        services.AddTransient<DeleteItemTypeHandler>();

        services.AddTransient<CreateItemHandler>();
        services.AddTransient<UpdateItemHandler>();
        services.AddTransient<ArchiveItemHandler>();
        services.AddTransient<ListItemsHandler>();
        services.AddTransient<GetItemDetailHandler>();
        services.AddTransient<GetItemStockMovementsHandler>();

        services.AddTransient<ListStoresHandler>();
        services.AddTransient<CreateStoreHandler>();
        services.AddTransient<UpdateStoreHandler>();
        services.AddTransient<ArchiveStoreHandler>();
        services.AddTransient<DeleteStoreHandler>();
        services.AddTransient<GetStoreStatementHandler>();

        services.AddTransient<ListClientsHandler>();
        services.AddTransient<CreateClientHandler>();
        services.AddTransient<UpdateClientHandler>();
        services.AddTransient<ArchiveClientHandler>();
        services.AddTransient<DeleteClientHandler>();
        services.AddTransient<GetClientStatementHandler>();

        services.AddTransient<CreatePurchaseInvoiceHandler>();
        services.AddTransient<ListPurchasesHandler>();
        services.AddTransient<GetPurchaseDetailHandler>();

        services.AddTransient<ListBomRecipesHandler>();
        services.AddTransient<CreateBomRecipeHandler>();
        services.AddTransient<UpdateBomRecipeHandler>();
        services.AddTransient<DeleteBomRecipeHandler>();
        services.AddTransient<ExecuteProductionOrderHandler>();
        services.AddTransient<ListProductionOrdersHandler>();

        services.AddTransient<CreateSalesInvoiceHandler>();
        services.AddTransient<ListSalesHandler>();
        services.AddTransient<GetSalesDetailHandler>();
        services.AddTransient<ExportSalesInvoicePdfHandler>();

        services.AddTransient<PayStoreHandler>();
        services.AddTransient<ReceiveClientPaymentHandler>();
        services.AddTransient<ListPaymentsHandler>();
        services.AddTransient<QueryLedgerEntriesHandler>();

        services.AddTransient<GetDashboardSummaryHandler>();
        services.AddTransient<GetPayablesReportHandler>();
        services.AddTransient<GetReceivablesReportHandler>();
        services.AddTransient<GetInventoryValuationHandler>();
        services.AddTransient<GetProfitAndLossHandler>();
        services.AddTransient<GetProductionHistoryHandler>();

        return services;
    }
}
