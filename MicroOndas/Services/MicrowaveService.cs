using System;
using System.Text;
using MicroOndas.Models;

namespace MicroOndas.Services
{
    /// <summary>
    /// Controla o estado do micro-ondas e aplica as regras de início, pausa, cancelamento e passagem do tempo.
    /// </summary>
    public sealed class MicrowaveService
    {
        private readonly ProgramService _programs;
        private readonly Func<DateTime> _utcNow;
        private readonly object _sync = new object();
        private MicrowaveState _state = MicrowaveState.Stopped;
        private DateTime _lastUpdatedUtc;
        private int _remainingSeconds;
        private int _totalSeconds;
        private int _power = 10;
        private string _heatingCharacter = ".";
        private string _heatingString = string.Empty;
        private string _programId;
        private string _programName = "Manual";

        /// <summary>
        /// Inicializa o serviço com o catálogo de programas e, opcionalmente, um relógio substituível para testes.
        /// </summary>
        public MicrowaveService(ProgramService programs, Func<DateTime> utcNow = null)
        {
            _programs = programs;
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <summary>
        /// Inicia um aquecimento manual ou programado, retoma uma pausa ou acrescenta 30 segundos quando já está aquecendo.
        /// </summary>
        public MicrowaveSnapshot Start(HeatingRequest request)
        {
            lock (_sync)
            {
                ApplyElapsedTime();

                if (_state == MicrowaveState.Heating)
                {
                    return AddThirtySecondsInternal();
                }

                if (_state == MicrowaveState.Paused)
                {
                    _state = MicrowaveState.Heating;
                    _lastUpdatedUtc = _utcNow();
                    return Snapshot();
                }

                request = request ?? new HeatingRequest();
                if (!string.IsNullOrWhiteSpace(request.ProgramId))
                {
                    var program = _programs.GetById(request.ProgramId);
                    _remainingSeconds = program.TimeSeconds;
                    _power = program.Power;
                    _heatingCharacter = program.HeatingCharacter;
                    _programId = program.Id;
                    _programName = program.Name;
                }
                else
                {
                    var time = request.TimeSeconds ?? 30;
                    var power = request.Power ?? 10 ;
                    ValidateManual(time, power);
                    _remainingSeconds = time;
                    _power = power;
                    _heatingCharacter = ".";
                    _programId = null;
                    _programName = "Manual";
                }

                _totalSeconds = _remainingSeconds;
                _heatingString = string.Empty;
                _state = MicrowaveState.Heating;
                _lastUpdatedUtc = _utcNow();
                return Snapshot();
            }
        }

        /// <summary>
        /// Acrescenta 30 segundos ao aquecimento manual que estiver em andamento.
        /// </summary>
        public MicrowaveSnapshot AddThirtySeconds()
        {
            lock (_sync)
            {
                ApplyElapsedTime();
                return AddThirtySecondsInternal();
            }
        }

        /// <summary>
        /// Pausa um aquecimento ativo ou cancela e limpa a operação quando ele já não está aquecendo.
        /// </summary>
        public MicrowaveSnapshot PauseOrCancel()
        {
            lock (_sync)
            {
                ApplyElapsedTime();
                if (_state == MicrowaveState.Heating)
                {
                    _state = MicrowaveState.Paused;
                    return Snapshot();
                }

                ResetInternal();
                return Snapshot();
            }
        }

        /// <summary>
        /// Cancela imediatamente a operação atual e restaura o estado inicial.
        /// </summary>
        public MicrowaveSnapshot Cancel()
        {
            lock (_sync)
            {
                ResetInternal();
                return Snapshot();
            }
        }

        /// <summary>
        /// Atualiza o tempo transcorrido e devolve uma Snapshot imutável do estado atual.
        /// </summary>
        public MicrowaveSnapshot GetStatus()
        {
            lock (_sync)
            {
                ApplyElapsedTime();
                return Snapshot();
            }
        }

        /// <summary>
        /// Calcula os segundos transcorridos desde a última atualização e avança o processamento do alimento.
        /// </summary>
        private void ApplyElapsedTime()
        {
            if (_state != MicrowaveState.Heating)
            {
                return;
            }

            var elapsedSeconds = (int)(_utcNow() - _lastUpdatedUtc).TotalSeconds;
            if (elapsedSeconds < 1)
            {
                return;
            }

            var processedSeconds = Math.Min(elapsedSeconds, _remainingSeconds);
            var group = new string(_heatingCharacter[0], _power) + " ";
            var text = new StringBuilder(_heatingString);
            for (var second = 0; second < processedSeconds; second++)
            {
                text.Append(group);
            }

            _heatingString = text.ToString();
            _remainingSeconds -= processedSeconds;
            _lastUpdatedUtc = _lastUpdatedUtc.AddSeconds(processedSeconds);

            if (_remainingSeconds == 0)
            {
                _state = MicrowaveState.Completed;
                _heatingString += "Aquecimento concluído";
            }
        }

        /// <summary>
        /// Executa a regra interna de acréscimo de tempo depois que o estado já foi sincronizado.
        /// </summary>
        private MicrowaveSnapshot AddThirtySecondsInternal()
        {
            if (_state != MicrowaveState.Heating)
            {
                throw new BusinessRuleException(
                    "not_heating",
                    "Só é possível acrescentar tempo durante o aquecimento.");
            }

            if (!string.IsNullOrWhiteSpace(_programId))
            {
                throw new BusinessRuleException(
                    "program_time_locked",
                    "Não é permitido acrescentar tempo a um programa de aquecimento.");
            }

            _remainingSeconds += 30;
            _totalSeconds += 30;
            return Snapshot();
        }

        /// <summary>
        /// Valida os limites de tempo e potência permitidos no aquecimento manual.
        /// </summary>
        private static void ValidateManual(int time, int power)
        {
            if (time < 1 || time > 120)
            {
                throw new BusinessRuleException(
                    "invalid_time",
                    "Informe um tempo válido entre 1 e 120 segundos.");
            }

            if (power < 1 || power > 10)
            {
                throw new BusinessRuleException(
                    "invalid_power",
                    "A potência deve estar entre 1 e 10.");
            }
        }

        /// <summary>
        /// Limpa todos os dados da operação e retorna o micro-ondas ao estado parado.
        /// </summary>
        private void ResetInternal()
        {
            _state = MicrowaveState.Stopped;
            _remainingSeconds = 0;
            _totalSeconds = 0;
            _power = 10;
            _heatingCharacter = ".";
            _heatingString = string.Empty;
            _programId = null;
            _programName = "Manual";
        }

        /// <summary>
        /// Cria uma cópia somente para leitura dos dados que podem ser enviados ao cliente.
        /// </summary>
        private MicrowaveSnapshot Snapshot()
        {
            return new MicrowaveSnapshot
            {
                State = _state,
                RemainingSeconds = _remainingSeconds,
                TotalSeconds = _totalSeconds,
                Power = _power,
                HeatingCharacter = _heatingCharacter,
                HeatingString = _heatingString,
                ProgramId = _programId,
                ProgramName = _programName,
                IsProgram = !string.IsNullOrWhiteSpace(_programId),
                CanAddTime = _state == MicrowaveState.Heating && string.IsNullOrWhiteSpace(_programId)
            };
        }
    }
}
