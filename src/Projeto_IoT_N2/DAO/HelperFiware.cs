using Newtonsoft.Json;
using Projeto_IoT_N2.Models;
using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace Projeto_IoT_N2.DAO
{
    public class FiwareException : Exception
    {
        public HttpStatusCode? StatusCode { get; }

        public FiwareException(string mensagem, HttpStatusCode? status = null, Exception interna = null)
            : base(mensagem, interna)
        {
            StatusCode = status;
        }
    }

    /// <summary>
    /// Equivalente ao HelperDAO da apostila, mas para HTTP: todo acesso ao FIWARE
    /// (Orion, IoT Agent, STH) passa por aqui. Agora com GET, POST, PUT e DELETE.
    /// </summary>
    public static class HelperFiware
    {
        // Uma única instância reaproveitada (explicação na Etapa 3).
        private static readonly Lazy<HttpClient> cliente = new Lazy<HttpClient>(() =>
            new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(ConfiguracaoFiware.Atual.TimeoutSegundos)
            });

        public static Task<string> GetAsync(string url) =>
            EnviaAsync(HttpMethod.Get, url, null);

        public static Task<string> PostAsync(string url, object corpo) =>
            EnviaAsync(HttpMethod.Post, url, corpo);

        public static Task<string> PutAsync(string url, object corpo) =>
            EnviaAsync(HttpMethod.Put, url, corpo);

        public static Task<string> DeleteAsync(string url) =>
            EnviaAsync(HttpMethod.Delete, url, null);

        /// <summary>
        /// Envia a requisição com os cabeçalhos do FIWARE. Se houver corpo, ele é
        /// convertido para JSON (Newtonsoft). Resposta que não seja 2xx vira FiwareException.
        /// </summary>
        private static async Task<string> EnviaAsync(HttpMethod metodo, string url, object corpo)
        {
            var cfg = ConfiguracaoFiware.Atual;

            using (var requisicao = new HttpRequestMessage(metodo, url))
            {
                requisicao.Headers.Add("Fiware-Service", cfg.Service);
                requisicao.Headers.Add("Fiware-ServicePath", cfg.ServicePath);

                if (corpo != null)
                    requisicao.Content = new StringContent(
                        JsonConvert.SerializeObject(corpo), Encoding.UTF8, "application/json");

                try
                {
                    using (var resposta = await cliente.Value.SendAsync(requisicao))
                    {
                        string texto = await resposta.Content.ReadAsStringAsync();

                        if (!resposta.IsSuccessStatusCode)
                            throw new FiwareException(
                                $"O FIWARE respondeu {(int)resposta.StatusCode} ({resposta.StatusCode}). {texto}",
                                resposta.StatusCode);

                        return texto;
                    }
                }
                catch (TaskCanceledException erro)   // timeout
                {
                    throw new FiwareException(
                        "Tempo esgotado ao aguardar o FIWARE. Verifique se a EC2 está ligada e o IP no appsettings.json.",
                        null, erro);
                }
                catch (HttpRequestException erro)    // rede, IP errado, porta fechada
                {
                    throw new FiwareException(
                        "Não foi possível comunicar com o FIWARE: " + erro.Message, null, erro);
                }
            }
        }
    }
}
