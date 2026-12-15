using Microsoft.Extensions.Logging.Abstractions;
using MiniTrade.Application.Abstractions.Persistence;
using MiniTrade.Application.Abstractions.Security;
using MiniTrade.Application.Features.Reports;
using NSubstitute;

namespace MiniTrade.Application.Tests;

public sealed class ReportHandlerTests
{
    [Fact]
    public async Task GetProfitAndLoss_InvalidDateRange_ReturnsValidationError()
    {
        var reports = Substitute.For<IReportRepository>();
        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.IsAuthenticated.Returns(true);
        currentUser.UserId.Returns(Guid.NewGuid());

        var handler = new GetProfitAndLossHandler(reports, currentUser, NullLogger<GetProfitAndLossHandler>.Instance);
        var from = new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);
        var to = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);

        var res = await handler.HandleAsync(new GetProfitAndLossQuery(from, to), CancellationToken.None);

        Assert.True(res.IsFailure);
        Assert.Equal("Reports.InvalidDateRange", res.Error.Code);
    }
}
