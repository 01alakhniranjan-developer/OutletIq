using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OutletIQ.Application.Common;
using OutletIQ.Application.Common.Exceptions;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Application.Common.Security;
using OutletIQ.Domain.Entities;

namespace OutletIQ.Application.Features.Ai;

public interface IAiAssistantService
{
    Task<AiAnswerDto> AskAsync(AskRequest request, CancellationToken ct);
}

/// <summary>
/// Natural language → SQL → answer, in five steps:
/// 1. the model writes SQL against the ai_* views,
/// 2. <see cref="SqlGuard"/> rejects anything that is not a single SELECT,
/// 3. the executor runs it read-only, scoped to the user's outlets,
/// 4. the model turns the rows into a short plain-language answer,
/// 5. we suggest a chart and log the whole exchange.
/// </summary>
internal sealed class AiAssistantService(
    IAiSqlProvider provider,
    IAiQueryExecutor executor,
    IOutletScope scope,
    IAppDbContext db,
    ICurrentUser currentUser,
    IBusinessClock businessClock,
    TimeProvider clock,
    ILogger<AiAssistantService> logger) : IAiAssistantService
{
    public async Task<AiAnswerDto> AskAsync(AskRequest request, CancellationToken ct)
    {
        var question = request.Question.Trim();
        var outletIds = await scope.GetAccessibleOutletIdsAsync(ct);
        var stopwatch = Stopwatch.StartNew();
        string? sql = null;

        try
        {
            var generated = await provider.GenerateSqlAsync(
                new SqlGenerationRequest(question, AiSchema.Description, businessClock.Today), ct);
            sql = SqlGuard.Validate(generated);

            var result = await executor.ExecuteAsync(sql, outletIds, ct);
            var answer = await provider.SummarizeAsync(question, result, ct);

            await LogAsync(question, sql, true, null, result.Rows.Count, stopwatch.ElapsedMilliseconds, ct);
            return new AiAnswerDto(question, answer, sql, result.Columns, result.Rows, ChartSuggester.Suggest(result));
        }
        catch (BadRequestException ex)
        {
            await LogAsync(question, sql, false, ex.Message, 0, stopwatch.ElapsedMilliseconds, ct);
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "AI question failed: {Question}", question);
            await LogAsync(question, sql, false, ex.Message, 0, stopwatch.ElapsedMilliseconds, ct);
            throw new BadRequestException("Sorry, I could not answer that question. Try rephrasing it.");
        }
    }

    private async Task LogAsync(string question, string? sql, bool ok, string? error, int rows, long ms, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        db.AiQueryLogs.Add(new AiQueryLog(currentUser.UserId, question, sql, ok,
            error is { Length: > 500 } ? error[..500] : error, rows, ms, clock.GetUtcNow()));
        await db.SaveChangesAsync(ct);
    }
}
