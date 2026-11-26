using System;

namespace Projeto_IoT_N2.Models
{
    public class ErrorViewModel
    {
        public string RequestId { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

        public string Erro { get; set; }

        public ErrorViewModel() { }
        public ErrorViewModel(string erro) { Erro = erro; }
    }
}
