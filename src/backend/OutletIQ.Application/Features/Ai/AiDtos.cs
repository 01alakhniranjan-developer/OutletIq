using FluentValidation;

namespace OutletIQ.Application.Features.Ai;

public sealed record AskRequest(string Question);

public sealed record ChartSpec(string Type, string LabelColumn, string ValueColumn);

public sealed record AiAnswerDto(string Question, string Answer, string Sql, IReadOnlyList<string> Columns,
    IReadOnlyList<object?[]> Rows, ChartSpec? Chart);

public sealed class AskRequestValidator : AbstractValidator<AskRequest>
{
    public AskRequestValidator() => RuleFor(x => x.Question).NotEmpty().MinimumLength(3).MaximumLength(500);
}
