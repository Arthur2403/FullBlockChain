using System;
using System.Linq;
using BlockChain1.Models;

namespace BlockChain1.Service
{
    public class TransactionAuditService
    {
        private readonly TransactionService _transactionService;
        private readonly BalanceService _balanceService;

        public int CheckedCount { get; private set; }
        public int AcceptedCount { get; private set; }
        public int RejectedCount { get; private set; }

        public TransactionAuditService(TransactionService transactionService, BalanceService balanceService)
        {
            _transactionService = transactionService;
            _balanceService = balanceService;
        }

        public void RecordAccepted()
        {
            CheckedCount++;
            AcceptedCount++;
        }

        public void RecordRejected()
        {
            CheckedCount++;
            RejectedCount++;
        }

        public (bool isValid, string reason) ValidateTransactionById(string txId, BlockChain blockChain)
        {
            CheckedCount++;

            if (string.IsNullOrWhiteSpace(txId))
            {
                RejectedCount++;
                return (false, "Transaction Id is empty.");
            }

            var tx = blockChain.Mempool.PendingTransactions.FirstOrDefault(t => t.Id == txId)
                ?? blockChain.Chain.SelectMany(b => b.Transactions).FirstOrDefault(t => t.Id == txId);

            if (tx == null)
            {
                RejectedCount++;
                return (false, "Transaction with specified Id was not found.");
            }

            if (string.IsNullOrWhiteSpace(tx.From))
            {
                RejectedCount++;
                return (false, "Missing sender address.");
            }

            if (string.IsNullOrWhiteSpace(tx.To))
            {
                RejectedCount++;
                return (false, "Missing recipient address.");
            }

            if (tx.Amount <= 0)
            {
                RejectedCount++;
                return (false, "Amount must be greater than zero.");
            }

            if (tx.Signature == null || tx.Signature.Length == 0)
            {
                RejectedCount++;
                return (false, "Missing digital signature.");
            }

            if (!_transactionService.ValidateTransaction(tx).isValid)
            {
                RejectedCount++;
                return (false, "Invalid digital signature or altered transaction data.");
            }

            var isInMempool = blockChain.Mempool.PendingTransactions.Any(t => t.Id == tx.Id);
            if (isInMempool)
            {
                var otherPendingAmount = blockChain.Mempool.PendingTransactions
                    .Where(t => t.Id != tx.Id && t.From == tx.From)
                    .Sum(t => t.Amount);
                var confirmedBalance = _balanceService.GetBalance(tx.From, blockChain.Chain);

                if (confirmedBalance - otherPendingAmount < tx.Amount)
                {
                    RejectedCount++;
                    return (false, "Insufficient sender balance.");
                }
            }

            AcceptedCount++;
            return (true, "Transaction signature, fields, and balance are valid.");
        }
    }
}