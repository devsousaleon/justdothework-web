using System.Text;
using JustDoTheWork.Entity;

namespace JustDoTheWork.Controller;

public interface ISenhaService
{
    string GerarHash(string senha);
    bool Verificar(string senha, string hash);
}

public sealed class SenhaService : ISenhaService
{
    public bool Verificar(string senha, string hash)
    {
        if (Encoding.UTF8.GetByteCount(senha) > 72) return false;
        try { return BCrypt.Net.BCrypt.Verify(senha, hash); }
        catch (BCrypt.Net.SaltParseException) { return false; }
        catch (ArgumentException) { return false; }
    }

    public string GerarHash(string senha)
    {
        if (string.IsNullOrWhiteSpace(senha) || Encoding.UTF8.GetByteCount(senha) > 72)
            throw new ExcecaoNegocio(ErroNegocio.Validacao, "Informe uma senha com até 72 bytes em UTF-8.");
        return BCrypt.Net.BCrypt.HashPassword(senha, workFactor: 12);
    }
}
