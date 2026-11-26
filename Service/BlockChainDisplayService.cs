using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlockChain1.Service
{
    public class BlockChainDisplayService
    {
        public void DisplayChain(BlockChain blockChain)
        {
            Console.WriteLine("Blockchain:");
            foreach(var block in blockChain.Chain)
            {
                Console.WriteLine($"Index: {block.Index}");
                Console.WriteLine($"Timestamp: {block.TimeStamp}");
                Console.WriteLine($"Author: {block.Author}");
                Console.WriteLine($"Previous Hash: {block.PreviousHash}");
                Console.WriteLine($"Hash: {block.Hash}");
                Console.WriteLine($"Nonce: {block.Nonce}");
                Console.WriteLine($"Mining duration: {block.MiningDuration} seconds");
                Console.WriteLine($"Transaction: ");
                foreach (var tx in block.Transactions)
                {
                    Console.WriteLine($" - {tx.ToString()}");
                }
                Console.WriteLine(new string('-', 50));
            }
        }
        public void DisplayDifficultyHistory(BlockChain blockChain)
        {
            foreach (var block in blockChain.Chain)
            {
                Console.WriteLine($"Difficulty: {block.DifficultyAtMining}");
                Console.WriteLine($"Mining duration: {block.MiningDuration} seconds");
                Console.WriteLine($"Attempts: {block.Nonce}");
            }
        }
    }
}
