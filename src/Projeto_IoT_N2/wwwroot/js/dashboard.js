// Dashboard: indicadores, gráficos e situação dos dispositivos, tudo atualizado por Ajax.
var INTERVALO_MS = 15000;     // atualização automática
var graficos = {};
var temporizador = null;

$(function () {
    graficos.temperatura = criaGrafico('gfTemperatura', 'Temperatura (°C)', '#dc3545');
    graficos.umidade = criaGrafico('gfUmidade', 'Umidade (%)', '#007bff');
    graficos.luminosidade = criaGrafico('gfLuminosidade', 'Luminosidade', '#e0a800');

    $('#deviceId, #periodo').on('change', atualizaTudo);
    $('#btnAtualizar').on('click', atualizaTudo);
    $('#auto').on('change', configuraTemporizador);

    atualizaTudo();
    configuraTemporizador();
});

function configuraTemporizador() {
    if (temporizador) { clearInterval(temporizador); temporizador = null; }
    if ($('#auto').is(':checked'))
        temporizador = setInterval(atualizaTudo, INTERVALO_MS);
}

function atualizaTudo() {
    $('#alerta').empty();
    carregaDispositivos();
    if (!$('#deviceId').val()) return;   // sem dispositivo selecionado
    carregaAtual();
    carregaSeries();
}

// ---------- Indicadores ----------
function carregaAtual() {
    $.ajax({
        url: $('#dashboard').data('urlAtual'),
        type: 'GET',
        data: { deviceId: $('#deviceId').val() },
        success: function (r) {
            if (r.erro) { limpaIndicadores(); mostraAviso(r.msg, 'warning'); return; }

            $('#vTemperatura').text(formataNumero(r.temperatura, ' °C'));
            $('#vUmidade').text(formataNumero(r.umidade, ' %'));
            $('#vLuminosidade').text(formataNumero(r.luminosidade, ''));
            $('#vAtualizacao').text(r.dataAtualizacao ? new Date(r.dataAtualizacao).toLocaleString('pt-BR') : '—');

            if (r.online) {
                $('#vSituacao').text('Online').attr('class', 'badge badge-success');
            } else {
                var tempo = r.segundos != null ? ' há ' + humaniza(r.segundos) : '';
                $('#vSituacao').text('Sem atualização' + tempo).attr('class', 'badge badge-warning');
            }

            var ok = (r.alertaStatus || '').toUpperCase() === 'OK';
            $('#vAlerta').text(r.alertaStatus || '—').attr('class', 'badge ' + (ok ? 'badge-success' : 'badge-danger'));
            $('#vAlertaInfo').text(r.alertaInfo && !ok ? r.alertaInfo : '');
        },
        error: function () { mostraAviso('Falha ao consultar os indicadores.', 'danger'); }
    });
}

function limpaIndicadores() {
    $('#vTemperatura, #vUmidade, #vLuminosidade, #vAtualizacao').text('—');
    $('#vSituacao, #vAlerta').text('—').attr('class', 'badge badge-secondary');
    $('#vAlertaInfo').text('');
}

// ---------- Gráficos ----------
function criaGrafico(canvasId, titulo, cor) {
    return new Chart(document.getElementById(canvasId), {
        type: 'line',
        data: {
            labels: [],
            datasets: [{ data: [], borderColor: cor, backgroundColor: cor, borderWidth: 2, pointRadius: 0, tension: 0.2, spanGaps: true }]
        },
        options: {
            animation: false,
            responsive: true,
            plugins: { legend: { display: false }, title: { display: true, text: titulo } },
            scales: { x: { ticks: { maxTicksLimit: 6 } } }
        }
    });
}

function carregaSeries() {
    var periodo = $('#periodo').val();
    $.ajax({
        url: $('#dashboard').data('urlSeries'),
        type: 'GET',
        data: { deviceId: $('#deviceId').val(), periodo: periodo },
        success: function (r) {
            if (r.erro) { mostraAviso(r.msg, 'danger'); return; }
            if (r.vazio) { limpaGraficos(); mostraAviso(r.msg, 'info'); return; }

            var rotulos = r.instantes.map(function (iso) { return formataRotulo(iso, periodo); });
            atualizaGrafico(graficos.temperatura, rotulos, r.temperatura);
            atualizaGrafico(graficos.umidade, rotulos, r.umidade);
            atualizaGrafico(graficos.luminosidade, rotulos, r.luminosidade);
        },
        error: function () { mostraAviso('Falha ao consultar o histórico.', 'danger'); }
    });
}

function atualizaGrafico(grafico, rotulos, valores) {
    grafico.data.labels = rotulos;
    grafico.data.datasets[0].data = valores;
    grafico.update();
}

function limpaGraficos() {
    $.each(graficos, function (nome, g) { atualizaGrafico(g, [], []); });
}

// ---------- Dispositivos ----------
function carregaDispositivos() {
    $.ajax({
        url: $('#dashboard').data('urlDispositivos'),
        type: 'GET',
        success: function (r) {
            var tbody = $('#tbDispositivos').empty();
            if (r.erro) { mostraAviso(r.msg, 'danger'); return; }

            $.each(r.dispositivos, function (i, d) {
                var classe = d.situacao === 'Online' ? 'badge-success' : 'badge-warning';
                var data = d.ultimaAtualizacao ? new Date(d.ultimaAtualizacao).toLocaleString('pt-BR') : '—';
                tbody.append($('<tr>')
                    .append($('<td>').text(d.deviceId))
                    .append($('<td>').text(d.entidade))
                    .append($('<td>').text(data))
                    .append($('<td>').append($('<span>').addClass('badge ' + classe).text(d.situacao))));
            });
        },
        error: function () { mostraAviso('Falha ao consultar os dispositivos.', 'danger'); }
    });
}

// ---------- Auxiliares ----------
function mostraAviso(texto, tipo) {
    $('#alerta').append($('<div>').addClass('alert alert-' + tipo).text(texto));
}

function formataNumero(valor, sufixo) {
    return valor === null || valor === undefined ? '—' : valor.toLocaleString('pt-BR') + sufixo;
}

// A data chega em UTC (ISO); o navegador converte para o horário local do usuário
function formataRotulo(iso, periodo) {
    var d = new Date(iso);
    if (periodo === 'ultimos' || periodo === '1h')
        return d.toLocaleTimeString('pt-BR');
    return d.toLocaleString('pt-BR', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' });
}

function humaniza(segundos) {
    if (segundos < 60) return Math.floor(segundos) + ' s';
    if (segundos < 3600) return Math.floor(segundos / 60) + ' min';
    if (segundos < 86400) return Math.floor(segundos / 3600) + ' h';
    return Math.floor(segundos / 86400) + ' dia(s)';
}