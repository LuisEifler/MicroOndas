using System;
using System.IO;
using System.Text;

namespace MicroOndas.Infrastructure
{
    public sealed class ExceptionLogger
    {
        private readonly string _logDirectory;
        private readonly object _sync = new object();

        public ExceptionLogger(string logDirectory)
        {
            _logDirectory = logDirectory;
        }

        public void Log(Exception exception, string context)
        {
            try
            {
                lock (_sync)
                {
                    Directory.CreateDirectory(_logDirectory);
                    var file = Path.Combine(
                        _logDirectory,
                        "errors-" + DateTime.UtcNow.ToString("yyyyMMdd") + ".log");

                    var entry = new StringBuilder()
                        .AppendLine(new string('=', 80))
                        .AppendLine("UTC: " + DateTime.UtcNow.ToString("O"))
                        .AppendLine("Contexto: " + context)
                        .AppendLine("Exception: " + exception)
                        .AppendLine("Inner Exception: " + (exception.InnerException == null
                            ? "(nenhuma)"
                            : exception.InnerException.ToString()))
                        .AppendLine("StackTrace: " + exception.StackTrace)
                        .ToString();

                    File.AppendAllText(file, entry, Encoding.UTF8);
                }
            }
            catch
            {
                // O logger não deve ocultar a exceção original.
            }
        }
    }
}
