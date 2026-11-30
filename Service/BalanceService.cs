using System;
using System.Collections.Generic;
using BlockChain1.Models;

namespace BlockChain1.Service
{
    public class BalanceService
    {
        public decimal GetBalance(string address, List<Block> chain)
        {
            decimal balance = 0m;
            foreach (var block in chain)
            {
                foreach (var transaction in block.Transactions)
                {
                    if (transaction.To == address)
                    {
                        balance += transaction.Amount;
                    }
                    if (transaction.From == address)
                    {
                        balance -= transaction.Amount;
                    }
                }
            }
            return balance;
        }

        public decimal GetAvailableBalance(string address, List<Block> chain, IEnumerable<Transaction> pendingTransactions)
        {
            var balance = GetBalance(address, chain);
            foreach (var transaction in pendingTransactions)
            {
                if (transaction.From == address)
                {
                    balance -= transaction.Amount;
                }
            }
            return balance;
        }

        public bool HasSufficientBalance(string address, decimal amount, List<Block> chain, List<Transaction> transactions)
        {
            return GetAvailableBalance(address, chain, transactions) >= amount;
        }
    }
}