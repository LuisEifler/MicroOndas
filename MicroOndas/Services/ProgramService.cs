using System;
using System.Collections.Generic;
using System.Linq;
using MicroOndas.Infrastructure;
using MicroOndas.Models;

namespace MicroOndas.Services
{
    /// <summary>
    /// Mantém o catálogo de programas predefinidos e gerencia os programas personalizados persistidos.
    /// </summary>
    public sealed class ProgramService
    {
        private readonly IProgramRepository _repository;
        private readonly object _sync = new object();

        /// <summary>
        /// Inicializa o serviço com o repositório responsável pelos programas personalizados.
        /// </summary>
        public ProgramService(IProgramRepository repository)
        {
            _repository = repository;
        }

        /// <summary>
        /// Retorna cópias dos programas predefinidos e personalizados em uma única lista.
        /// </summary>
        public IList<HeatingProgram> GetAll()
        {
            lock (_sync)
            {
                return PredefinedPrograms()
                    .Concat(_repository.GetAll())
                    .Select(Clone)
                    .ToList();
            }
        }

        /// <summary>
        /// Localiza um programa pelo identificador, ignorando diferenças entre maiúsculas e minúsculas.
        /// </summary>
        public HeatingProgram GetById(string id)
        {
            var program = GetAll().FirstOrDefault(item =>
                string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));

            if (program == null)
            {
                throw new BusinessRuleException("program_not_found", "Programa de aquecimento não encontrado.");
            }

            return program;
        }

        /// <summary>
        /// Valida, identifica, normaliza e persiste um novo programa personalizado.
        /// </summary>
        public HeatingProgram Create(HeatingProgram input)
        {
            lock (_sync)
            {
                Validate(input, null);
                var custom = _repository.GetAll();
                var created = Clone(input);
                created.Id = Guid.NewGuid().ToString("N");
                created.IsCustom = true;
                Normalize(created);
                custom.Add(created);
                _repository.SaveAll(custom);
                return Clone(created);
            }
        }

        /// <summary>
        /// Altera e persiste um programa personalizado existente, preservando a imutabilidade dos programas predefinidos.
        /// </summary>
        public HeatingProgram Update(string id, HeatingProgram input)
        {
            lock (_sync)
            {
                var custom = _repository.GetAll();
                var existing = custom.FirstOrDefault(item =>
                    string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));

                if (existing == null)
                {
                    if (PredefinedPrograms().Any(item => item.Id == id))
                    {
                        throw new BusinessRuleException("predefined_program_immutable", "Programas predefinidos não podem ser alterados.");
                    }

                    throw new BusinessRuleException("program_not_found", "Programa de aquecimento não encontrado.");
                }

                Validate(input, id);
                existing.Name = input.Name;
                existing.Food = input.Food;
                existing.TimeSeconds = input.TimeSeconds;
                existing.Power = input.Power;
                existing.HeatingCharacter = input.HeatingCharacter;
                existing.Instructions = input.Instructions;
                Normalize(existing);
                _repository.SaveAll(custom);
                return Clone(existing);
            }
        }

        /// <summary>
        /// Exclui um programa personalizado, preservando a imutabilidade dos programas predefinidos.
        /// </summary>
        public void Delete(string id)
        {
            lock (_sync)
            {
                if (PredefinedPrograms().Any(item => item.Id == id))
                {
                    throw new BusinessRuleException("predefined_program_immutable", "Programas predefinidos não podem ser excluídos.");
                }

                var custom = _repository.GetAll();
                var existing = custom.FirstOrDefault(item =>
                    string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
                if (existing == null)
                {
                    throw new BusinessRuleException("program_not_found", "Programa de aquecimento não encontrado.");
                }

                custom.Remove(existing);
                _repository.SaveAll(custom);
            }
        }

        /// <summary>
        /// Verifica campos obrigatórios, limites e exclusividade do caractere de aquecimento.
        /// </summary>
        private void Validate(HeatingProgram input, string currentId)
        {
            if (input == null || string.IsNullOrWhiteSpace(input.Name) ||
                string.IsNullOrWhiteSpace(input.Food) ||
                string.IsNullOrWhiteSpace(input.HeatingCharacter))
            {
                throw new BusinessRuleException("required_fields", "Nome, alimento, tempo, potência e caractere são obrigatórios.");
            }

            if (input.TimeSeconds < 1)
            {
                throw new BusinessRuleException("invalid_time", "O tempo deve ser maior que zero.");
            }

            if (input.Power < 1 || input.Power > 10)
            {
                throw new BusinessRuleException("invalid_power", "A potência deve estar entre 1 e 10.");
            }

            if (input.HeatingCharacter.Length != 1 || char.IsWhiteSpace(input.HeatingCharacter[0]))
            {
                throw new BusinessRuleException("invalid_character", "Informe exatamente um caractere de aquecimento visível.");
            }

            if (input.HeatingCharacter == ".")
            {
                throw new BusinessRuleException("reserved_character", "O caractere ponto é reservado para o aquecimento manual.");
            }

            if (GetAll().Any(item =>
                !string.Equals(item.Id, currentId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(item.HeatingCharacter, input.HeatingCharacter, StringComparison.Ordinal)))
            {
                throw new BusinessRuleException("duplicate_character", "Esse caractere de aquecimento já está em uso.");
            }
        }

        /// <summary>
        /// Remove espaços desnecessários e padroniza os dados antes da persistência.
        /// </summary>
        private static void Normalize(HeatingProgram program)
        {
            program.Name = program.Name.Trim();
            program.Food = program.Food.Trim();
            program.Instructions = string.IsNullOrWhiteSpace(program.Instructions)
                ? null
                : program.Instructions.Trim();
            program.IsCustom = true;
        }

        /// <summary>
        /// Cria o catálogo fixo dos cinco programas de aquecimento exigidos pelo projeto.
        /// </summary>
        private static IList<HeatingProgram> PredefinedPrograms()
        {
            return new List<HeatingProgram>
            {
                NewPredefined("pipoca", "Pipoca", "Pipoca (de micro-ondas)", 180, 7, "*",
                    "Observar o barulho de estouros do milho. Caso haja um intervalo de mais de 10 segundos entre um estouro e outro, interrompa o aquecimento."),
                NewPredefined("leite", "Leite", "Leite", 300, 5, "#",
                    "Cuidado com o aquecimento de líquidos: o choque térmico aliado ao movimento do recipiente pode causar fervura imediata e queimaduras."),
                NewPredefined("carne-boi", "Carnes de boi", "Carne em pedaço ou fatias", 840, 4, "+",
                    "Interrompa o processo na metade e vire o conteúdo para obter descongelamento uniforme."),
                NewPredefined("frango", "Frango", "Frango (qualquer corte)", 480, 7, "=",
                    "Interrompa o processo na metade e vire o conteúdo para obter descongelamento uniforme."),
                NewPredefined("feijao", "Feijão", "Feijão congelado", 480, 9, "~",
                    "Deixe o recipiente destampado. Em recipientes plásticos, tenha cuidado ao retirar, pois podem perder resistência em altas temperaturas.")
            };
        }

        /// <summary>
        /// Monta uma instância predefinida com os valores e instruções fornecidos.
        /// </summary>
        private static HeatingProgram NewPredefined(
            string id,
            string name,
            string food,
            int time,
            int power,
            string character,
            string instructions)
        {
            return new HeatingProgram
            {
                Id = id,
                Name = name,
                Food = food,
                TimeSeconds = time,
                Power = power,
                HeatingCharacter = character,
                Instructions = instructions,
                IsCustom = false
            };
        }

        /// <summary>
        /// Copia um programa para impedir que consumidores alterem diretamente o objeto armazenado.
        /// </summary>
        private static HeatingProgram Clone(HeatingProgram source)
        {
            return new HeatingProgram
            {
                Id = source.Id,
                Name = source.Name,
                Food = source.Food,
                TimeSeconds = source.TimeSeconds,
                Power = source.Power,
                HeatingCharacter = source.HeatingCharacter,
                Instructions = source.Instructions,
                IsCustom = source.IsCustom
            };
        }
    }
}
