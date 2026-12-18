const moeda = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
const dialogo = document.querySelector('dialog');
const campoCpf = document.querySelector('#hospedes input[name="cpf"]');
const erroCpf = document.getElementById('erro-cpf');

const paineis = {
    hospedes: {
        nome: 'hóspede',
        colunas: hospede => [hospede.nome, formatarCpf(hospede.cpf), hospede.email, hospede.telefone]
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
        hospedes: [],
        quartos: [],
        colunas: reserva => [
            paineis.reservas.hospedes.find(hospede => hospede.id === reserva.hospedeId)?.nome ?? reserva.hospedeId,
            paineis.reservas.quartos.find(quarto => quarto.id === reserva.quartoId)?.numero ?? reserva.quartoId,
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

function extrairDigitosCpf(valor) {
    return valor.replace(/[^0-9]/g, '');
}

function formatarCpf(digitos) {
    return digitos.replace(/^(\d{3})(\d)/, '$1.$2')
        .replace(/^(\d{3}\.\d{3})(\d)/, '$1.$2')
        .replace(/^(\d{3}\.\d{3}\.\d{3})(\d)/, '$1-$2');
}

function calcularDigitoVerificadorCpf(digitos, quantidade) {
    let soma = 0;
    for (let i = 0; i < quantidade; i++) {
        soma += Number(digitos[i]) * (quantidade + 1 - i);
    }

    const resto = soma % 11;
    return resto < 2 ? 0 : 11 - resto;
}

function mostrarErroCpf(mensagem) {
    campoCpf.setCustomValidity(mensagem);
    if (mensagem) {
        campoCpf.setAttribute('aria-invalid', 'true');
    } else {
        campoCpf.removeAttribute('aria-invalid');
    }
    if (erroCpf.textContent !== mensagem) {
        erroCpf.textContent = mensagem;
    }
}

function validarCampoCpf(mostrarIncompleto) {
    const digitos = extrairDigitosCpf(campoCpf.value);
    if (digitos.length === 0) {
        mostrarErroCpf(mostrarIncompleto ? 'Informe o CPF.' : '');
    } else if (digitos.length !== 11) {
        mostrarErroCpf(mostrarIncompleto ? 'O CPF deve conter 11 dígitos.' : '');
    } else {
        const invalido = /^(\d)\1{10}$/.test(digitos) ||
            calcularDigitoVerificadorCpf(digitos, 9) !== Number(digitos[9]) ||
            calcularDigitoVerificadorCpf(digitos, 10) !== Number(digitos[10]);
        mostrarErroCpf(invalido ? 'CPF inválido.' : '');
    }

    return digitos.length === 11 && campoCpf.validity.valid;
}

campoCpf?.addEventListener('input', evento => {
    const valor = campoCpf.value;
    const digitos = extrairDigitosCpf(valor).slice(0, 11);
    const formatado = formatarCpf(digitos);
    if (valor !== formatado) {
        const digitosAntesDoCursor = extrairDigitosCpf(valor.slice(0, campoCpf.selectionStart)).slice(0, 11);
        let posicao = formatarCpf(digitosAntesDoCursor).length;
        if (evento.inputType === 'deleteContentForward' && /[.-]/.test(formatado.charAt(posicao))) {
            posicao++;
        }
        campoCpf.value = formatado;
        campoCpf.setSelectionRange(posicao, posicao);
    }
    validarCampoCpf(Boolean(erroCpf.textContent));
});

campoCpf?.addEventListener('blur', () => {
    validarCampoCpf(Boolean(campoCpf.value || erroCpf.textContent));
});

campoCpf?.addEventListener('invalid', evento => {
    evento.preventDefault();
    validarCampoCpf(true);
    if (campoCpf.form.querySelector(':invalid:not(fieldset)') === campoCpf) {
        campoCpf.focus();
    }
});

campoCpf?.form.addEventListener('reset', () => mostrarErroCpf(''));

function adicionarBotao(celula, rotulo, acao) {
    const botao = document.createElement('button');
    botao.type = 'button';
    botao.textContent = rotulo;
    botao.dataset.acao = acao;
    celula.append(botao);
}

function renderizarLista(painel, registros) {
    const corpo = painel.tabela.querySelector('tbody');
    corpo.replaceChildren();

    for (const registro of registros) {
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

    painel.tabela.hidden = registros.length === 0;
    if (painel === paineis.reservas) {
        painel.exportarCsv.disabled = painel.tabela.hidden;
    }
}

function formatarCampoCsv(texto) {
    // A aspa inicial impede que planilhas interpretem campos de texto como fórmulas.
    const valor = /^\s*[=+@-]|^[\t\r\n]/.test(texto) ? `'${texto}` : texto;
    return `"${valor.replaceAll('"', '""')}"`;
}

function exportarReservasCsv(tabela) {
    const linhas = Array.from(tabela.querySelector('table').rows, linha =>
        Array.from(linha.querySelectorAll('th:not(.acoes), td:not(.acoes)'), celula =>
            formatarCampoCsv(celula.textContent)).join(';'));

    const arquivo = new Blob(['\uFEFF', linhas.join('\r\n'), '\r\n'], { type: 'text/csv;charset=utf-8' });
    const url = URL.createObjectURL(arquivo);
    const link = document.createElement('a');
    link.href = url;
    link.download = 'reservas.csv';
    document.body.append(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(url), 0);
}

function criarBotaoPagina(numero, rotulo, desativado = false) {
    const botao = document.createElement('button');
    botao.type = 'button';
    botao.dataset.pagina = numero;
    botao.textContent = rotulo;
    botao.disabled = desativado;
    return botao;
}

function renderizarPaginacao(controles, resultado) {
    const { paginaAtual, tamanhoPagina, totalRegistros, totalPaginas,
        temPaginaAnterior, temProximaPagina, itens } = resultado;
    controles.dataset.paginaAtual = paginaAtual;
    controles.hidden = totalRegistros === 0;
    for (const opcao of controles.querySelector('[data-tamanho]').options) {
        opcao.defaultSelected = Number(opcao.value) === tamanhoPagina;
    }

    const inicio = (paginaAtual - 1) * tamanhoPagina;
    controles.querySelector('[data-faixa]').textContent = totalRegistros
        ? `${inicio + 1} a ${inicio + itens.length} de ${totalRegistros}`
        : '';

    const navegacao = controles.querySelector('nav');
    navegacao.replaceChildren(criarBotaoPagina(paginaAtual - 1, 'Anterior', !temPaginaAnterior));
    const primeira = Math.max(1, Math.min(paginaAtual - 2, totalPaginas - 4));
    const ultima = Math.min(totalPaginas, primeira + 4);
    for (let numero = primeira; numero <= ultima; numero++) {
        const botao = criarBotaoPagina(numero, numero);
        botao.setAttribute('aria-label', `Página ${numero}`);
        if (numero === paginaAtual) {
            botao.setAttribute('aria-current', 'page');
        }
        navegacao.append(botao);
    }
    navegacao.append(criarBotaoPagina(paginaAtual + 1, 'Próxima', !temProximaPagina));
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

async function carregarTodasAsPaginas(rota) {
    const registros = [];
    for (let pagina = 1; ; pagina++) {
        const resultado = await requisitar(`${rota}?pagina=${pagina}&tamanhoPagina=100`);
        registros.push(...resultado.itens);
        if (!resultado.temProximaPagina) return registros;
    }
}

async function carregarOpcoesReserva(painel) {
    const [hospedes, quartos] = await Promise.allSettled([
        carregarTodasAsPaginas('/api/hospedes'),
        carregarTodasAsPaginas('/api/quartos')
    ]);
    const campos = painel.formulario.elements;
    if (hospedes.status === 'fulfilled') {
        painel.hospedes = hospedes.value;
        preencherOpcoes(campos.hospedeId, painel.hospedes, hospede => hospede.nome);
    }
    if (quartos.status === 'fulfilled') {
        painel.quartos = quartos.value;
        const ativos = painel.quartos.filter(quarto => quarto.ativo);
        preencherOpcoes(campos.quartoId, ativos, quarto => `Quarto ${quarto.numero}`);
    }

    const mensagens = [hospedes, quartos]
        .filter(resultado => resultado.status === 'rejected')
        .map(resultado => resultado.reason.message);
    mostrarMensagem(painel.secao.querySelector('[data-opcoes-status]'), [...new Set(mensagens)].join(' '), true);
}

async function carregarLista(painel, atualizarOpcoes = false, pagina = null) {
    mostrarMensagem(painel.statusLista, 'Carregando…');
    const opcoes = painel === paineis.reservas && atualizarOpcoes ? carregarOpcoesReserva(painel) : undefined;
    try {
        const controles = painel.secao.querySelector('[data-pagina-atual]');
        const parametros = new URLSearchParams({
            pagina: pagina ?? controles.dataset.paginaAtual,
            tamanhoPagina: controles.querySelector('[data-tamanho]').value
        });
        if (painel.busca) {
            parametros.set('busca', painel.busca);
        }

        if (painel === paineis.hospedes) {
            const grid = painel.secao.querySelector('[data-grid]');
            parametros.set('handler', 'ListarHospedes');
            const resposta = await enviarRequisicao(`?${parametros}`);
            grid.innerHTML = await resposta.text();
            painel.tabela = grid.querySelector('.tabela');
        } else {
            let [resultado] = await Promise.all([requisitar(`${painel.rota}?${parametros}`), opcoes]);
            // A exclusão do último item pode remover a página atual.
            const ultima = Math.max(1, resultado.totalPaginas);
            if (resultado.paginaAtual > ultima) {
                parametros.set('pagina', ultima);
                resultado = await requisitar(`${painel.rota}?${parametros}`);
            }
            renderizarLista(painel, resultado.itens);
            renderizarPaginacao(controles, resultado);
        }
        if (pagina !== null) {
            painel.tabela.focus();
        }
        mostrarMensagem(painel.statusLista, painel.tabela.hidden ? painel.mensagemVazia : '');
    } catch (erro) {
        mostrarMensagem(painel.statusLista, erro.message, true);
        await opcoes;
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
            const valor = registro[campo.name];
            campo.value = campo === campoCpf ? formatarCpf(extrairDigitosCpf(valor)) : valor;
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
    const tamanho = painel.secao.querySelector('[data-tamanho]');
    if (tamanho) tamanho.disabled = true;
    mostrarMensagem(painel.status, '');
    try {
        await operacao();
    } catch (erro) {
        mostrarMensagem(painel.status, erro.message, true);
    } finally {
        painel.ocupado = false;
        if (tamanho) {
            tamanho.disabled = false;
            tamanho.value = tamanho.querySelector('[selected]').value;
        }
    }
}

async function salvar(painel) {
    const formulario = painel.formulario;
    const edicao = painel.edicao;
    const hospedes = painel === paineis.hospedes;
    if (hospedes && !edicao && !validarCampoCpf(true)) {
        campoCpf.focus();
        return;
    }

    const valores = new FormData(formulario);
    valores.delete('__RequestVerificationToken');
    const dados = {};
    for (const [nome, valor] of valores) {
        const campo = formulario.elements.namedItem(nome);
        const valorConvertido = campo === campoCpf ? extrairDigitosCpf(valor) :
            campo.type === 'number' ? campo.valueAsNumber : valor.trim();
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
    if (acao === 'exportar-csv') {
        exportarReservasCsv(painel.tabela);
        return;
    }
    if (acao === 'recarregar') {
        await carregarLista(painel, true);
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

const secao = document.querySelector('main > section');
const painelAtual = paineis[secao.id];
painelAtual.rota = `/api/${secao.id}`;
painelAtual.secao = secao;
painelAtual.formulario = secao.querySelector('form');
painelAtual.status = secao.querySelector('[data-status]');
painelAtual.statusLista = secao.querySelector('[data-lista-status]');
painelAtual.tabela = secao.querySelector('.tabela');
painelAtual.exportarCsv = secao.querySelector('[data-acao="exportar-csv"]');
painelAtual.busca = secao.querySelector('[name="busca"]').defaultValue;
if (painelAtual === paineis.hospedes) {
    painelAtual.mensagemVazia = secao.querySelector('[data-grid]').dataset.mensagemVazia;
} else if (painelAtual.busca) {
    painelAtual.mensagemVazia = 'Nenhum resultado para esta busca.';
}

painelAtual.formulario.addEventListener('submit', evento => {
    evento.preventDefault();
    executar(painelAtual, () => salvar(painelAtual));
});
secao.addEventListener('change', evento => {
    if (evento.target.matches('[data-tamanho]')) {
        executar(painelAtual, () => carregarLista(painelAtual, false, 1));
    }
});
secao.addEventListener('click', evento => {
    const destino = evento.target.closest('[data-pagina]');
    if (destino) {
        executar(painelAtual, () => carregarLista(painelAtual, false, destino.dataset.pagina));
        return;
    }
    const botao = evento.target.closest('button[data-acao]');
    if (botao) {
        executar(painelAtual, () => executarAcao(painelAtual, botao));
    }
});

if (painelAtual !== paineis.hospedes) {
    executar(painelAtual, () => carregarLista(painelAtual, true));
}
