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
        public string GetTransactionHash(Transaction transaction)
        {
            if (transaction == null)
            {
                return string.Empty;
            }

            var raw = transaction.ToRawString() ?? string.Empty;
            return ComputeHash(raw);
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
        public class MerkleProofStep
        {
            public string SiblingHash { get; set; } = string.Empty;
            public bool IsLeft { get; set; }
        }

        public List<MerkleProofStep> GetMerkleProof(List<Transaction> transactions, string transactionId)
        {
            var proof = new List<MerkleProofStep>();
            if (transactions == null || transactions.Count == 0 || string.IsNullOrWhiteSpace(transactionId))
            {
                return proof;
            }

            int index = transactions.FindIndex(t => t.Id == transactionId);
            if (index == -1)
            {
                return proof;
            }

            var hashes = transactions.Select(t => ComputeHash(t.ToRawString())).ToList();

            while (hashes.Count > 1)
            {
                var newHashes = new List<string>();
                int nextIndex = -1;

                for (int i = 0; i < hashes.Count; i += 2)
                {
                    if (i + 1 < hashes.Count)
                    {
                        if (i == index)
                        {
                            proof.Add(new MerkleProofStep { SiblingHash = hashes[i + 1], IsLeft = false });
                            nextIndex = newHashes.Count;
                        }
                        else if (i + 1 == index)
                        {
                            proof.Add(new MerkleProofStep { SiblingHash = hashes[i], IsLeft = true });
                            nextIndex = newHashes.Count;
                        }

                        newHashes.Add(ComputeHash(hashes[i] + hashes[i + 1]));
                    }
                    else
                    {
                        if (i == index)
                        {
                            nextIndex = newHashes.Count;
                        }

                        newHashes.Add(hashes[i]);
                    }
                }

                index = nextIndex;
                hashes = newHashes;
            }

            return proof;
        }

        public bool VerifyMerkleProof(Transaction transaction, List<MerkleProofStep> proof, string merkleRoot)
        {
            if (transaction == null || proof == null || string.IsNullOrWhiteSpace(merkleRoot))
            {
                return false;
            }

            var currentHash = ComputeHash(transaction.ToRawString());

            foreach (var step in proof)
            {
                currentHash = step.IsLeft
                    ? ComputeHash(step.SiblingHash + currentHash)
                    : ComputeHash(currentHash + step.SiblingHash);
            }

            return string.Equals(currentHash, merkleRoot, StringComparison.OrdinalIgnoreCase);
        }
    }
}