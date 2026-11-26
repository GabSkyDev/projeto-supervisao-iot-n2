using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Projeto_IoT_N2.DAO;
using Projeto_IoT_N2.Models;
using Projeto_IoT_N2.Servicos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Projeto_IoT_N2.Controllers
{
    public class DispositivoController : Controller
    {
        private static readonly string[] TiposValidos = { "Float", "Integer", "Text", "Boolean" };
        private const int LinhasMinimasAtributos = 5;

        private readonly DispositivoDAO dao = new DispositivoDAO();
        private readonly EntidadeDAO entidadeDao = new EntidadeDAO();
        private readonly DispositivoService servico = new DispositivoService();

        public async Task<IActionResult> Index()
        {
            try { return View("Index", await dao.Listagem()); }
            catch (Exception erro) { return View("Error", new ErrorViewModel(erro.Message)); }
        }

        public async Task<IActionResult> Details(string id)
        {
            try
            {
                var modelo = await dao.Consulta(id);
                return modelo == null ? (IActionResult)RedirectToAction("Index") : View("Details", modelo);
            }
            catch (Exception erro) { return View("Error", new ErrorViewModel(erro.Message)); }
        }

        public IActionResult Create()
        {
            var modelo = new DispositivoViewModel();
            PreparaFormulario(modelo, "I");
            return View("Form", modelo);
        }

        public async Task<IActionResult> Edit(string id)
        {
            try
            {
                var modelo = await dao.Consulta(id);
                if (modelo == null) return RedirectToAction("Index");
                if (ConfiguracaoFiware.Atual.EhProtegida(modelo.EntityName))
                    return View("Error", new ErrorViewModel("Este dispositivo é protegido (dado real) e não pode ser editado."));

                PreparaFormulario(modelo, "A");
                return View("Form", modelo);
            }
            catch (Exception erro) { return View("Error", new ErrorViewModel(erro.Message)); }
        }

        [HttpPost]
        public async Task<IActionResult> Save(DispositivoViewModel model, string Operacao)
        {
            try
            {
                await ValidaDados(model, Operacao);

                SensorAtualViewModel entidade = null;
                if (ModelState.IsValid)
                {
                    entidade = await entidadeDao.ConsultaAtual(model.EntityName);
                    ValidaEntidade(model, Operacao, entidade);
                }

                if (!ModelState.IsValid)
                {
                    PreparaFormulario(model, Operacao);
                    return View("Form", model);
                }

                if (Operacao == "I") await servico.Cadastrar(model);
                else await servico.Alterar(model, entidade != null);

                return RedirectToAction("Index");
            }
            catch (Exception erro) { return View("Error", new ErrorViewModel(erro.Message)); }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                await servico.Excluir(id);
                return RedirectToAction("Index");
            }
            catch (Exception erro)
            {
                return View("Error", new ErrorViewModel(erro.Message +
                    " Se a exclusão ficou parcial, atualize a listagem e tente novamente."));
            }
        }

        private async Task ValidaDados(DispositivoViewModel model, string operacao)
        {
            if (operacao != "I" && operacao != "A")
                ModelState.AddModelError("", "Operação inválida.");

            if (operacao == "I" && !string.IsNullOrWhiteSpace(model.DeviceId) && await dao.Consulta(model.DeviceId) != null)
                ModelState.AddModelError("DeviceId", "Já existe um dispositivo com este ID.");

            var atributos = model.AtributosPreenchidos();
            if (atributos.Count == 0) ModelState.AddModelError("", "Informe ao menos um atributo.");
            if (atributos.Any(a => string.IsNullOrWhiteSpace(a.ObjectId) || string.IsNullOrWhiteSpace(a.Nome) || string.IsNullOrWhiteSpace(a.Tipo)))
                ModelState.AddModelError("", "Todo atributo precisa de object_id, nome e tipo.");

            var padrao = new Regex(@"^[A-Za-z0-9_]+$");
            if (atributos.Any(a => (!string.IsNullOrWhiteSpace(a.ObjectId) && !padrao.IsMatch(a.ObjectId)) ||
                                   (!string.IsNullOrWhiteSpace(a.Nome) && !padrao.IsMatch(a.Nome))))
                ModelState.AddModelError("", "object_id e nome só aceitam letras, números e _ (sem espaços).");
            if (atributos.GroupBy(a => a.ObjectId).Any(g => g.Count() > 1)) ModelState.AddModelError("", "Há object_id repetido.");
            if (atributos.GroupBy(a => a.Nome).Any(g => g.Count() > 1)) ModelState.AddModelError("", "Há nome de atributo repetido.");
            if (atributos.Any(a => !string.IsNullOrWhiteSpace(a.Tipo) && !TiposValidos.Contains(a.Tipo)))
                ModelState.AddModelError("", "Tipo de atributo inválido.");
        }

        // Confere a entidade correspondente no Orion (tipo divergente ou ID já em uso)
        private void ValidaEntidade(DispositivoViewModel model, string operacao, SensorAtualViewModel entidade)
        {
            if (entidade != null && entidade.Tipo != model.EntityType)
                ModelState.AddModelError("EntityType", "Já existe uma entidade com esse ID, mas com outro tipo no Orion.");

            if (operacao == "I" && entidade != null)
                ModelState.AddModelError("EntityName", "Já existe uma entidade com esse ID no Orion.");
        }

        private void PreparaFormulario(DispositivoViewModel model, string operacao)
        {
            ViewBag.Operacao = operacao;
            ViewBag.TiposAtributo = TiposValidos.Select(t => new SelectListItem(t, t)).ToList();
            if (model.Atributos == null) model.Atributos = new List<AtributoDispositivoViewModel>();
            while (model.Atributos.Count < LinhasMinimasAtributos) model.Atributos.Add(new AtributoDispositivoViewModel());
        }
    }
}