using BlockChain1.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlockChain1.Service
{
    public class HashingService
    {
        public string ComputeHash(Block block)
        {
            var transactionRawData = string.Concat(block.Transactions.Select(t=>t.ToRawString()));
            var blockData = $"{block.Index}{block.TimeStamp}{block.Author}{transactionRawData}{block.PreviousHash}{block.Nonce}{block.DifficultyAtMining}";
            return ComputeHash(blockData);
        }
        private string ComputeHash(string input)
        {
            using(var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(input);
                var hashBytes = sha256.ComputeHash(bytes);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }

        }
    }
}
