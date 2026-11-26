using Newtonsoft.Json;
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
    /// <summary>Um ponto do gráfico: instante (UTC) e o valor de cada grandeza (nulo se não houve leitura).</summary>
    public class PontoSerie
    {
        public DateTime InstanteUtc { get; set; }
        public double? Temperatura { get; set; }
        public double? Umidade { get; set; }
        public double? Luminosidade { get; set; }
    }

    /// <summary>Séries históricas para os gráficos, a partir do STH-Comet.</summary>
    public class SerieDAO
    {
        private const string AttrTemperatura = "temperature";
        private const string AttrUmidade = "humidity";
        private const string AttrLuminosidade = "luminosity";

        public async Task<List<PontoSerie>> Consulta(string entidadeId, string tipo, string periodo)
        {
            switch (periodo)
            {
                case "1h": return await Agregada(entidadeId, tipo, "minute", TimeSpan.FromHours(1));
                case "24h": return await Agregada(entidadeId, tipo, "hour", TimeSpan.FromHours(24));
                case "7d": return await Agregada(entidadeId, tipo, "hour", TimeSpan.FromDays(7));
                default: return await Recentes(entidadeId, tipo);
            }
        }

        // Últimos registros brutos (reaproveita o HistoricoDAO da tela de consulta)
        private async Task<List<PontoSerie>> Recentes(string entidadeId, string tipo)
        {
            var linhas = await new HistoricoDAO().Consulta(entidadeId, tipo,
                new[] { AttrTemperatura, AttrUmidade, AttrLuminosidade }, null, null);

            return linhas.OrderBy(l => l.DataRecebimento).Select(l => new PontoSerie
            {
                InstanteUtc = l.DataRecebimento,
                Temperatura = Numero(l, AttrTemperatura),
                Umidade = Numero(l, AttrUmidade),
                Luminosidade = Numero(l, AttrLuminosidade)
            }).ToList();
        }

        // Aceita vírgula ou ponto decimal (o texto pode ter sido formatado com a cultura do Windows)
        private static double? Numero(MensagemHistoricaViewModel linha, string atributo)
        {
            if (linha.Valores.TryGetValue(atributo, out string texto) &&
                double.TryParse(texto.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double valor))
                return valor;
            return null;
        }

        // Dados agregados do STH (média por minuto ou por hora) em uma janela até agora
        private async Task<List<PontoSerie>> Agregada(string entidadeId, string tipo, string resolucao, TimeSpan janela)
        {
            DateTime fim = DateTime.UtcNow;
            DateTime inicio = fim - janela;
            var pontos = new SortedDictionary<DateTime, PontoSerie>();

            await Preenche(pontos, entidadeId, tipo, AttrTemperatura, resolucao, inicio, fim, (p, v) => p.Temperatura = v);
            await Preenche(pontos, entidadeId, tipo, AttrUmidade, resolucao, inicio, fim, (p, v) => p.Umidade = v);
            await Preenche(pontos, entidadeId, tipo, AttrLuminosidade, resolucao, inicio, fim, (p, v) => p.Luminosidade = v);

            return pontos.Values.ToList();
        }

        private async Task Preenche(SortedDictionary<DateTime, PontoSerie> pontos, string entidadeId, string tipo,
            string atributo, string resolucao, DateTime inicioUtc, DateTime fimUtc, Action<PontoSerie, double> aplica)
        {
            var cfg = ConfiguracaoFiware.Atual;
            string url = cfg.SthUrl.TrimEnd('/') + "/STH/v1/contextEntities/type/" + Uri.EscapeDataString(tipo) +
                "/id/" + Uri.EscapeDataString(entidadeId) + "/attributes/" + Uri.EscapeDataString(atributo) +
                "?aggrMethod=sum&aggrPeriod=" + resolucao +
                "&dateFrom=" + Uri.EscapeDataString(Iso(inicioUtc)) + "&dateTo=" + Uri.EscapeDataString(Iso(fimUtc));

            string json;
            try { json = await HelperFiware.GetAsync(url); }
            catch (FiwareException erro) when (erro.StatusCode == HttpStatusCode.NotFound) { return; }

            var raiz = JsonConvert.DeserializeObject<JToken>(json,
                new JsonSerializerSettings { DateParseHandling = DateParseHandling.None });
            var blocos = raiz?["contextResponses"]?[0]?["contextElement"]?["attributes"]?[0]?["values"] as JArray;
            if (blocos == null) return;

            foreach (var bloco in blocos)
            {
                // Cada bloco tem uma origem (início do período) e pontos com deslocamento (offset) a partir dela
                if (!DateTimeOffset.TryParse((string)bloco["_id"]?["origin"], CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset origem))
                    continue;

                foreach (var ponto in (bloco["points"] as JArray) ?? new JArray())
                {
                    double amostras = (double?)ponto["samples"] ?? 0;
                    double soma = (double?)ponto["sum"] ?? 0;
                    if (amostras <= 0) continue;

                    int deslocamento = (int?)ponto["offset"] ?? 0;
                    DateTime instante = resolucao == "minute"
                        ? origem.UtcDateTime.AddMinutes(deslocamento)
                        : origem.UtcDateTime.AddHours(deslocamento);

                    if (!pontos.TryGetValue(instante, out PontoSerie p))
                    {
                        p = new PontoSerie { InstanteUtc = instante };
                        pontos.Add(instante, p);
                    }
                    aplica(p, soma / amostras);   // média = soma / amostras
                }
            }
        }

        private static string Iso(DateTime utc) =>
            utc.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
    }
}