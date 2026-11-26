using Newtonsoft.Json;
using Projeto_IoT_N2.Models;
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using System.Linq;

namespace Projeto_IoT_N2.DAO
{
    public class DispositivoDAO
    {
        private static string Base => ConfiguracaoFiware.Atual.IotAgentUrl.TrimEnd('/');

        public async Task<List<DispositivoViewModel>> Listagem()
        {
            string json = await HelperFiware.GetAsync($"{Base}/iot/devices?limit=100");
            if (string.IsNullOrWhiteSpace(json)) return new List<DispositivoViewModel>();
            var resposta = JsonConvert.DeserializeObject<RespostaDispositivos>(json);
            return resposta?.Devices ?? new List<DispositivoViewModel>();
        }

        public async Task<DispositivoViewModel> Consulta(string deviceId)
        {
            try
            {
                string json = await HelperFiware.GetAsync($"{Base}/iot/devices/{Uri.EscapeDataString(deviceId)}");
                return string.IsNullOrWhiteSpace(json) ? null : JsonConvert.DeserializeObject<DispositivoViewModel>(json);
            }
            catch (FiwareException erro) when (erro.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        public async Task Insert(DispositivoViewModel d)
        {
            var corpo = new
            {
                devices = new[]
                {
                    new
                    {
                        device_id = d.DeviceId,
                        entity_name = d.EntityName,
                        entity_type = d.EntityType,
                        protocol = "PDI-IoTA-UltraLight",
                        transport = "MQTT",
                        apikey = ConfiguracaoFiware.Atual.ApiKey,
                        attributes = MontaAtributos(d)
                    }
                }
            };
            await HelperFiware.PostAsync($"{Base}/iot/devices", corpo);
        }

        public async Task Update(DispositivoViewModel d)
        {
            var corpo = new { attributes = MontaAtributos(d) };
            await HelperFiware.PutAsync($"{Base}/iot/devices/{Uri.EscapeDataString(d.DeviceId)}", corpo);
        }

        /// <summary>Exclui o cadastro no IoT Agent; 404 é tratado como sucesso.</summary>
        public async Task Delete(string deviceId)
        {
            try
            {
                await HelperFiware.DeleteAsync($"{Base}/iot/devices/{Uri.EscapeDataString(deviceId)}");
            }
            catch (FiwareException erro) when (erro.StatusCode == HttpStatusCode.NotFound)
            {
                // Já não existe no IoT Agent.
            }
        }

        private static IEnumerable<object> MontaAtributos(DispositivoViewModel d)
        {
            return d.AtributosPreenchidos()
                    .Select(a => (object)new { object_id = a.ObjectId, name = a.Nome, type = a.Tipo })
                    .ToList();
        }
    }
}
