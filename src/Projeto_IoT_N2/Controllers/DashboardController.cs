using Microsoft.AspNetCore.Mvc;
using Projeto_IoT_N2.DAO;
using Projeto_IoT_N2.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Projeto_IoT_N2.Controllers
{
    /// <summary>Dashboard: a página carrega uma vez e os dados chegam por Ajax (JSON).</summary>
    public class DashboardController : Controller
    {
        private readonly DispositivoDAO dispositivoDao = new DispositivoDAO();
        private readonly EntidadeDAO entidadeDao = new EntidadeDAO();
        private readonly SerieDAO serieDao = new SerieDAO();

        public async Task<IActionResult> Index()
        {
            try { return View(await dispositivoDao.Listagem()); }
            catch (Exception erro) { return View("Error", new ErrorViewModel(erro.Message)); }
        }

        // Indicadores: estado atual da entidade no Orion
        public async Task<IActionResult> Atual(string deviceId)
        {
            try
            {
                var dispositivo = await dispositivoDao.Consulta(deviceId);
                if (dispositivo == null)
                    return Json(new { erro = true, msg = "Dispositivo não encontrado." });

                var s = await entidadeDao.ConsultaAtual(dispositivo.EntityName);
                if (s == null)
                    return Json(new { erro = true, msg = "A entidade ainda não existe no Orion (o dispositivo nunca enviou dados)." });

                double? segundos = s.DataAtualizacao.HasValue
                    ? (double?)(DateTime.UtcNow - s.DataAtualizacao.Value.ToUniversalTime()).TotalSeconds
                    : null;
                bool online = segundos.HasValue && segundos.Value <= ConfiguracaoFiware.Atual.LimiteOfflineSegundos;

                return Json(new
                {
                    erro = false,
                    temperatura = s.Temperatura,
                    umidade = s.Umidade,
                    luminosidade = s.Luminosidade,
                    dataAtualizacao = s.DataAtualizacao,
                    alertaStatus = s.AlertaStatus,
                    alertaInfo = s.AlertaInfo,
                    segundos,
                    online
                });
            }
            catch (Exception erro) { return Json(new { erro = true, msg = erro.Message }); }
        }

        // Gráficos: série histórica do STH para o período escolhido
        public async Task<IActionResult> Series(string deviceId, string periodo)
        {
            try
            {
                var dispositivo = await dispositivoDao.Consulta(deviceId);
                if (dispositivo == null)
                    return Json(new { erro = true, msg = "Dispositivo não encontrado." });

                var pontos = await serieDao.Consulta(dispositivo.EntityName, dispositivo.EntityType, periodo);
                if (!pontos.Any())
                    return Json(new { erro = false, vazio = true, msg = "O STH-Comet não tem registros para este período." });

                return Json(new
                {
                    erro = false,
                    vazio = false,
                    instantes = pontos.Select(p => p.InstanteUtc),
                    temperatura = pontos.Select(p => p.Temperatura),
                    umidade = pontos.Select(p => p.Umidade),
                    luminosidade = pontos.Select(p => p.Luminosidade)
                });
            }
            catch (Exception erro) { return Json(new { erro = true, msg = erro.Message }); }
        }

        // Situação de cada dispositivo (uma única consulta ao Orion para todas as entidades)
        public async Task<IActionResult> Dispositivos()
        {
            try
            {
                var dispositivos = await dispositivoDao.Listagem();
                var entidades = new Dictionary<string, EntidadeViewModel>();
                foreach (var e in await entidadeDao.Listagem()) entidades[e.Id] = e;

                int limite = ConfiguracaoFiware.Atual.LimiteOfflineSegundos;

                var lista = dispositivos.Select(d =>
                {
                    entidades.TryGetValue(d.EntityName, out EntidadeViewModel e);
                    double? segundos = e?.DataAtualizacao != null
                        ? (double?)(DateTime.UtcNow - e.DataAtualizacao.Value).TotalSeconds
                        : null;

                    string situacao = e == null ? "Sem entidade"
                        : (segundos.HasValue && segundos.Value <= limite ? "Online" : "Sem atualização recente");

                    return new { deviceId = d.DeviceId, entidade = d.EntityName, ultimaAtualizacao = e?.DataAtualizacao, segundos, situacao };
                }).ToList();

                return Json(new { erro = false, dispositivos = lista });
            }
            catch (Exception erro) { return Json(new { erro = true, msg = erro.Message }); }
        }
    }
}