const moeda = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
const dialogo = document.querySelector('dialog');

const paineis = {
    hospedes: {
        nome: 'hóspede',
        mensagemVazia: 'Nenhum hóspede cadastrado.',
        colunas: hospede => [hospede.nome, hospede.cpf, hospede.email, hospede.telefone]
    },
    quartos: {
        nome: 'quarto',
        metodoEdicao: 'PUT',
        mensagemVazia: 'Nenhum quarto cadastrado.',
        colunas: quarto => [
            quarto.numero,
            quarto.tipo === 'Suite' ? 'Suíte' : quarto.tipo,
            quarto.capacidade,
            moeda.format(quarto.valorDiaria),
            quarto.ativo ? 'Ativo' : 'Inativo'
        ]
    },
    reservas: {
        nome: 'reserva',
        mensagemVazia: 'Nenhuma reserva cadastrada.',
        colunas: reserva => [
            paineis.hospedes.registros.find(hospede => hospede.id === reserva.hospedeId)?.nome ?? reserva.hospedeId,
            paineis.quartos.registros.find(quarto => quarto.id === reserva.quartoId)?.numero ?? reserva.quartoId,
            reserva.dataEntrada.split('-').reverse().join('/'),
            reserva.dataSaida.split('-').reverse().join('/'),
            reserva.noites,
            reserva.quantidadeHospedes,
            moeda.format(reserva.valorTotal),
            reserva.status === 'EmAndamento' ? 'Em andamento' : reserva.status
        ]
    }
};

async function enviarRequisicao(rota, opcoes) {
    const resposta = await fetch(rota, opcoes);
    if (!resposta.ok) {
        const erro = await resposta.json().catch(() => null);
        throw new Error(erro?.mensagem || `Erro na API (HTTP ${resposta.status}).`);
    }
    return resposta;
}

async function requisitar(rota, metodo = 'GET', dados, cabecalhos = {}) {
    const opcoes = { method: metodo, headers: cabecalhos };
    if (dados !== undefined) {
        opcoes.headers['Content-Type'] = 'application/json';
        opcoes.body = JSON.stringify(dados);
    }

    const resposta = await enviarRequisicao(rota, opcoes);
    if (resposta.status !== 204) {
        return resposta.json();
    }
}

function rotaHospedes(handler, id) {
    const parametros = new URLSearchParams({ handler });
    if (id) {
        parametros.set('id', id);
    }
    return `?${parametros}`;
}

function enviarHospede(handler, id, dados) {
    const token = paineis.hospedes.formulario.elements.__RequestVerificationToken.value;
    return requisitar(rotaHospedes(handler, id), 'POST', dados, { RequestVerificationToken: token });
}

function mostrarMensagem(elemento, mensagem, erro = false) {
    elemento.textContent = mensagem;
    elemento.hidden = !mensagem;
    elemento.classList.toggle('erro', erro);
}

function adicionarBotao(celula, rotulo, acao) {
    const botao = document.createElement('button');
    botao.type = 'button';
    botao.textContent = rotulo;
    botao.dataset.acao = acao;
    celula.append(botao);
}

function renderizarLista(painel) {
    const corpo = painel.tabela.querySelector('tbody');
    corpo.replaceChildren();

    for (const registro of painel.registros) {
        const linha = corpo.insertRow();
        linha.dataset.id = registro.id;
        for (const valor of painel.colunas(registro)) {
            linha.insertCell().textContent = valor;
        }

        const acoes = linha.insertCell();
        acoes.className = 'acoes';
        adicionarBotao(acoes, 'Ver', 'ver');
        if (painel.metodoEdicao) {
            adicionarBotao(acoes, 'Editar', 'editar');
        }
        if (painel === paineis.quartos) {
            const acao = registro.ativo ? 'desativar' : 'ativar';
            adicionarBotao(acoes, registro.ativo ? 'Desativar' : 'Ativar', acao);
        }
        if (painel === paineis.reservas && registro.status === 'Confirmada') {
            adicionarBotao(acoes, 'Check-in', 'check-in');
            adicionarBotao(acoes, 'Cancelar reserva', 'cancelar');
        }
        if (painel === paineis.reservas && registro.status === 'EmAndamento') {
            adicionarBotao(acoes, 'Check-out', 'check-out');
        } else {
            adicionarBotao(acoes, 'Excluir', 'excluir');
        }
    }

    painel.tabela.hidden = painel.registros.length === 0;
}

function preencherOpcoes(campo, registros, texto) {
    const selecao = campo.value;
    campo.replaceChildren(new Option('Selecione', ''));
    for (const registro of registros) {
        campo.add(new Option(texto(registro), registro.id));
    }
    if (registros.some(registro => registro.id === selecao)) {
        campo.value = selecao;
    }
}

function atualizarHospedes() {
    const painel = paineis.hospedes;
    painel.registros = Array.from(painel.tabela.querySelectorAll('tbody tr'), linha => ({
        id: linha.dataset.id,
        nome: linha.cells[0].textContent
    }));
    painel.tabela.hidden = painel.registros.length === 0;
    preencherOpcoes(paineis.reservas.formulario.elements.hospedeId, painel.registros, hospede => hospede.nome);
    renderizarLista(paineis.reservas);
}

async function carregarLista(painel) {
    mostrarMensagem(painel.statusLista, 'Carregando…');
    try {
        if (painel === paineis.hospedes) {
            const resposta = await enviarRequisicao(rotaHospedes('ListarHospedes'));
            painel.tabela.querySelector('tbody').innerHTML = await resposta.text();
            atualizarHospedes();
        } else {
            painel.registros = await requisitar(painel.rota);
            renderizarLista(painel);
        }
        mostrarMensagem(painel.statusLista, painel.registros.length ? '' : painel.mensagemVazia);

        if (painel === paineis.quartos) {
            const ativos = painel.registros.filter(quarto => quarto.ativo);
            preencherOpcoes(paineis.reservas.formulario.elements.quartoId, ativos, quarto => `Quarto ${quarto.numero}`);
            renderizarLista(paineis.reservas);
        }
    } catch (erro) {
        mostrarMensagem(painel.statusLista, erro.message, true);
    }
}

function definirEdicao(painel, registro = null) {
    const formulario = painel.formulario;
    formulario.reset();
    painel.edicao = registro;

    const verbo = registro ? 'Editar' : 'Cadastrar';
    formulario.querySelector('[data-titulo-formulario]').textContent = `${verbo} ${painel.nome}`;
    const sair = formulario.querySelector('[data-acao="sair-da-edicao"]');
    if (sair) {
        sair.hidden = !registro;
    }
    for (const campo of formulario.querySelectorAll('[data-somente-cadastro]')) {
        campo.disabled = Boolean(registro);
    }
    if (registro) {
        for (const campo of formulario.querySelectorAll('fieldset [name]')) {
            campo.value = registro[campo.name];
        }
        formulario.querySelector('input:not([disabled]), select:not([disabled])').focus();
    }
}

function mostrarDetalhes(painel, registro) {
    dialogo.querySelector('h2').textContent = painel.secao.querySelector('h2').textContent;
    const lista = dialogo.querySelector('dl');
    lista.replaceChildren();

    const cabecalhos = Array.from(painel.tabela.querySelectorAll('th'));
    const valores = painel.colunas(registro);
    const detalhes = valores.map((valor, indice) => [cabecalhos[indice].textContent, valor]);
    detalhes.push(['ID', registro.id]);
    for (const [rotulo, valor] of detalhes) {
        const termo = document.createElement('dt');
        termo.textContent = rotulo;
        const descricao = document.createElement('dd');
        descricao.textContent = valor;
        lista.append(termo, descricao);
    }
    dialogo.showModal();
}

async function executar(painel, operacao) {
    if (painel.ocupado) {
        return;
    }
    painel.ocupado = true;
    mostrarMensagem(painel.status, '');
    try {
        await operacao();
    } catch (erro) {
        mostrarMensagem(painel.status, erro.message, true);
    } finally {
        painel.ocupado = false;
    }
}

async function salvar(painel) {
    const formulario = painel.formulario;
    const edicao = painel.edicao;
    const hospedes = painel === paineis.hospedes;
    const valores = new FormData(formulario);
    valores.delete('__RequestVerificationToken');
    const dados = {};
    for (const [nome, valor] of valores) {
        const campo = formulario.elements.namedItem(nome);
        const valorConvertido = campo.type === 'number' ? campo.valueAsNumber : valor.trim();
        if (!hospedes || !edicao || edicao[nome] !== valorConvertido) {
            dados[nome] = valorConvertido;
        }
    }

    const campos = formulario.querySelector('fieldset');
    const botao = formulario.querySelector('button[type="submit"]');
    campos.disabled = true;
    botao.disabled = true;
    try {
        if (hospedes) {
            await enviarHospede(edicao ? 'AtualizarHospede' : 'CriarHospede', edicao?.id, dados);
        } else {
            const rota = edicao ? `${painel.rota}/${edicao.id}` : painel.rota;
            await requisitar(rota, edicao ? painel.metodoEdicao : 'POST', dados);
        }
        definirEdicao(painel);
        mostrarMensagem(painel.status, 'Registro salvo.');
        await carregarLista(painel);
    } finally {
        campos.disabled = false;
        botao.disabled = false;
    }
}

async function executarAcao(painel, botao) {
    const acao = botao.dataset.acao;
    if (acao === 'recarregar') {
        await carregarLista(painel);
        return;
    }
    if (acao === 'sair-da-edicao') {
        definirEdicao(painel);
        return;
    }

    const id = botao.closest('tr').dataset.id;
    const hospedes = painel === paineis.hospedes;
    const rota = hospedes ? rotaHospedes('ObterHospede', id) : `${painel.rota}/${id}`;
    if (acao === 'ver' || acao === 'editar') {
        const registro = await requisitar(rota);
        if (acao === 'ver') {
            mostrarDetalhes(painel, registro);
        } else {
            definirEdicao(painel, registro);
        }
        return;
    }

    if (acao === 'excluir') {
        if (!window.confirm('Excluir este registro?')) {
            return;
        }
        if (hospedes) {
            await enviarHospede('ExcluirHospede', id);
        } else {
            await requisitar(rota, 'DELETE');
        }
        if (painel.edicao?.id === id) {
            definirEdicao(painel);
        }
        mostrarMensagem(painel.status, 'Registro excluído.');
    } else {
        await requisitar(`${rota}/${acao}`, 'PATCH');
        mostrarMensagem(painel.status, 'Situação atualizada.');
    }
    await carregarLista(painel);
}

for (const [recurso, painel] of Object.entries(paineis)) {
    painel.rota = `/api/${recurso}`;
    painel.secao = document.getElementById(recurso);
    painel.formulario = painel.secao.querySelector('form');
    painel.status = painel.secao.querySelector('[data-status]');
    painel.statusLista = painel.secao.querySelector('[data-lista-status]');
    painel.tabela = painel.secao.querySelector('.tabela');
    painel.registros = [];

    painel.formulario.addEventListener('submit', evento => {
        evento.preventDefault();
        executar(painel, () => salvar(painel));
    });
    painel.secao.addEventListener('click', evento => {
        const botao = evento.target.closest('button[data-acao]');
        if (botao) {
            executar(painel, () => executarAcao(painel, botao));
        }
    });
}

atualizarHospedes();
for (const painel of [paineis.quartos, paineis.reservas]) {
    executar(painel, () => carregarLista(painel));
}
