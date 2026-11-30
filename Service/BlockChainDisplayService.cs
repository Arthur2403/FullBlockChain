using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BlockChain1.Models;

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
                Console.WriteLine($"Previous Hash: {block.PreviousHash}");
                Console.WriteLine($"Hash: {block.Hash}");
                Console.WriteLine($"Nonce: {block.Nonce}");
                Console.WriteLine($"Merkle Root: {block.MerkleRoot}");
                Console.WriteLine($"Mining duration: {block.MiningDuration} seconds");
                Console.WriteLine($"Transaction: ");
                foreach (var tx in block.Transactions)
                {
                    Console.WriteLine($" - {tx.ToString()}");
                }
                Console.WriteLine(new string('-', 50));
            }
        }
        public void DisplayMempool(Mempool mempool)
        {
            Console.WriteLine("Mempool: ");
            foreach(var tx in mempool.PendingTransactions)
            {
                Console.WriteLine($" - {tx.ToRawString()}");
            }
            Console.WriteLine(new string('-', 50));
        }
        public void DisplayTransactionHistory(BlockChain blockChain, string address)
        {
            foreach (var block in blockChain.Chain)
            {
                foreach (var tx in block.Transactions)
                {
                    if (tx.From == address || tx.To == address)
                    {
                        Console.WriteLine($"Block {block.Index}: {tx.ToString()}");
                    }
                }
            }
            foreach (var tx in blockChain.Mempool.PendingTransactions)
            {
                if (tx.From == address || tx.To == address)
                {
                    Console.WriteLine($"Mempool: {tx.ToString()}");
                }
            }
        }
    }
}
