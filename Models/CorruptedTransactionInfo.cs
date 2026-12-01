using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlockChain1.Models
{
    public class CorruptedTransactionInfo
    {
        public string TransactionId { get; set; } = string.Empty;
        public int PositionInBlock { get; set; }
        public string OriginalHash { get; set; } = string.Empty;
        public string CurrentHash { get; set; } = string.Empty;
    }
}
