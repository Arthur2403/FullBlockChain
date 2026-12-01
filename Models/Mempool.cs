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

        private const int MaxPendingPerWallet = 3;
        private static readonly TimeSpan TransactionTtl = TimeSpan.FromMinutes(2);

        private readonly Dictionary<string, DateTime> _arrivalTimes = new Dictionary<string, DateTime>();

        public int Count => _pending.Count;

        public IReadOnlyList<Transaction> PendingTransactions => _pending.AsReadOnly();

        public int RemoveExpiredTransactions(DateTime? nowUtc = null)
        {
            var currentTime = nowUtc ?? DateTime.UtcNow;
            var expiredIds = _arrivalTimes
                .Where(pair => currentTime - pair.Value > TransactionTtl)
                .Select(pair => pair.Key)
                .ToHashSet();

            if (expiredIds.Count == 0)
            {
                return 0;
            }

            var expiredTxs = _pending.Where(tx => expiredIds.Contains(tx.Id)).ToList();
            foreach (var tx in expiredTxs)
            {
                Console.WriteLine(
                    $"Transaction '{tx.Id}' removed from mempool: expired.");
            }

            _pending.RemoveAll(tx => expiredIds.Contains(tx.Id));
            foreach (var id in expiredIds)
            {
                _arrivalTimes.Remove(id);
            }

            return expiredTxs.Count;
        }

        public (bool isSuccess, string message) AddTransaction(Transaction transaction)
        {
            RemoveExpiredTransactions();

            if (!_transactionService.ValidateTransaction(transaction).isValid)
            {
                return (false, "Transaction invalid");
            }

            if (_pending.Any(x => x.Id == transaction.Id))
            {
                return (false, "Transaction already exist");
            }

            int outgoingCount = _pending.Count(x => x.From == transaction.From);
            if (outgoingCount >= MaxPendingPerWallet)
            {
                return (false, $"Wallet '{transaction.From}' already has {MaxPendingPerWallet} unconfirmed outgoing transactions");
            }

            _pending.Add(transaction);
            _arrivalTimes[transaction.Id] = DateTime.UtcNow;
            return (true, "Transaction added successfully");
        }

        public List<Transaction> Peek(int maxCount)
        {
            RemoveExpiredTransactions();
            return _pending.Take(maxCount).ToList();
        }

        public void RemoveTransaction(List<Transaction> transactions)
        {
            var ids = transactions.Select(t => t.Id).ToList();
            _pending.RemoveAll(t => ids.Contains(t.Id));
            foreach (var id in ids)
            {
                _arrivalTimes.Remove(id);
            }
        }
    }
}
