# Proxy do ambiente, com a lista de destinos (squid.conf) dentro da imagem. As regras locais (TFS) são montadas pelo compose.
FROM ubuntu/squid:6.6-24.04_edge
COPY squid.conf /etc/squid/squid.conf
# O squid não inicia se o include das regras não achar nenhum arquivo, e a pasta local pode estar vazia.
RUN mkdir -p /etc/squid/regras/padrao && touch /etc/squid/regras/padrao/vazio.conf
