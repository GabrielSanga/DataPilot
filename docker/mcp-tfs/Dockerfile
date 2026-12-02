# Servidor MCP de leitura do TFS. So este container tem a senha e a rota (pelo proxy) ate o TFS.
#
#   docker build docker/mcp-tfs                  imagem final
#   docker build --target teste docker/mcp-tfs   roda os testes

FROM python:3.12-slim@sha256:5b5fe805d367f8f5a359ded6ab2652b7f9a206453ee6ee789c0045ba6ec15016 AS base
ENV PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1
WORKDIR /app
COPY requirements.txt .
RUN pip install --no-cache-dir --require-hashes -r requirements.txt
COPY mcp_tfs ./mcp_tfs

FROM base AS teste
COPY requirements-teste.txt .
RUN pip install --no-cache-dir --require-hashes -r requirements-teste.txt
COPY tests ./tests
RUN python -m pytest -q tests

FROM base AS final
RUN useradd --system --uid 10001 --no-create-home mcp
USER mcp
EXPOSE 8000
CMD ["python", "-m", "mcp_tfs.servidor"]
