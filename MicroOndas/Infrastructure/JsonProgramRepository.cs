using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MicroOndas.Models;
using Newtonsoft.Json;

namespace MicroOndas.Infrastructure
{
    public sealed class JsonProgramRepository : IProgramRepository
    {
        private readonly string _filePath;

        public JsonProgramRepository(string filePath)
        {
            _filePath = filePath;
        }

        public IList<HeatingProgram> GetAll()
        {
            if (!File.Exists(_filePath))
            {
                return new List<HeatingProgram>();
            }

            var json = File.ReadAllText(_filePath, Encoding.UTF8);
            return string.IsNullOrWhiteSpace(json)
                ? new List<HeatingProgram>()
                : JsonConvert.DeserializeObject<List<HeatingProgram>>(json)
                    ?? new List<HeatingProgram>();
        }

        public void SaveAll(IList<HeatingProgram> programs)
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var temporaryFile = _filePath + ".tmp";
            File.WriteAllText(
                temporaryFile,
                JsonConvert.SerializeObject(programs.ToList(), Formatting.Indented),
                Encoding.UTF8);

            if (File.Exists(_filePath))
            {
                File.Replace(temporaryFile, _filePath, null);
            }
            else
            {
                File.Move(temporaryFile, _filePath);
            }
        }
    }
}
