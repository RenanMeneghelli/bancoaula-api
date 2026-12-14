namespace BancoAula.Api.Models;

// Resultados possíveis ao tentar encerrar uma conta.
public enum ResultadoEncerramentoConta
{
    Encerrada,
    NaoEncontrada,
    SaldoDiferenteDeZero,
    EmprestimoAprovadoEmAberto,
    CartaoAtivoVinculado
}