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
    /// <summary>CRUD de entidades no Orion Context Broker (API NGSIv2).</summary>
    public class EntidadeDAO
    {
        private static string Base => ConfiguracaoFiware.Atual.OrionUrl.TrimEnd('/');
        private static string UrlEntidade(string id) => $"{Base}/v2/entities/{Uri.EscapeDataString(id)}";

        // ---------- Leitura ----------

        /// <summary>Estado atual do sensor (formato keyValues), usado pelo dashboard.</summary>
        public async Task<SensorAtualViewModel> ConsultaAtual(string entidadeId)
        {
            try
            {
                string json = await HelperFiware.GetAsync(UrlEntidade(entidadeId) + "?options=keyValues");
                return string.IsNullOrWhiteSpace(json) ? null : JsonConvert.DeserializeObject<SensorAtualViewModel>(json);
            }
            catch (FiwareException erro) when (erro.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        /// <summary>GET /v2/entities: lista as entidades do serviço.</summary>
        public async Task<List<EntidadeViewModel>> Listagem()
        {
            var lista = new List<EntidadeViewModel>();
            string json = await HelperFiware.GetAsync($"{Base}/v2/entities?limit=100");
            if (string.IsNullOrWhiteSpace(json)) return lista;

            var array = Le(json) as JArray;
            if (array == null) return lista;

            foreach (var item in array.OfType<JObject>())
                lista.Add(Converte(item));
            return lista;
        }

        /// <summary>GET /v2/entities/{id}: detalhes com tipo de cada atributo. Null se não existir.</summary>
        public async Task<EntidadeViewModel> Consulta(string entidadeId)
        {
            try
            {
                string json = await HelperFiware.GetAsync(UrlEntidade(entidadeId));
                var objeto = string.IsNullOrWhiteSpace(json) ? null : Le(json) as JObject;
                return objeto == null ? null : Converte(objeto);
            }
            catch (FiwareException erro) when (erro.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        // ---------- Escrita ----------

        /// <summary>Entidade mínima (id e tipo), usada ao cadastrar um dispositivo.</summary>
        public async Task Criar(string entidadeId, string tipo)
        {
            await HelperFiware.PostAsync($"{Base}/v2/entities", new { id = entidadeId, type = tipo });
        }

        /// <summary>POST /v2/entities com os atributos preenchidos no formulário.</summary>
        public async Task Criar(EntidadeViewModel e)
        {
            var corpo = new JObject { ["id"] = e.Id, ["type"] = e.Tipo };
            foreach (var a in e.Atributos.Where(a => !a.EstaVazio() && a.Editavel))
                corpo[a.Nome] = MontaAtributo(a);

            await HelperFiware.PostAsync($"{Base}/v2/entities", corpo);
        }

        /// <summary>
        /// Atualiza/acrescenta atributos (POST /attrs) e remove os marcados (DELETE /attrs/{nome}).
        /// Atributos de tipos não editáveis (ex.: TimeInstant) não são enviados.
        /// </summary>
        public async Task Atualizar(EntidadeViewModel e)
        {
            var enviar = new JObject();
            foreach (var a in e.Atributos.Where(a => !a.EstaVazio() && a.Editavel && !a.Remover))
                enviar[a.Nome] = MontaAtributo(a);

            if (enviar.HasValues)
                await HelperFiware.PostAsync(UrlEntidade(e.Id) + "/attrs", enviar);

            foreach (var a in e.Atributos.Where(a => a.Remover && a.Editavel && !string.IsNullOrWhiteSpace(a.Nome)))
                await HelperFiware.DeleteAsync(UrlEntidade(e.Id) + "/attrs/" + Uri.EscapeDataString(a.Nome));
        }

        /// <summary>DELETE /v2/entities/{id}; 404 é tratado como sucesso (permite repetir a operação).</summary>
        public async Task Excluir(string entidadeId)
        {
            try
            {
                await HelperFiware.DeleteAsync(UrlEntidade(entidadeId));
            }
            catch (FiwareException erro) when (erro.StatusCode == HttpStatusCode.NotFound)
            {
                // Já não existe no Orion.
            }
        }

        // ---------- Auxiliares ----------

        private static JObject MontaAtributo(AtributoEntidadeViewModel a) =>
            new JObject { ["type"] = a.Tipo, ["value"] = a.ValorJson() };

        // DateParseHandling.None evita que o Newtonsoft converta textos de data em DateTime
        private static JToken Le(string json) =>
            JsonConvert.DeserializeObject<JToken>(json, new JsonSerializerSettings { DateParseHandling = DateParseHandling.None });

        private static EntidadeViewModel Converte(JObject o)
        {
            var e = new EntidadeViewModel { Id = (string)o["id"], Tipo = (string)o["type"] };

            foreach (var p in o.Properties().Where(p => p.Name != "id" && p.Name != "type"))
            {
                var a = p.Value as JObject;
                if (a == null) continue;

                string valor = ValorComoTexto(a["value"]);
                e.Atributos.Add(new AtributoEntidadeViewModel { Nome = p.Name, Tipo = (string)a["type"], Valor = valor });

                if (p.Name == "TimeInstant" &&
                    DateTimeOffset.TryParse(valor, CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset instante))
                    e.DataAtualizacao = instante.UtcDateTime;
            }
            return e;
        }

        // Texto com cultura invariante (ponto decimal), independente do Windows
        private static string ValorComoTexto(JToken t)
        {
            if (t == null || t.Type == JTokenType.Null) return "";
            if (t is JValue v) return Convert.ToString(v.Value, CultureInfo.InvariantCulture);
            return t.ToString(Formatting.None);
        }
    }
}