using System;
using Newtonsoft.Json;

namespace Projeto_IoT_N2.Models
{
    public class SensorAtualViewModel
    {
        [JsonProperty("id")]
        public string EntidadeId { get; set; }

        [JsonProperty("type")]
        public string Tipo { get; set; }

        [JsonProperty("temperature")]
        public double? Temperatura { get; set; }

        [JsonProperty("humidity")]
        public double? Umidade { get; set; }

        [JsonProperty("luminosity")]
        public int? Luminosidade { get; set; }

        [JsonProperty("TimeInstant")]
        public DateTime? DataAtualizacao { get; set; }

        [JsonProperty("alerta_status")]
        public string AlertaStatus { get; set; }

        [JsonProperty("alerta_info")]
        public string AlertaInfo { get; set; }
    }
}
