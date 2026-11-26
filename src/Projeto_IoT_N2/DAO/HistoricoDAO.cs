using Newtonsoft.Json.Linq;
using Projeto_IoT_N2.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

namespace Projeto_IoT_N2.DAO
{
    /// <summary>Consulta os valores históricos armazenados pelo STH-Comet.</summary>
    public class HistoricoDAO
    {
        /// <summary>
        /// Fica true quando algum atributo atingiu o limite de páginas e ainda
        /// havia mais registros no período (o resultado foi cortado).
        /// </summary>
        public bool Truncado { get; private set; }

        public async Task<List<MensagemHistoricaViewModel>> Consulta(
            string entidadeId, string tipo, IEnumerable<string> atributos,
            DateTime? dataInicial, DateTime? dataFinal)
        {
            var cfg = ConfiguracaoFiware.Atual;
            if (string.IsNullOrWhiteSpace(cfg.SthUrl))
                throw new InvalidOperationException("O endereço do STH-Comet não está configurado em appsettings.json.");

            Truncado = false;
            var porData = new SortedDictionary<DateTime, MensagemHistoricaViewModel>();

            foreach (string atributo in atributos.Distinct())
                await ConsultaAtributo(entidadeId, tipo, atributo, dataInicial, dataFinal, porData);

            return porData.Values.Reverse().ToList();
        }

        private async Task ConsultaAtributo(string entidadeId, string tipo, string atributo,
            DateTime? dataInicial, DateTime? dataFinal,
            SortedDictionary<DateTime, MensagemHistoricaViewModel> porData)
        {
            var cfg = ConfiguracaoFiware.Atual;
            int tamanho = cfg.SthTamanhoPagina;
            string caminho = MontaCaminho(cfg.SthUrl, tipo, entidadeId, atributo);

            try
            {
                // Sem período: só os últimos registros (uma única chamada com lastN).
                if (!dataInicial.HasValue && !dataFinal.HasValue)
                {
                    string json = await HelperFiware.GetAsync($"{caminho}?lastN={tamanho}");
                    AdicionaValores(json, atributo, porData);
                    return;
                }

                // Com período: busca em páginas (hLimit/hOffset). O STH recusa
                // hLimit acima do tamanho máximo de página configurado nele.
                for (int pagina = 0; pagina < cfg.SthMaxPaginas; pagina++)
                {
                    var parametros = new List<string>
                    {
                        "hLimit=" + tamanho,
                        "hOffset=" + (pagina * tamanho)
                    };
                    if (dataInicial.HasValue)
                        parametros.Add("dateFrom=" + Uri.EscapeDataString(ParaUtc(dataInicial.Value)));
                    if (dataFinal.HasValue)
                        parametros.Add("dateTo=" + Uri.EscapeDataString(ParaUtc(dataFinal.Value)));

                    string json = await HelperFiware.GetAsync(caminho + "?" + string.Join("&", parametros));
                    int recebidos = AdicionaValores(json, atributo, porData);

                    if (recebidos < tamanho)
                        return;                      // última página

                    if (pagina == cfg.SthMaxPaginas - 1)
                        Truncado = true;             // atingiu o teto e ainda pode haver mais
                }
            }
            catch (FiwareException erro) when (erro.StatusCode == HttpStatusCode.NotFound)
            {
                // O atributo não possui histórico (ou nenhum registro no período).
            }
        }

        private static string MontaCaminho(string baseUrl, string tipo, string entidadeId, string atributo)
        {
            return baseUrl.TrimEnd('/') + "/STH/v1/contextEntities/type/" +
                Uri.EscapeDataString(tipo) + "/id/" + Uri.EscapeDataString(entidadeId) +
                "/attributes/" + Uri.EscapeDataString(atributo);
        }

        // Datas digitadas na tela são do horário local; o STH trabalha em UTC.
        private static string ParaUtc(DateTime data)
        {
            DateTime local = DateTime.SpecifyKind(data, DateTimeKind.Local);
            return local.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
        }

        /// <summary>Junta os valores na tabela por data/hora e devolve quantos valores vieram.</summary>
        private static int AdicionaValores(string json, string nomeAtributo,
            SortedDictionary<DateTime, MensagemHistoricaViewModel> porData)
        {
            int total = 0;
            JObject objeto = JObject.Parse(json);
            var respostas = objeto["contextResponses"] as JArray;
            if (respostas == null) return 0;

            foreach (var resposta in respostas)
            {
                var atributos = resposta["contextElement"]?["attributes"] as JArray;
                if (atributos == null) continue;

                foreach (var atributo in atributos)
                {
                    var valores = atributo["values"] as JArray;
                    if (valores == null) continue;

                    foreach (var valor in valores)
                    {
                        total++;

                        DateTimeOffset instante;
                        string dataTexto = (string)valor["recvTime"];
                        if (!DateTimeOffset.TryParse(dataTexto, CultureInfo.InvariantCulture,
                            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out instante))
                            continue;

                        DateTime dataUtc = instante.UtcDateTime;
                        MensagemHistoricaViewModel linha;
                        if (!porData.TryGetValue(dataUtc, out linha))
                        {
                            linha = new MensagemHistoricaViewModel { DataRecebimento = dataUtc };
                            porData.Add(dataUtc, linha);
                        }

                        JToken valorAtributo = valor["attrValue"];
                        linha.Valores[nomeAtributo] = valorAtributo == null ? "—" : valorAtributo.ToString();
                    }
                }
            }
            return total;
        }
    }
}