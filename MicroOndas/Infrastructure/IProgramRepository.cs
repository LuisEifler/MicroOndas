using System.Collections.Generic;
using MicroOndas.Models;

namespace MicroOndas.Infrastructure
{
    public interface IProgramRepository
    {
        IList<HeatingProgram> GetAll();
        void SaveAll(IList<HeatingProgram> programs);
    }
}
