using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Projeto_IoT_N2.DAO;
using Projeto_IoT_N2.Models;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Projeto_IoT_N2.Controllers
{
    /// <summary>CRUD de entidades do Orion (via API).</summary>
    public class EntidadeController : Controller
    {
        private const string MsgProtegida = "Esta entidade é protegida (dado real do sistema) e não pode ser editada nem excluída.";
        private readonly EntidadeDAO dao = new EntidadeDAO();

        public async Task<IActionResult> Index()
        {
            try { return View("Index", await dao.Listagem()); }
            catch (Exception erro) { return View("Error", new ErrorViewModel(erro.Message)); }
        }

        public async Task<IActionResult> Details(string entidadeId)
        {
            try
            {
                var modelo = await dao.Consulta(entidadeId);
                return modelo == null ? (IActionResult)RedirectToAction("Index") : View("Details", modelo);
            }
            catch (Exception erro) { return View("Error", new ErrorViewModel(erro.Message)); }
        }

        public IActionResult Create()
        {
            var modelo = new EntidadeViewModel();
            PreparaFormulario(modelo, "I");
            return View("Form", modelo);
        }

        public async Task<IActionResult> Edit(string entidadeId)
        {
            try
            {
                var modelo = await dao.Consulta(entidadeId);
                if (modelo == null) return RedirectToAction("Index");
                if (ConfiguracaoFiware.Atual.EhProtegida(modelo.Id))
                    return View("Error", new ErrorViewModel(MsgProtegida));

                PreparaFormulario(modelo, "A");
                return View("Form", modelo);
            }
            catch (Exception erro) { return View("Error", new ErrorViewModel(erro.Message)); }
        }

        [HttpPost]
        public async Task<IActionResult> Save(EntidadeViewModel model, string Operacao)
        {
            try
            {
                await ValidaDados(model, Operacao);
                if (!ModelState.IsValid)
                {
                    PreparaFormulario(model, Operacao);
                    return View("Form", model);
                }

                if (Operacao == "I") await dao.Criar(model);
                else await dao.Atualizar(model);

                return RedirectToAction("Index");
            }
            catch (Exception erro) { return View("Error", new ErrorViewModel(erro.Message)); }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string entidadeId)
        {
            try
            {
                if (ConfiguracaoFiware.Atual.EhProtegida(entidadeId))
                    return View("Error", new ErrorViewModel(MsgProtegida));

                await dao.Excluir(entidadeId);
                return RedirectToAction("Index");
            }
            catch (Exception erro) { return View("Error", new ErrorViewModel(erro.Message)); }
        }

        private async Task ValidaDados(EntidadeViewModel model, string operacao)
        {
            if (operacao != "I" && operacao != "A")
                ModelState.AddModelError("", "Operação inválida.");

            if (operacao == "A" && ConfiguracaoFiware.Atual.EhProtegida(model.Id))
                ModelState.AddModelError("", MsgProtegida);

            // Evita cadastro duplicado
            if (operacao == "I" && !string.IsNullOrWhiteSpace(model.Id) && await dao.Consulta(model.Id) != null)
                ModelState.AddModelError("Id", "Já existe uma entidade com este ID.");

            // Linhas que o usuário pode editar (ignora linhas em branco e atributos somente leitura)
            var linhas = model.Atributos
                .Where(a => !a.EstaVazio() && (a.Editavel || string.IsNullOrWhiteSpace(a.Tipo))).ToList();

            if (linhas.Any(a => string.IsNullOrWhiteSpace(a.Nome) || string.IsNullOrWhiteSpace(a.Tipo)))
                ModelState.AddModelError("", "Todo atributo precisa de nome e tipo.");

            var padrao = new Regex(@"^[A-Za-z0-9_]+$");
            if (linhas.Any(a => !string.IsNullOrWhiteSpace(a.Nome) && !padrao.IsMatch(a.Nome)))
                ModelState.AddModelError("", "Nome de atributo só aceita letras, números e _ (sem espaços).");

            var nomes = model.Atributos.Where(a => !string.IsNullOrWhiteSpace(a.Nome)).Select(a => a.Nome);
            if (nomes.GroupBy(n => n).Any(g => g.Count() > 1))
                ModelState.AddModelError("", "Há nome de atributo repetido.");

            foreach (var a in linhas.Where(a => !a.Remover && a.Editavel && !a.ValorValido()))
                ModelState.AddModelError("", $"O valor do atributo '{a.Nome}' não é válido para o tipo {a.Tipo}.");
        }

        private void PreparaFormulario(EntidadeViewModel model, string operacao)
        {
            ViewBag.Operacao = operacao;
            ViewBag.Tipos = AtributoEntidadeViewModel.TiposEditaveis.Select(t => new SelectListItem(t, t)).ToList();

            // Mantém linhas em branco no final para acrescentar atributos
            int minimo = operacao == "I" ? 5 : 3;
            for (int i = model.Atributos.Count(a => a.EstaVazio()); i < minimo; i++)
                model.Atributos.Add(new AtributoEntidadeViewModel());
        }
    }
}