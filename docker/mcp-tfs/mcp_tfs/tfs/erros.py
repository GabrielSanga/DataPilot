"""Falhas ao consultar o TFS. Nenhuma carrega corpo de resposta, URL completa ou credencial."""


class ErroTfs(Exception):
    """Base das falhas do TFS."""


class NaoConfigurado(ErroTfs):
    """Falta endereço, coleção, usuário ou senha."""


class FalhaAutenticacao(ErroTfs):
    """O TFS recusou o usuário de serviço (401), ou a pausa depois de uma recusa ainda vale."""


class NaoEncontrado(ErroTfs):
    """O TFS respondeu 404."""


class SemResposta(ErroTfs):
    """Tempo esgotado ou falha de conexão."""


class ArquivoGrandeDemais(ErroTfs):
    """O conteúdo passou do limite de download."""


class ErroDoServidor(ErroTfs):
    """Qualquer outra resposta que não seja 200."""

    def __init__(self, status: int):
        super().__init__(f"HTTP {status}")
        self.status = status
