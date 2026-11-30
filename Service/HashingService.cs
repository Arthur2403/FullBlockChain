using BlockChain1.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BlockChain1.Service
{
    public class HashingService
    {
        public string ComputeHash(Block block)
        {
            var merkleRoot = ComputeMerkleRoot(block.Transactions);
            var blockData = $"{block.Index}{block.TimeStamp:O}{merkleRoot}{block.PreviousHash}{block.Nonce}{block.DifficultyAtMining}";
            return ComputeHash(blockData);
        }

        private string ComputeHash(string input)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(input);
            var hashBytes = sha256.ComputeHash(bytes);
            return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
        }

        public string ComputeMerkleRoot(List<Transaction> transactions)
        {
            if (transactions == null || transactions.Count == 0)
            {
                return string.Empty;
            }

            var hashes = transactions.Select(t => ComputeHash(t.ToRawString())).ToList();

            while (hashes.Count > 1)
            {
                var newHashes = new List<string>();
                for (int i = 0; i < hashes.Count; i += 2)
                {
                    if (i + 1 < hashes.Count)
                    {
                        var combinedHashes = ComputeHash(hashes[i] + hashes[i + 1]);
                        newHashes.Add(combinedHashes);
                    }
                    else
                    {
                        newHashes.Add(hashes[i]);
                    }
                }
                hashes = newHashes;
            }

            return hashes[0];
        }
    }
}