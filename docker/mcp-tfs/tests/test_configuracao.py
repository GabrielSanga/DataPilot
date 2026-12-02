import pytest

from mcp_tfs.configuracao import carregar

AMBIENTE = {"TFS_URL": "http://192.168.100.214:8080/tfs", "TFS_COLECAO": "Projects", "TFS_USUARIO": "DATAVALE\\svc-ia"}


@pytest.fixture
def senha(tmp_path):
    arquivo = tmp_path / "tfs_senha"
    arquivo.write_text("s3nh@-longa\n", encoding="utf-8")
    return arquivo


def test_configuracao_completa(senha):
    config, faltas = carregar(AMBIENTE, senha)
    assert faltas == []
    assert config.base == "http://192.168.100.214:8080/tfs/Projects"
    assert config.senha == "s3nh@-longa"
    assert "s3nh@" not in repr(config)


@pytest.mark.parametrize("chave", ["TFS_URL", "TFS_COLECAO", "TFS_USUARIO"])
def test_variavel_ausente(chave, senha):
    ambiente = {k: v for k, v in AMBIENTE.items() if k != chave}
    config, faltas = carregar(ambiente, senha)
    assert config is None
    assert len(faltas) == 1 and faltas[0].startswith(chave)


def test_senha_gravada_pelo_powershell_com_bom(tmp_path):
    arquivo = tmp_path / "tfs_senha"
    arquivo.write_bytes("﻿s3nh@-longa\r\n".encode("utf-8"))
    config, _ = carregar(AMBIENTE, arquivo)
    assert config.senha == "s3nh@-longa"


def test_senha_ausente(tmp_path):
    config, faltas = carregar(AMBIENTE, tmp_path / "nao-existe")
    assert config is None
    assert faltas == [f"senha em {tmp_path / 'nao-existe'}"]


def test_faltas_nunca_trazem_valores(tmp_path):
    ambiente = {"TFS_URL": "ftp://errado", "TFS_COLECAO": "nome com espaço", "TFS_USUARIO": ""}
    _, faltas = carregar(ambiente, tmp_path / "x")
    texto = " ".join(faltas)
    assert "ftp://errado" not in texto and "nome com espaço" not in texto
    assert len(faltas) == 4
