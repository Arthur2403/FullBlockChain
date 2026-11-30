using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BlockChain1.Service;

namespace BlockChain1.Models
{
    public class Mempool
    {
        private readonly List<Transaction> _pending = new List<Transaction>();
        private readonly TransactionService _transactionService = new TransactionService();

        public int Count => _pending.Count;

        public IReadOnlyList<Transaction> PendingTransactions => _pending.AsReadOnly();

        public (bool isSuccess, string message) AddTransaction(Transaction transaction)
        {
            if (!_transactionService.ValidateTransaction(transaction).isValid)
            {
                return (false, "Transaction invalid");
            }
            if (_pending.Any(x => x.Id == transaction.Id))
            {
                return (false, "Transaction already exist");
            }
            _pending.Add(transaction);
            return (true, "Transaction added successfully");
        }

        public List<Transaction> Peek(int maxCount)
        {
            return _pending.Take(maxCount).ToList();
        }
        public void RemoveTransaction(List<Transaction> transactions)
        {
            var ids = transactions.Select(t => t.Id).ToList();
            _pending.RemoveAll(t=> ids.Contains(t.Id));
        }
    }
}
