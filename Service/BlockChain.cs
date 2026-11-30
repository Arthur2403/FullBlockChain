using System;
using System.Collections.Generic;
using System.Linq;
using BlockChain1.Models;

namespace BlockChain1.Service
{
    public class BlockChain
    {
        public int Difficulty { get; private set; } = 1;
        public List<Block> Chain { get; set; }

        private readonly HashingService _hashingServise;
        private readonly MiningService _miningServise;
        private readonly BalanceService _balanceService;
        private readonly TransactionService _transactionService;

        private const decimal minerReward = 50m;

        public Mempool Mempool { get; private set; } = new Mempool();
        public int _maxTransactionsPerBlock { get; private set; } = 3;

        public readonly double _targetBlockTime = 3;
        public readonly int _adjustmentInterval = 2;

        public BlockChain(int difficulty)
        {
            Chain = new List<Block>();
            _hashingServise = new HashingService();
            _miningServise = new MiningService(_hashingServise);
            _balanceService = new BalanceService();
            _transactionService = new TransactionService();
            Difficulty = difficulty;
            AddGenesisBlock();
        }

        private void AddGenesisBlock()
        {
            var genesisBlock = new Block
            {
                Index = 0,
                TimeStamp = DateTime.Parse("01.01.2023 00:00:00"),
                Transactions = new List<Transaction>(),
                PreviousHash = "0",
                DifficultyAtMining = 1
            };
            genesisBlock.MerkleRoot = _hashingServise.ComputeMerkleRoot(genesisBlock.Transactions);
            _miningServise.MineBLock(genesisBlock, 1);

            Chain.Add(genesisBlock);
        }

        public (Block data, bool success) MinePending(string minerAddress)
        {
            var batch = Mempool.Peek(_maxTransactionsPerBlock);
            var transactionCopy = new List<Transaction>(batch);

            var coinbaseTransaction = Transaction.CreateCoinbaseTransaction(minerAddress, minerReward);
            transactionCopy.Insert(0, coinbaseTransaction);

            foreach (var tx in transactionCopy)
            {
                if (tx.isCoinbase) continue;
                if (!_balanceService.HasSufficientBalance(tx.From, tx.Amount, Chain, batch.Where(t => t.Id != tx.Id).ToList()))
                {
                    Console.WriteLine($"Insufficient balance for transaction: {tx.ToString()}");
                    throw new ArgumentException($"Insufficient balance for transaction: {tx.ToString()}");
                }
            }

            var lastBlock = Chain[Chain.Count - 1];
            var newBlock = new Block
            {
                Index = lastBlock.Index + 1,
                TimeStamp = DateTime.UtcNow,
                Transactions = transactionCopy,
                PreviousHash = lastBlock.Hash,
                DifficultyAtMining = Difficulty,
            };

            if (!ValidateBlock(newBlock, Chain)) return (null, false);

            newBlock.MerkleRoot = _hashingServise.ComputeMerkleRoot(newBlock.Transactions);

            _miningServise.MineBLock(newBlock, newBlock.DifficultyAtMining);
            Chain.Add(newBlock);
            Mempool.RemoveTransaction(batch);

            if (newBlock.Index % _adjustmentInterval == 0)
            {
                AdjustDifficulty();
            }

            return (newBlock, true);
        }

        public void AddTransaction(Transaction transaction)
        {
            if (!_balanceService.HasSufficientBalance(transaction.From, transaction.Amount, Chain, Mempool.PendingTransactions.ToList()))
            {
                Console.WriteLine($"Insufficient balance for transaction: {transaction.ToString()}");
                throw new ArgumentException($"Insufficient balance for transaction: {transaction.ToString()}");
            }

            var result = Mempool.AddTransaction(transaction);
            if (!result.isSuccess)
            {
                throw new ArgumentException(result.message);
            }
        }

        public bool IsChainValid(List<Block> chain)
        {
            if (chain == null || chain.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < chain.Count; i++)
            {
                var currentBlock = chain[i];

                if (i == 0 || currentBlock.Index == 0)
                {
                    if (currentBlock.Index != 0 ||
                        currentBlock.Transactions == null ||
                        currentBlock.Transactions.Count != 0 ||
                        currentBlock.DifficultyAtMining != 1)
                    {
                        return false;
                    }

                    if (currentBlock.Hash != _hashingServise.ComputeHash(currentBlock))
                    {
                        return false;
                    }

                    continue;
                }

                var previousBlock = chain[i - 1];

                if (currentBlock.Hash != _hashingServise.ComputeHash(currentBlock))
                {
                    return false;
                }

                if (currentBlock.PreviousHash != previousBlock.Hash)
                {
                    return false;
                }

                var reqDiff = currentBlock.DifficultyAtMining > 0 ? currentBlock.DifficultyAtMining : Difficulty;
                if (string.IsNullOrEmpty(currentBlock.Hash) ||
                    currentBlock.Hash.Length < reqDiff ||
                    currentBlock.Hash.Substring(0, reqDiff) != new string('0', reqDiff))
                {
                    return false;
                }

                var computeMerkleRoot = _hashingServise.ComputeMerkleRoot(currentBlock.Transactions);
                if (currentBlock.MerkleRoot != computeMerkleRoot)
                {
                    return false;
                }

                if (!ValidateBlock(currentBlock, chain.Take(i).ToList()))
                {
                    return false;
                }
            }

            return true;
        }

        private void AdjustDifficulty()
        {
            var recent = Chain.Where(b => b.Index > 0).TakeLast(_adjustmentInterval).ToList();
            if (recent.Count == 0) return;

            var avgTime = recent.Average(b => b.MiningDuration);

            if (avgTime < _targetBlockTime)
            {
                Difficulty++;
                Console.WriteLine($"Difficulty increased to {Difficulty}");
            }
            else if (avgTime > _targetBlockTime)
            {
                Difficulty = Math.Max(1, Difficulty - 1);
                Console.WriteLine($"Difficulty decreased to {Difficulty}");
            }
        }

        public bool TryAddBlock(Block block)
        {
            if (block == null)
            {
                return false;
            }

            var lastBlock = Chain.LastOrDefault();
            if (lastBlock == null)
            {
                return false;
            }

            if (block.Index != lastBlock.Index + 1 || block.PreviousHash != lastBlock.Hash)
            {
                return false;
            }

            if (ValidateBlock(block, Chain))
            {
                Chain.Add(block);
                Mempool.RemoveTransaction(block.Transactions);
                return true;
            }

            return false;
        }

        public bool ValidateBlock(Block block, List<Block> chainHistory)
        {
            if (block.Transactions == null || block.Transactions.Count > _maxTransactionsPerBlock || block.Transactions.Count == 0)
            {
                return false;
            }

            var rewardTransaction = block.Transactions.FirstOrDefault();

            if (rewardTransaction == null ||
                !rewardTransaction.isCoinbase ||
                rewardTransaction.Amount != minerReward ||
                rewardTransaction.From != "Coinbase" ||
                string.IsNullOrWhiteSpace(rewardTransaction.To))
            {
                return false;
            }

            var ids = chainHistory.SelectMany(b => b.Transactions).Select(t => t.Id).ToHashSet();
            var accepted = new List<Transaction>();

            foreach (var tx in block.Transactions)
            {
                if (tx == rewardTransaction)
                {
                    continue;
                }

                if (tx.isCoinbase || ids.Contains(tx.Id) || accepted.Any(t => t.Id == tx.Id))
                {
                    return false;
                }

                var validationResult = _transactionService.ValidateTransaction(tx);
                if (!validationResult.isValid)
                {
                    return false;
                }

                if (!_balanceService.HasSufficientBalance(tx.From, tx.Amount, chainHistory, accepted))
                {
                    return false;
                }

                accepted.Add(tx);
            }

            return true;
        }

        public bool TryReplaceChain(List<Block> newChain)
        {
            if (newChain == null || newChain.Count <= Chain.Count)
            {
                return false;
            }

            if (!IsChainValid(newChain))
            {
                return false;
            }

            if (newChain.Sum(x => x.DifficultyAtMining) < Chain.Sum(x => x.DifficultyAtMining))
            {
                return false;
            }

            var previousPending = Mempool.PendingTransactions.ToList();

            Chain = new List<Block>(newChain);
            Mempool.RemoveTransaction(previousPending);

            var confirmedIds = Chain
                .SelectMany(b => b.Transactions)
                .Select(t => t.Id)
                .ToHashSet();

            foreach (var tx in previousPending)
            {
                if (confirmedIds.Contains(tx.Id))
                {
                    continue;
                }

                try
                {
                    AddTransaction(tx);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Dropped pending transaction {tx.Id} after chain replacement: {ex.Message}");
                }
            }

            return true;
        }
        public bool TryLoadChain(List<Block>? loadedChain)
        {
            if (loadedChain == null || loadedChain.Count == 0)
            {
                return false;
            }

            if (!IsChainValid(loadedChain))
            {
                return false;
            }

            Chain = new List<Block>(loadedChain);
            var lastBlock = Chain[Chain.Count - 1];
            Difficulty = Math.Max(1, lastBlock.DifficultyAtMining > 0 ? lastBlock.DifficultyAtMining : Difficulty);
            Mempool.RemoveTransaction(Mempool.PendingTransactions.ToList());
            return true;
        }
    }
}