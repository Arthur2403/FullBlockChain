using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlockChain1
{
    public class BlockChain
    {
        public int Difficulty { get; private set; } = 1;
        public List<Block> Chain { get; set; }

        private readonly HashingService _hashingServise;
        private readonly MiningService _miningServise;

        public readonly double _targetBlockTime = 3;
        public readonly int _adjustmentInterval = 2;
        public BlockChain(int difficulty)
        {
            Chain = new List<Block>();
            _hashingServise = new HashingService();
            _miningServise = new MiningService(_hashingServise);
            this.Difficulty = difficulty;
            AddGenesisBlock();
        }
        private void AddGenesisBlock()
        {
            var genesisBlock = new Block
            {
                Index = 0,
                TimeStamp = DateTime.UtcNow,
                Author = "",
                Data = "",
                PreviousHash = "0"
            };
            _miningServise.MineBLock(genesisBlock, 1);

            Chain.Add(genesisBlock);
        }
        public void AddBlock(string data, string author)
        {
            var lastBlock = Chain[Chain.Count - 1];
            var newBlock = new Block
            {
                Index = lastBlock.Index + 1,
                TimeStamp = DateTime.UtcNow,
                Author = author,
                Data = data,
                PreviousHash = lastBlock.Hash,
                DifficultyAtMining = this.Difficulty,
            };
            _miningServise.MineBLock(newBlock, newBlock.DifficultyAtMining);
            Chain.Add(newBlock);
            if (newBlock.Index % _adjustmentInterval == 0)
            {
                AdjustDifficulty();
            }
        }
        public bool IsChainValid()
        {
            return FindFirstInvalidBlock() == null;
        }

        private void AdjustDifficulty()
        {
            var recent = Chain.Where(b => b.Index > 0).TakeLast(_adjustmentInterval).ToList();
            if (recent.Count == 0) return;

            var avgTime = recent.Average(b => b.MiningDuration);

            if(avgTime < _targetBlockTime)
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
        public record InvalidBlockReport(Block Block, int Index, string Reason);
        public InvalidBlockReport FindFirstInvalidBlock()
        {
            if (Chain.Count == 0)
                return null;

            for (int i = 0; i < Chain.Count; i++)
            {
                var current = Chain[i];

                if (i > 0)
                {
                    var previous = Chain[i - 1];
                    if (current.PreviousHash != previous.Hash)
                    {
                        return new InvalidBlockReport(
                            current,
                            current.Index,
                            "Invalid previous hash"
                        );
                    }
                }

                var trueHash = _hashingServise.ComputeHash(current);
                if (current.Hash != trueHash)
                {
                    return new InvalidBlockReport(
                        current,
                        current.Index,
                        "Invalid hash"
                    );
                }

                int requiredDifficulty = current.DifficultyAtMining > 0 ? current.DifficultyAtMining : Difficulty;
                string targetPrefix = new string('0', requiredDifficulty);

                if (!current.Hash.StartsWith(targetPrefix))
                {
                    return new InvalidBlockReport(
                        current,
                        current.Index,
                        $"Invalid proof of work"
                    );
                }
            }

            return null;
        }
        public void RepairChain(int startIndex)
        {
            if (Chain.Count == 0)
            {
                return;
            }

            if (startIndex < 0 || startIndex >= Chain.Count)
            {
                Console.WriteLine($"Invalid start index");
                return;
            }

            var stopwatch = Stopwatch.StartNew();
            int repairedBlocksCount = 0;
            long totalAttempts = 0;

            for (int i = startIndex; i < Chain.Count; i++)
            {
                var currentBlock = Chain[i];

                if (i > 0)
                {
                    currentBlock.PreviousHash = Chain[i - 1].Hash;
                }

                int targetDifficulty = currentBlock.DifficultyAtMining > 0
                    ? currentBlock.DifficultyAtMining
                    : Difficulty;

                _miningServise.MineBLock(currentBlock, targetDifficulty);
                long blockAttempts = currentBlock.Nonce;

                totalAttempts += blockAttempts;
                repairedBlocksCount++;
            }

            stopwatch.Stop();

            bool isValid = IsChainValid();

            Console.WriteLine($"Repaired blocks: {repairedBlocksCount}");
            Console.WriteLine($"Total attempts: {totalAttempts}");
            Console.WriteLine($"Time spent: {stopwatch.ElapsedMilliseconds} мc");
            Console.WriteLine($"IsChainValid(): {isValid}");
        }
    }
}
