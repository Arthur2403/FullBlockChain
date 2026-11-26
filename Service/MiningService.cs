using BlockChain1.Models;
using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlockChain1.Service
{
    public class MiningService
    {
        private readonly HashingService _hashingService;
        public MiningService(HashingService hashingService)
        {
            _hashingService = hashingService;
        }

        public void MineBLock(Block block, int difficulty)
        {
            var target = new string('0', difficulty);
            var stopwatch = Stopwatch.StartNew();

            while (true)
            {
                block.Hash = _hashingService.ComputeHash(block);
                if (block.Hash.Substring(0, difficulty) == target)
                {
                    stopwatch.Stop();
                    block.MiningDuration = stopwatch.Elapsed.TotalSeconds;
                    Console.WriteLine($"Block mined: {block.Hash} in {stopwatch.ElapsedMilliseconds} ms with Nonce: {block.Nonce}");
                    break;
                }
                block.Nonce++;
                if (block.Nonce % 500000 == 0)
                {
                    Console.WriteLine($"Mining... Current Nonce: {block.Nonce}, Current Hash: {block.Hash}");
                }
            }
        }
    }
}
