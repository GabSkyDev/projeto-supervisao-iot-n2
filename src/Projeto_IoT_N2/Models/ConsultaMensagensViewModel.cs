using System;
using System.Collections.Generic;

namespace Projeto_IoT_N2.Models
{
    public class ConsultaMensagensViewModel
    {
        public string DeviceId { get; set; }
        public DateTime? DataInicial { get; set; }
        public DateTime? DataFinal { get; set; }
        public List<DispositivoViewModel> Dispositivos { get; set; } = new List<DispositivoViewModel>();
        public List<string> Atributos { get; set; } = new List<string>();
        public List<MensagemHistoricaViewModel> Mensagens { get; set; } = new List<MensagemHistoricaViewModel>();
        public string Aviso { get; set; }
    }

    public class MensagemHistoricaViewModel
    {
        public DateTime DataRecebimento { get; set; }
        public Dictionary<string, string> Valores { get; set; } = new Dictionary<string, string>();
    }
}
