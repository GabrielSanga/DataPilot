// Hook de inicio de sessao do DataPilot no container.
//
//   node /opt/painel/hook.mjs <claude|codex> [pasta de status]
//
// Le o evento de hook pela entrada padrao (JSON em UTF-8) e, no SessionStart, cria <pasta>/<session_id>.json uma unica vez.
//
// Regras que nao podem ser quebradas:
//   - nunca escrever na saida padrao (no SessionStart ela vira contexto do modelo);
//   - sempre terminar com codigo 0 (codigo 2 bloqueia a acao do agente);
//   - gravar somente os campos do contrato, nada mais do conteudo do evento.
import { statSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

async function registrar(agente = 'claude', pasta = '/status') {
    if (agente !== 'claude' && agente !== 'codex') return;

    process.stdin.setEncoding('utf8');
    let texto = '';
    for await (const parte of process.stdin) texto += parte;
    const ev = JSON.parse(texto);
    if (ev?.hook_event_name !== 'SessionStart') return;

    // O identificador vira nome de arquivo: so letras, digitos, "_" e "-".
    const id = ev.session_id;
    if (typeof id !== 'string' || !/^[A-Za-z0-9_-]{1,100}$/.test(id)) return;
    if (!statSync(pasta).isDirectory()) return;

    // GUID do lancamento, que o abrir.sh define so no Codex novo. O painel vincula a sessao por ele.
    const guid = /^[0-9a-f]{8}-([0-9a-f]{4}-){3}[0-9a-f]{12}$/i;
    const valor = process.env.DATAPILOT_LANCAMENTO;
    const lancamento = guid.test(valor) ? valor : undefined;

    // Criacao exclusiva: na retomada o arquivo ja existe e fica como esta, com a data de criacao do inicio.
    writeFileSync(join(pasta, `${id}.json`), JSON.stringify({ agente, session_id: id, cwd: String(ev.cwd ?? ''), lancamento }), { flag: 'wx' });
}

// Nenhuma falha pode chegar ao agente.
await registrar(...process.argv.slice(2)).catch(() => {});
