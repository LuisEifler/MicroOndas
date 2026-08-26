using System;
using System.IO;
using System.Web.Hosting;
using MicroOndas.Services;

namespace MicroOndas.Infrastructure
{
    public static class AppServices
    {
        private static readonly Lazy<ProgramService> ProgramsLazy =
            new Lazy<ProgramService>(() => new ProgramService(
                new JsonProgramRepository(Path.Combine(AppDataPath, "programas-customizados.json"))));

        private static readonly Lazy<MicrowaveService> MicrowaveLazy =
            new Lazy<MicrowaveService>(() => new MicrowaveService(Programs));

        private static readonly Lazy<AuthenticationService> AuthenticationLazy =
            new Lazy<AuthenticationService>(() => new AuthenticationService(
                Path.Combine(AppDataPath, "credentials.json"),
                TimeSpan.FromHours(8)));

        private static readonly Lazy<ExceptionLogger> LoggerLazy =
            new Lazy<ExceptionLogger>(() => new ExceptionLogger(Path.Combine(AppDataPath, "Logs")));

        public static ProgramService Programs { get { return ProgramsLazy.Value; } }
        public static MicrowaveService Microwave { get { return MicrowaveLazy.Value; } }
        public static AuthenticationService Authentication { get { return AuthenticationLazy.Value; } }
        public static ExceptionLogger Logger { get { return LoggerLazy.Value; } }

        private static string AppDataPath
        {
            get
            {
                return HostingEnvironment.MapPath("~/App_Data")
                    ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data");
            }
        }
    }
}
