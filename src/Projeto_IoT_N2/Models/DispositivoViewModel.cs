using Newtonsoft.Json;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Projeto_IoT_N2.Models
{
    public class AtributoDispositivoViewModel
    {
        [JsonProperty("object_id")]
        public string ObjectId { get; set; }

        [JsonProperty("name")]
        public string Nome { get; set; }

        [JsonProperty("type")]
        public string Tipo { get; set; }
    }

    /// <summary>
    /// Dispositivo cadastrado no IoT Agent. Como o identificador é um texto
    /// (device_id), não herda de PadraoViewModel (que exige um Id inteiro).
    /// As anotações [Required]/[RegularExpression] alimentam o ModelState,
    /// como nos exemplos de validação da apostila.
    /// </summary>
    public class DispositivoViewModel
    {
        [JsonProperty("device_id")]
        [Display(Name = "ID do dispositivo")]
        [Required(ErrorMessage = "Informe o ID do dispositivo.")]
        [RegularExpression(@"^[A-Za-z0-9_\-]+$", ErrorMessage = "Use apenas letras, números, _ ou -.")]
        public string DeviceId { get; set; }

        [JsonProperty("entity_name")]
        [Display(Name = "Entidade no Orion (ID)")]
        [Required(ErrorMessage = "Informe o ID da entidade.")]
        [RegularExpression(@"^[A-Za-z0-9:_\-\.]+$", ErrorMessage = "Use apenas letras, números, : _ - e . (sem espaços).")]
        public string EntityName { get; set; }

        [JsonProperty("entity_type")]
        [Display(Name = "Tipo da entidade")]
        [Required(ErrorMessage = "Informe o tipo da entidade.")]
        [RegularExpression(@"^[A-Za-z0-9_]+$", ErrorMessage = "Use apenas letras, números ou _.")]
        public string EntityType { get; set; }

        [JsonProperty("transport")]
        [Display(Name = "Transporte")]
        public string Transporte { get; set; } = "MQTT";

        [JsonProperty("protocol")]
        [Display(Name = "Protocolo")]
        public string Protocolo { get; set; }

        [JsonProperty("apikey")]
        [Display(Name = "API Key")]
        public string ApiKey { get; set; }

        [JsonProperty("attributes")]
        public List<AtributoDispositivoViewModel> Atributos { get; set; } = new List<AtributoDispositivoViewModel>();

        // Comandos (ex.: "alerta"). Só leitura nesta tela.
        [JsonProperty("commands")]
        public List<AtributoDispositivoViewModel> Comandos { get; set; } = new List<AtributoDispositivoViewModel>();

        /// <summary>
        /// O formulário mostra linhas fixas de atributos; as linhas totalmente
        /// em branco são ignoradas aqui.
        /// </summary>
        public List<AtributoDispositivoViewModel> AtributosPreenchidos()
        {
            return (Atributos ?? new List<AtributoDispositivoViewModel>())
                .Where(a => !string.IsNullOrWhiteSpace(a.ObjectId)
                         || !string.IsNullOrWhiteSpace(a.Nome)
                         || !string.IsNullOrWhiteSpace(a.Tipo))
                .ToList();
        }
    }

    /// <summary>Formato da resposta de GET /iot/devices: { "count": n, "devices": [ ... ] }</summary>
    public class RespostaDispositivos
    {
        [JsonProperty("count")]
        public int Total { get; set; }

        [JsonProperty("devices")]
        public List<DispositivoViewModel> Devices { get; set; }
    }
}
