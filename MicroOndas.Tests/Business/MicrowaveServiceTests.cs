using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MicroOndas.Infrastructure;
using MicroOndas.Services;
using MicroOndas.Models;

namespace MicroOndas.Tests.Business
{
    [TestClass]
    public class MicrowaveServiceTests
    {
        private ProgramService _programs;
        private MicrowaveService _microwave;
        private DateTime _currentTime;

        [TestInitialize]
        public void Initialize()
        {
            _currentTime = new DateTime(2026, 8, 24, 12, 0, 0, DateTimeKind.Utc);
            _programs = new ProgramService(new MemoryProgramRepository());
            _microwave = new MicrowaveService(_programs, () => _currentTime);
        }

        [TestMethod]
        public void StartWithoutValuesUsesQuickStartDefaults()
        {
            var result = _microwave.Start(new HeatingRequest());

            Assert.AreEqual(MicrowaveState.Heating, result.State);
            Assert.AreEqual(30, result.RemainingSeconds);
            Assert.AreEqual(10, result.Power);
            Assert.AreEqual(".", result.HeatingCharacter);
        }

        [TestMethod]
        public void ManualHeatingRejectsTimeOutsideOneToOneHundredTwentySeconds()
        {
            AssertBusinessRule("invalid_time", () =>
                _microwave.Start(new HeatingRequest { TimeSeconds = 121, Power = 10 }));
        }

        [TestMethod]
        public void ManualHeatingUsesDefaultPowerTen()
        {
            var result = _microwave.Start(new HeatingRequest { TimeSeconds = 90 });

            Assert.AreEqual(90, result.RemainingSeconds);
            Assert.AreEqual(10, result.Power);
        }

        [TestMethod]
        public void StatusUsesElapsedTimeAndCompletesHeating()
        {
            _microwave.Start(new HeatingRequest { TimeSeconds = 1, Power = 3 });
            _currentTime = _currentTime.AddSeconds(1);
            var result = _microwave.GetStatus();

            Assert.AreEqual(MicrowaveState.Completed, result.State);
            Assert.AreEqual(0, result.RemainingSeconds);
            Assert.AreEqual("... Aquecimento concluído", result.HeatingString);
        }

        [TestMethod]
        public void HeatingContinuesEvenWhenStatusIsNotPolledEverySecond()
        {
            _microwave.Start(new HeatingRequest { TimeSeconds = 10, Power = 1 });
            _currentTime = _currentTime.AddSeconds(3);
            var result = _microwave.GetStatus();

            Assert.AreEqual(7, result.RemainingSeconds);
            Assert.AreEqual(". . . ", result.HeatingString);
        }

        [TestMethod]
        public void StartDuringManualHeatingAddsThirtySeconds()
        {
            _microwave.Start(new HeatingRequest { TimeSeconds = 20, Power = 5 });
            var result = _microwave.Start(new HeatingRequest());

            Assert.AreEqual(50, result.RemainingSeconds);
        }

        [TestMethod]
        public void PauseThenStartResumesWithoutLosingTime()
        {
            _microwave.Start(new HeatingRequest { TimeSeconds = 20, Power = 5 });
            _currentTime = _currentTime.AddSeconds(1);
            var paused = _microwave.PauseOrCancel();
            var resumed = _microwave.Start(new HeatingRequest());

            Assert.AreEqual(MicrowaveState.Paused, paused.State);
            Assert.AreEqual(19, resumed.RemainingSeconds);
            Assert.AreEqual(MicrowaveState.Heating, resumed.State);
        }

        [TestMethod]
        public void SecondPauseCancelPressCancelsAndClearsData()
        {
            _microwave.Start(new HeatingRequest { TimeSeconds = 20, Power = 5 });
            _microwave.PauseOrCancel();
            var result = _microwave.PauseOrCancel();

            Assert.AreEqual(MicrowaveState.Stopped, result.State);
            Assert.AreEqual(0, result.RemainingSeconds);
            Assert.AreEqual(string.Empty, result.HeatingString);
        }

        [TestMethod]
        public void PredefinedProgramCannotReceiveAdditionalTime()
        {
            _microwave.Start(new HeatingRequest { ProgramId = "pipoca" });

            AssertBusinessRule("program_time_locked", () => _microwave.AddThirtySeconds());
        }

        [TestMethod]
        public void PredefinedProgramsAreCompleteAndUseUniqueNonDotCharacters()
        {
            var predefined = _programs.GetAll().Where(item => !item.IsCustom).ToList();

            Assert.AreEqual(5, predefined.Count);
            Assert.IsFalse(predefined.Any(item => item.HeatingCharacter == "."));
            Assert.AreEqual(5, predefined.Select(item => item.HeatingCharacter).Distinct().Count());
        }

        [TestMethod]
        public void CustomProgramIsPersistedAndDisplayedAsCustom()
        {
            var created = _programs.Create(new HeatingProgram
            {
                Name = "Arroz",
                Food = "Arroz pronto",
                TimeSeconds = 80,
                Power = 6,
                HeatingCharacter = "@"
            });

            Assert.IsTrue(created.IsCustom);
            Assert.IsTrue(_programs.GetAll().Any(item => item.Id == created.Id));
        }

        [TestMethod]
        public void CustomProgramRejectsRepeatedCharacter()
        {
            AssertBusinessRule("duplicate_character", () => _programs.Create(new HeatingProgram
            {
                Name = "Teste",
                Food = "Teste",
                TimeSeconds = 10,
                Power = 5,
                HeatingCharacter = "*"
            }));
        }

        private static void AssertBusinessRule(string code, Action action)
        {
            try
            {
                action();
                Assert.Fail("Era esperada uma BusinessRuleException.");
            }
            catch (BusinessRuleException exception)
            {
                Assert.AreEqual(code, exception.Code);
            }
        }

        private sealed class MemoryProgramRepository : IProgramRepository
        {
            private IList<HeatingProgram> _items = new List<HeatingProgram>();

            public IList<HeatingProgram> GetAll()
            {
                return _items.Select(Clone).ToList();
            }

            public void SaveAll(IList<HeatingProgram> programs)
            {
                _items = programs.Select(Clone).ToList();
            }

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
}
