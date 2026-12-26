// Hook de inicio de sessao: cria <pasta>/<session_id>.json, que o painel le para conhecer a sessao.
//
// Uso:
//   node /opt/painel/hook.mjs <agente> [pasta]
//
// O agente envia o evento em JSON pela entrada padrao. O hook nunca pode atrapalhar o agente:
//   - nao escreve na saida padrao, que viraria contexto do modelo;
//   - termina sempre com codigo 0, porque o codigo 2 bloqueia a acao do agente.
import { existsSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { text } from 'node:stream/consumers';

const PASTA_PADRAO = '/status';
const FORMATO_AGENTE = /^[a-z]+$/;
const FORMATO_SESSAO = /^[A-Za-z0-9_-]{1,100}$/;
const FORMATO_GUID = /^[0-9a-f]{8}-([0-9a-f]{4}-){3}[0-9a-f]{12}$/i;

// Os agentes conhecidos sao os que tem arquivo em agentes/.
function agenteConhecido(agente) {
    return FORMATO_AGENTE.test(agente) && existsSync(new URL(`agentes/${agente}.sh`, import.meta.url));
}

// O session_id vira nome de arquivo, por isso o formato e restrito.
function inicioDeSessao(evento) {
    return evento?.hook_event_name === 'SessionStart' && typeof evento.session_id === 'string' && FORMATO_SESSAO.test(evento.session_id);
}

// Sem arquivo de conversa, a sessao e interna do agente e nao pode ser retomada, como a que o Codex abre para gerar o titulo.
function temConversa(evento) {
    return Boolean(evento.transcript_path);
}

// ID do lancamento pendente do painel. So existe na sessao nova de um agente que cria o proprio ID.
function lerLancamento() {
    const id = process.env.DATAPILOT_LANCAMENTO;
    return FORMATO_GUID.test(id) ? id : undefined;
}

// So estes campos sao gravados: o resto do evento pode ter conteudo da conversa.
function montarSessao(agente, evento) {
    return {
        agente,
        session_id: evento.session_id,
        cwd: String(evento.cwd ?? ''),
        lancamento: lerLancamento(),
    };
}

// "wx" so cria: na retomada o arquivo ja existe e continua como esta, com a data de inicio da sessao.
function gravarSessao(pasta, sessao) {
    writeFileSync(join(pasta, `${sessao.session_id}.json`), JSON.stringify(sessao), { flag: 'wx' });
}

async function main() {
    const [agente, pasta = PASTA_PADRAO] = process.argv.slice(2);
    if (!agenteConhecido(agente)) return;

    const evento = JSON.parse(await text(process.stdin));
    if (!inicioDeSessao(evento) || !temConversa(evento)) return;

    gravarSessao(pasta, montarSessao(agente, evento));
}

try {
    await main();
} catch {
    // Nenhuma falha pode chegar ao agente.
}
