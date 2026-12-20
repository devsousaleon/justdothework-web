namespace JustDoTheWork.Application.Abstractions.Security;

public interface ISenhaService
{
    string GerarHash(string senha);
    bool Verificar(string senha, string? hash);
}
