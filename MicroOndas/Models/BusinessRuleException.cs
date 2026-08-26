using System;

namespace MicroOndas.Models
{
    public sealed class BusinessRuleException : Exception
    {
        public string Code { get; private set; }

        public BusinessRuleException(string code, string message)
            : base(message)
        {
            Code = code;
        }
    }
}
