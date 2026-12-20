using JustDoTheWork.Application.Abstractions.Time;

namespace JustDoTheWork.Infrastructure.Time;

public sealed class RelogioAplicacao(TimeProvider timeProvider) : IRelogioAplicacao
{
    private static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
    // O banco do desktop armazena datetime sem offset, no horário local brasileiro.
    public DateTime Agora => TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), Fuso).DateTime;
}
