using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
        private const int HalvingInterval = 5;

        private readonly Dictionary<string, string> _referenceTxHashes = new Dictionary<string, string>();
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
            RegisterBlockTransactionHashes(genesisBlock);
        }
        public decimal GetCurrentReward()
        {
            int minedBlocksCount = Math.Max(0, Chain.Count);
            int halvings = minedBlocksCount / HalvingInterval;

            decimal reward = minerReward;
            for (int i = 0; i < halvings; i++)
            {
                reward /= 2m;
            }

            return reward;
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
            decimal reward = GetCurrentReward();
            RegisterBlockTransactionHashes(newBlock);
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
        public bool IsAlreadyInChain(string txId)
        {
            if (string.IsNullOrWhiteSpace(txId))
            {
                return false;
            }

            return Chain.Any(block => block.Transactions != null &&
                                     block.Transactions.Any(tx => tx.Id == txId));
        }

        public void SubmitTransaction(Transaction transaction)
        {
            if (transaction == null)
            {
                throw new ArgumentException("Transaction cannot be null.");
            }

            if (IsAlreadyInChain(transaction.Id))
            {
                throw new ArgumentException($"Transaction '{transaction.Id}' is already in the blockchain.");
            }

            AddTransaction(transaction);
        }
        public void RegisterBlockTransactionHashes(Block block)
        {
            if (block?.Transactions == null)
            {
                return;
            }

            foreach (var tx in block.Transactions)
            {
                if (tx != null && !string.IsNullOrWhiteSpace(tx.Id) && !_referenceTxHashes.ContainsKey(tx.Id))
                {
                    _referenceTxHashes[tx.Id] = _hashingServise.GetTransactionHash(tx);
                }
            }
        }

        public List<CorruptedTransactionInfo> FindCorruptedTransactions()
        {
            var corrupted = new List<CorruptedTransactionInfo>();

            if (Chain == null)
            {
                return corrupted;
            }

            foreach (var block in Chain)
            {
                if (block?.Transactions == null)
                {
                    continue;
                }

                for (int i = 0; i < block.Transactions.Count; i++)
                {
                    var tx = block.Transactions[i];
                    if (tx == null || string.IsNullOrWhiteSpace(tx.Id))
                    {
                        continue;
                    }

                    if (!_referenceTxHashes.TryGetValue(tx.Id, out var originalHash))
                    {
                        continue;
                    }

                    var currentHash = _hashingServise.GetTransactionHash(tx);
                    if (!string.Equals(currentHash, originalHash, StringComparison.OrdinalIgnoreCase))
                    {
                        corrupted.Add(new CorruptedTransactionInfo
                        {
                            TransactionId = tx.Id,
                            PositionInBlock = i,
                            OriginalHash = originalHash,
                            CurrentHash = currentHash
                        });
                    }
                }
            }

            return corrupted;
        }
        public Block? GetBlockByIndex(int index)
        {
            if (Chain == null || index < 0)
            {
                return null;
            }

            return Chain.FirstOrDefault(b => b != null && b.Index == index);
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
        public ChainDiagnosticResult FindFirstInvalidBlock(List<Block>? targetChain = null)
        {
            var chainToCheck = targetChain ?? Chain;

            if (chainToCheck == null || chainToCheck.Count == 0)
            {
                return new ChainDiagnosticResult
                {
                    IsValid = false,
                    BlockIndex = null,
                    Reason = "Chain is empty or not initialized."
                };
            }

            for (int i = 0; i < chainToCheck.Count; i++)
            {
                var currentBlock = chainToCheck[i];
                if (currentBlock == null)
                {
                    return new ChainDiagnosticResult
                    {
                        IsValid = false,
                        BlockIndex = i,
                        Reason = "Block is null."
                    };
                }

                if (i == 0 || currentBlock.Index == 0)
                {
                    if (currentBlock.Index != 0)
                    {
                        return new ChainDiagnosticResult
                        {
                            IsValid = false,
                            BlockIndex = currentBlock.Index,
                            Reason = "Invalid genesis block index (expected 0)."
                        };
                    }

                    if (currentBlock.Transactions == null || currentBlock.Transactions.Count != 0)
                    {
                        return new ChainDiagnosticResult
                        {
                            IsValid = false,
                            BlockIndex = currentBlock.Index,
                            Reason = "Genesis block must not contain transactions."
                        };
                    }

                    if (currentBlock.DifficultyAtMining != 1)
                    {
                        return new ChainDiagnosticResult
                        {
                            IsValid = false,
                            BlockIndex = currentBlock.Index,
                            Reason = "Invalid genesis block mining difficulty (expected 1)."
                        };
                    }

                    var expectedGenesisHash = _hashingServise.ComputeHash(currentBlock);
                    if (currentBlock.Hash != expectedGenesisHash)
                    {
                        return new ChainDiagnosticResult
                        {
                            IsValid = false,
                            BlockIndex = currentBlock.Index,
                            Reason = "Genesis block hash is corrupted."
                        };
                    }

                    continue;
                }

                var previousBlock = chainToCheck[i - 1];

                if (currentBlock.PreviousHash != previousBlock.Hash)
                {
                    return new ChainDiagnosticResult
                    {
                        IsValid = false,
                        BlockIndex = currentBlock.Index,
                        Reason = $"Broken link to previous block (PreviousHash does not match Hash of block #{previousBlock.Index})."
                    };
                }

                if (currentBlock.Transactions == null || currentBlock.Transactions.Count == 0)
                {
                    return new ChainDiagnosticResult
                    {
                        IsValid = false,
                        BlockIndex = currentBlock.Index,
                        Reason = "Block contains no transactions."
                    };
                }

                if (currentBlock.Transactions.Count > _maxTransactionsPerBlock)
                {
                    return new ChainDiagnosticResult
                    {
                        IsValid = false,
                        BlockIndex = currentBlock.Index,
                        Reason = $"Exceeded maximum transactions per block ({currentBlock.Transactions.Count} > {_maxTransactionsPerBlock})."
                    };
                }

                var expectedMerkleRoot = _hashingServise.ComputeMerkleRoot(currentBlock.Transactions);
                if (currentBlock.MerkleRoot != expectedMerkleRoot)
                {
                    return new ChainDiagnosticResult
                    {
                        IsValid = false,
                        BlockIndex = currentBlock.Index,
                        Reason = "MerkleRoot does not match current block transactions."
                    };
                }

                var reqDiff = currentBlock.DifficultyAtMining > 0 ? currentBlock.DifficultyAtMining : Difficulty;
                var prefix = new string('0', reqDiff);
                if (string.IsNullOrEmpty(currentBlock.Hash) ||
                    currentBlock.Hash.Length < reqDiff ||
                    !currentBlock.Hash.StartsWith(prefix))
                {
                    return new ChainDiagnosticResult
                    {
                        IsValid = false,
                        BlockIndex = currentBlock.Index,
                        Reason = $"Block hash does not satisfy difficulty requirement ({reqDiff} leading zeros required)."
                    };
                }

                var expectedBlockHash = _hashingServise.ComputeHash(currentBlock);
                if (currentBlock.Hash != expectedBlockHash)
                {
                    return new ChainDiagnosticResult
                    {
                        IsValid = false,
                        BlockIndex = currentBlock.Index,
                        Reason = "Block hash is corrupted."
                    };
                }

                var rewardTransaction = currentBlock.Transactions.FirstOrDefault();
                if (rewardTransaction == null ||
                    !rewardTransaction.isCoinbase ||
                    rewardTransaction.Amount != minerReward ||
                    rewardTransaction.From != "Coinbase" ||
                    string.IsNullOrWhiteSpace(rewardTransaction.To))
                {
                    return new ChainDiagnosticResult
                    {
                        IsValid = false,
                        BlockIndex = currentBlock.Index,
                        TransactionId = rewardTransaction?.Id,
                        Reason = "Invalid coinbase reward transaction."
                    };
                }

                var historySlice = chainToCheck.Take(i).ToList();
                var existingIds = historySlice.SelectMany(b => b.Transactions ?? Enumerable.Empty<Transaction>())
                                              .Select(t => t.Id)
                                              .ToHashSet();
                var acceptedInBlock = new List<Transaction>();

                foreach (var tx in currentBlock.Transactions)
                {
                    if (tx == rewardTransaction)
                    {
                        continue;
                    }

                    if (tx == null)
                    {
                        return new ChainDiagnosticResult
                        {
                            IsValid = false,
                            BlockIndex = currentBlock.Index,
                            Reason = "Block contains a null transaction."
                        };
                    }

                    if (tx.isCoinbase)
                    {
                        return new ChainDiagnosticResult
                        {
                            IsValid = false,
                            BlockIndex = currentBlock.Index,
                            TransactionId = tx.Id,
                            Reason = "Unexpected coinbase transaction inside block."
                        };
                    }

                    if (existingIds.Contains(tx.Id) || acceptedInBlock.Any(t => t.Id == tx.Id))
                    {
                        return new ChainDiagnosticResult
                        {
                            IsValid = false,
                            BlockIndex = currentBlock.Index,
                            TransactionId = tx.Id,
                            Reason = "Duplicate transaction ID."
                        };
                    }

                    var validationResult = _transactionService.ValidateTransaction(tx);
                    if (!validationResult.isValid)
                    {
                        return new ChainDiagnosticResult
                        {
                            IsValid = false,
                            BlockIndex = currentBlock.Index,
                            TransactionId = tx.Id,
                            Reason = "Transaction failed validation."
                        };
                    }

                    if (!_balanceService.HasSufficientBalance(tx.From, tx.Amount, historySlice, acceptedInBlock))
                    {
                        return new ChainDiagnosticResult
                        {
                            IsValid = false,
                            BlockIndex = currentBlock.Index,
                            TransactionId = tx.Id,
                            Reason = $"Insufficient balance for sender '{tx.From}'."
                        };
                    }

                    acceptedInBlock.Add(tx);
                }
            }

            return new ChainDiagnosticResult
            {
                IsValid = true,
                Reason = "Chain validation passed."
            };
        }
    }
}