using JustDoTheWork.Domain.Entities;

namespace JustDoTheWork.Domain;

public static class PoliticaAtividade
{
    public static bool PodeEditar(Atividade atividade)
        => atividade.Status is StatusAtividade.Analise or StatusAtividade.Pendente or StatusAtividade.Executando or StatusAtividade.Pausado;

    public static bool PodeCancelar(Atividade atividade, int usuarioId, string perfil)
        => (string.Equals(perfil, FluxoAtividade.TechLead, StringComparison.OrdinalIgnoreCase) && FluxoAtividade.EstaAberta(atividade.Status)) || PodeMovimentar(atividade, usuarioId, perfil);

    public static bool PodeAssumir(Atividade atividade, int usuarioId, string perfil)
        => atividade.Status == StatusAtividade.Pendente && atividade.Etapa is EtapaAtividade.Desenvolvedor or EtapaAtividade.QATester &&
           (atividade.Etapa != EtapaAtividade.Desenvolvedor || !atividade.RetornoExclusivo || atividade.UsuarioResponsavelId == usuarioId) &&
           string.Equals(perfil, FluxoAtividade.TipoUsuarioPorEtapa(atividade.Etapa), StringComparison.OrdinalIgnoreCase);

    public static bool PodeMovimentar(Atividade atividade, int usuarioId, string perfil)
        => atividade.UsuarioResponsavelId == usuarioId && FluxoAtividade.EstaAberta(atividade.Status) &&
           (atividade.Etapa == EtapaAtividade.Historiador || atividade.Status != StatusAtividade.Pendente) &&
           string.Equals(perfil, FluxoAtividade.TipoUsuarioPorEtapa(atividade.Etapa), StringComparison.OrdinalIgnoreCase);
}
