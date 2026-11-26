using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Configuration;

namespace Projeto_IoT_N2.Models
{
    /// <summary>Configurações do FIWARE lidas do appsettings.json (acesso estático, como a ConexaoBD da apostila).</summary>
    public class ConfiguracaoFiware
    {
        public string OrionUrl { get; set; }
        public string IotAgentUrl { get; set; }
        public string SthUrl { get; set; }
        public string Service { get; set; }
        public string ServicePath { get; set; }
        public string ApiKey { get; set; }
        public string EntidadeId { get; set; }
        public string EntidadeTipo { get; set; }
        public int TimeoutSegundos { get; set; } = 10;
        public int SthTamanhoPagina { get; set; } = 100;
        public int SthMaxPaginas { get; set; } = 10;

        /// <summary>Segundos sem atualização a partir dos quais o dispositivo é considerado sem comunicação.</summary>
        public int LimiteOfflineSegundos { get; set; } = 120;

        /// <summary>Entidades reais que o sistema não deixa editar nem excluir.</summary>
        public List<string> EntidadesProtegidas { get; set; } = new List<string>();

        public bool EhProtegida(string entidadeId) =>
            EntidadesProtegidas != null && EntidadesProtegidas.Any(e => string.Equals(e, entidadeId, StringComparison.Ordinal));

        public static ConfiguracaoFiware Atual { get; private set; }

        public static void Inicializa(IConfiguration configuration)
        {
            var cfg = new ConfiguracaoFiware();
            configuration.GetSection("Fiware").Bind(cfg);

            if (string.IsNullOrWhiteSpace(cfg.OrionUrl) || string.IsNullOrWhiteSpace(cfg.Service) ||
                string.IsNullOrWhiteSpace(cfg.ServicePath))
                throw new InvalidOperationException(
                    "Seção 'Fiware' do appsettings.json incompleta (OrionUrl, Service e ServicePath são obrigatórios).");

            if (cfg.SthTamanhoPagina < 1) cfg.SthTamanhoPagina = 100;
            if (cfg.SthMaxPaginas < 1) cfg.SthMaxPaginas = 10;
            if (cfg.LimiteOfflineSegundos < 1) cfg.LimiteOfflineSegundos = 120;

            Atual = cfg;
        }
    }
}