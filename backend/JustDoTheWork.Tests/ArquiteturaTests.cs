using System.Xml.Linq;
using JustDoTheWork.Application.Services;
using JustDoTheWork.Domain;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class ArquiteturaTests
{
    [Theory]
    [InlineData("Domain", new string[] { })]
    [InlineData("Application", new[] { "Domain" })]
    [InlineData("Infrastructure", new[] { "Application" })]
    [InlineData("Api", new[] { "Application", "Infrastructure" })]
    public void ReferenciasDeProjetoApontamParaDentro(string camada, string[] dependencias)
    {
        var projeto = CarregarProjeto(camada);
        var referencias = projeto.Descendants("ProjectReference")
            .Select(elemento => Path.GetFileNameWithoutExtension(elemento.Attribute("Include")!.Value))
            .OrderBy(nome => nome).ToArray();

        Assert.Equal(dependencias.Select(nome => $"JustDoTheWork.{nome}").OrderBy(nome => nome), referencias);
    }

    [Theory]
    [InlineData("Domain")]
    [InlineData("Application")]
    public void NucleoNaoDependeDePacotesDeInfraestrutura(string camada)
        => Assert.DoesNotContain(CarregarProjeto(camada).Descendants("PackageReference"), pacote =>
        {
            var nome = pacote.Attribute("Include")!.Value;
            return new[] { "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Microsoft.Data.SqlClient",
                "DocumentFormat.OpenXml", "HtmlToOpenXml", "BCrypt", "System.IO.Packaging" }
                .Any(prefixo => nome.StartsWith(prefixo, StringComparison.OrdinalIgnoreCase));
        });

    [Fact]
    public void AssembliesDoNucleoNaoReferenciamInfraestruturaOuApresentacao()
    {
        Assert.DoesNotContain(typeof(FluxoAtividade).Assembly.GetReferencedAssemblies(),
            referencia => referencia.Name!.StartsWith("JustDoTheWork."));
        Assert.Equal(["JustDoTheWork.Domain"], typeof(AtividadeService).Assembly.GetReferencedAssemblies()
            .Where(referencia => referencia.Name!.StartsWith("JustDoTheWork."))
            .Select(referencia => referencia.Name!).ToArray());
    }

    private static XDocument CarregarProjeto(string camada)
    {
        var diretorio = new DirectoryInfo(AppContext.BaseDirectory);
        while (diretorio is not null && !File.Exists(Path.Combine(diretorio.FullName, "JustDoTheWork.Web.sln")))
            diretorio = diretorio.Parent;
        Assert.NotNull(diretorio);
        return XDocument.Load(Path.Combine(diretorio.FullName, "backend", $"JustDoTheWork.{camada}", $"JustDoTheWork.{camada}.csproj"));
    }
}
