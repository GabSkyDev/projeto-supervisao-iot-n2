using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;

namespace Projeto_IoT_N2.Models
{
    /// <summary>Atributo de uma entidade do Orion (nome, tipo NGSI e valor em texto).</summary>
    public class AtributoEntidadeViewModel
    {
        // Só estes tipos podem ser editados pela tela; os demais (ex.: DateTime do IoT Agent) ficam somente leitura.
        public static readonly string[] TiposEditaveis = { "Text", "Number", "Integer", "Float", "Boolean" };

        public string Nome { get; set; }
        public string Tipo { get; set; }
        public string Valor { get; set; }
        public bool Remover { get; set; }

        public bool EstaVazio() =>
            string.IsNullOrWhiteSpace(Nome) && string.IsNullOrWhiteSpace(Tipo) && string.IsNullOrWhiteSpace(Valor);

        public bool Editavel => TiposEditaveis.Contains(Tipo);

        /// <summary>Confere se o texto digitado é compatível com o tipo escolhido.</summary>
        public bool ValorValido()
        {
            string v = Valor ?? "";
            switch (Tipo)
            {
                case "Number":
                case "Float":
                    return double.TryParse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out _);
                case "Integer":
                    return long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
                case "Boolean":
                    return bool.TryParse(v, out _);
                default:
                    return true;   // Text
            }
        }

        /// <summary>Converte o texto para o valor JSON correto (número, booleano ou texto).</summary>
        public JToken ValorJson()
        {
            string v = Valor ?? "";
            switch (Tipo)
            {
                case "Number":
                case "Float":
                    return new JValue(double.Parse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture));
                case "Integer":
                    return new JValue(long.Parse(v, NumberStyles.Integer, CultureInfo.InvariantCulture));
                case "Boolean":
                    return new JValue(bool.Parse(v));
                default:
                    return new JValue(v);
            }
        }
    }

    public class EntidadeViewModel
    {
        [Display(Name = "ID da entidade")]
        [Required(ErrorMessage = "Informe o ID da entidade.")]
        [RegularExpression(@"^[A-Za-z0-9:_\-\.]+$", ErrorMessage = "Use apenas letras, números, : _ - e . (sem espaços).")]
        public string Id { get; set; }

        [Display(Name = "Tipo")]
        [Required(ErrorMessage = "Informe o tipo da entidade.")]
        [RegularExpression(@"^[A-Za-z0-9_]+$", ErrorMessage = "Use apenas letras, números ou _.")]
        public string Tipo { get; set; }

        public List<AtributoEntidadeViewModel> Atributos { get; set; } = new List<AtributoEntidadeViewModel>();

        /// <summary>Data da última atualização (atributo TimeInstant), em UTC.</summary>
        public DateTime? DataAtualizacao { get; set; }
    }
}