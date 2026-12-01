using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlockChain1.Models
{
    public class ChainDiagnosticResult
    {
        public bool IsValid { get; set; }
        public int? BlockIndex { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string? TransactionId { get; set; }

        public string FormatMessage()
        {
            if (IsValid)
            {
                return "Chain validation passed: no errors found.";
            }

            return string.IsNullOrWhiteSpace(TransactionId)
                ? $"Block #{BlockIndex}: {Reason}"
                : $"Block #{BlockIndex} Transaction ID: {TransactionId} Reason: {Reason}";
        }
    }
}
