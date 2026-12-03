using SistemaBancario.Api.DTOs;

namespace SistemaBancario.Api.Data;

public interface IBancoRepository
{
    Task<(string id, string nome, string cpf)?> Login(string cpf, string senha);
    Task<string> Registrar(string nome, string cpf, string senha, string? endereco, DateTime? nascimento);
    Task<List<ContaResponse>> Contas(string titularId);
    Task<ContaResponse?> Conta(string titularId, string numero);
    Task<ContaResponse> Criar(string titularId, string tipo);
    Task<bool> Atualizar(string titularId, string numero, string tipo);
    Task<bool> Excluir(string titularId, string numero);
    Task<MovimentacaoResultado?> Movimentar(string titularId, string numero, decimal valor, bool credito);
    Task<RendimentoResultado?> AplicarRendimento(string titularId, string numero);
    Task<EmprestimoResultado?> RealizarEmprestimo(string titularId, string numero, decimal valor);
    Task<List<TransacaoResponse>?> Historico(string titularId, string numero);
}
