// Consulta de mensagens IoT por Ajax: envia o filtro e injeta o HTML devolvido pelo controller.
$(function () {
    $('#formConsulta').on('submit', function (e) {
        e.preventDefault();      // evita recarregar a página
        consultarMensagens();
    });

    if ($('#deviceId').val())
        consultarMensagens();    // consulta inicial (últimos registros)
});

function consultarMensagens() {
    $('#resultado').html('<div class="text-muted">Consultando...</div>');

    $.ajax({
        url: $('#formConsulta').data('url'),
        type: 'GET',
        data: {
            deviceId: $('#deviceId').val(),
            dataInicial: $('#dataInicial').val(),
            dataFinal: $('#dataFinal').val()
        },
        success: function (retorno) {
            $('#resultado').html(retorno);
        },
        error: function () {
            $('#resultado').html('<div class="alert alert-danger">Falha ao consultar o servidor.</div>');
        }
    });
}