# MCP do Team Foundation Server

Servidor MCP, em Python, com cinco funções **somente leitura** sobre o TFS 2015: listar changesets, ver um changeset, ver o diff, ler um arquivo e ver o histórico dele.

Endereço, coleção e usuário vêm das variáveis `TFS_URL`, `TFS_COLECAO` e `TFS_USUARIO`; a senha, do arquivo `/run/segredos/tfs_senha`.

Rodar os testes, na raiz do repositório:

```powershell
docker build --target teste mcps\tfs
```

- Organização do código: [arquitetura.md](../../docs/arquitetura.md)
- Dependências: [desenvolvimento.md](../../docs/desenvolvimento.md)
- Configurar o acesso: [instalacao-container.md](../../docs/instalacao-container.md)
