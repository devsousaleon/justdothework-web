namespace JustDoTheWork.Infrastructure;

public sealed class RelogioAplicacao(TimeProvider timeProvider)
{
    private static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
    // O banco do desktop armazena datetime sem offset, no horário local brasileiro.
    public DateTime Agora => TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), Fuso).DateTime;
}
