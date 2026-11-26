using Projeto_IoT_N2.DAO;
using Projeto_IoT_N2.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Projeto_IoT_N2.Servicos
{
    /// <summary>
    /// Mantém IoT Agent (dispositivo) e Orion (entidade) coerentes. Se o segundo passo falhar,
    /// tenta desfazer o primeiro para não deixar os serviços divergentes.
    /// </summary>
    public class DispositivoService
    {
        private readonly DispositivoDAO dispositivoDao = new DispositivoDAO();
        private readonly EntidadeDAO entidadeDao = new EntidadeDAO();

        public async Task Cadastrar(DispositivoViewModel model)
        {
            await dispositivoDao.Insert(model);
            try
            {
                await entidadeDao.Criar(model.EntityName, model.EntityType);
            }
            catch (Exception erro)
            {
                throw await Compensa(() => dispositivoDao.Delete(model.DeviceId), erro,
                    "Não foi possível criar a entidade no Orion; o cadastro no IoT Agent foi desfeito.",
                    "A entidade não pôde ser criada no Orion e também falhou o desfazer do cadastro no IoT Agent.");
            }
        }

        public async Task Alterar(DispositivoViewModel model, bool entidadeExiste)
        {
            if (ConfiguracaoFiware.Atual.EhProtegida(model.EntityName))
                throw new InvalidOperationException("Este dispositivo é protegido (dado real) e não pode ser editado.");

            // O IoT Agent precisa da entidade para atualizar os atributos do dispositivo
            bool criouAgora = false;
            if (!entidadeExiste)
            {
                await entidadeDao.Criar(model.EntityName, model.EntityType);
                criouAgora = true;
            }

            try
            {
                await dispositivoDao.Update(model);
            }
            catch (Exception erro) when (criouAgora)
            {
                throw await Compensa(() => entidadeDao.Excluir(model.EntityName), erro,
                    "A edição falhou no IoT Agent; a entidade criada foi removida.",
                    "A edição falhou e não foi possível remover a entidade criada como compensação.");
            }
        }

        public async Task Excluir(string deviceId)
        {
            var dispositivo = await dispositivoDao.Consulta(deviceId);
            if (dispositivo == null) return;

            if (ConfiguracaoFiware.Atual.EhProtegida(dispositivo.EntityName))
                throw new InvalidOperationException("Este dispositivo é protegido (dado real) e não pode ser excluído.");

            // Não remove a entidade se outro dispositivo também apontar para ela
            var todos = await dispositivoDao.Listagem();
            bool compartilhada = todos.Any(d => d.DeviceId != deviceId && d.EntityName == dispositivo.EntityName);

            // Entidade primeiro: se falhar, o cadastro no IoT Agent continua e dá para tentar de novo
            if (!compartilhada)
                await entidadeDao.Excluir(dispositivo.EntityName);
            await dispositivoDao.Delete(deviceId);
        }

        private static async Task<Exception> Compensa(Func<Task> desfazer, Exception original, string desfeito, string naoDesfeito)
        {
            try
            {
                await desfazer();
                return new Exception(desfeito + " " + original.Message, original);
            }
            catch (Exception erroDesfazer)
            {
                return new Exception(naoDesfeito + " Erro original: " + original.Message +
                                     " | Erro ao desfazer: " + erroDesfazer.Message, original);
            }
        }
    }
}