using Microsoft.AspNetCore.Mvc;
using Projeto_IoT_N2.DAO;
using Projeto_IoT_N2.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Projeto_IoT_N2.Controllers
{
    public class MensagensController : Controller
    {
        private readonly DispositivoDAO dispositivoDao = new DispositivoDAO();
        private readonly HistoricoDAO historicoDao = new HistoricoDAO();

        // Carrega somente a tela com o formulário (a consulta é feita por Ajax).
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var modelo = new ConsultaMensagensViewModel();
            try
            {
                modelo.Dispositivos = await dispositivoDao.Listagem();
                if (!modelo.Dispositivos.Any())
                    modelo.Aviso = "Não há dispositivos cadastrados no IoT Agent para consultar.";
            }
            catch (Exception erro)
            {
                modelo.Aviso = "Não foi possível listar os dispositivos: " + erro.Message;
            }
            return View(modelo);
        }

        // Chamado por Ajax: devolve apenas o HTML da tabela de resultados.
        [HttpGet]
        public async Task<IActionResult> Consultar(string deviceId, DateTime? dataInicial, DateTime? dataFinal)
        {
            var modelo = new ConsultaMensagensViewModel { DeviceId = deviceId, DataInicial = dataInicial, DataFinal = dataFinal };

            try
            {
                if (dataInicial.HasValue && dataFinal.HasValue && dataInicial.Value > dataFinal.Value)
                {
                    modelo.Aviso = "A data inicial não pode ser posterior à data final.";
                    return PartialView("pvResultado", modelo);
                }

                var dispositivo = string.IsNullOrWhiteSpace(deviceId) ? null : await dispositivoDao.Consulta(deviceId);
                if (dispositivo == null)
                {
                    modelo.Aviso = "Selecione um dispositivo válido.";
                    return PartialView("pvResultado", modelo);
                }

                modelo.Atributos = dispositivo.AtributosPreenchidos().Select(a => a.Nome).Distinct().ToList();
                if (!modelo.Atributos.Any())
                {
                    modelo.Aviso = "O dispositivo selecionado não possui atributos configurados.";
                    return PartialView("pvResultado", modelo);
                }

                modelo.Mensagens = await historicoDao.Consulta(dispositivo.EntityName, dispositivo.EntityType,
                    modelo.Atributos, dataInicial, dataFinal);

                if (!modelo.Mensagens.Any())
                    modelo.Aviso = "O STH-Comet não retornou registros para esse dispositivo e período.";
                else if (historicoDao.Truncado)
                    modelo.Aviso = "O período tem mais registros do que o limite de consulta; são exibidos os primeiros do período. Reduza o intervalo para ver o restante.";
            }
            catch (Exception erro)
            {
                modelo.Aviso = "Não foi possível consultar o histórico: " + erro.Message;
            }

            return PartialView("pvResultado", modelo);
        }
    }
}