using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlockChain1
{
    public class BlockChain
    {
        public List<Block> Chain { get; set; }

        private readonly HashingService _hashingServise;

        public BlockChain()
        {
            Chain = new List<Block>();
            _hashingServise = new HashingService();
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
            genesisBlock.Hash = _hashingServise.ComputeHash(genesisBlock);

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
            };
            newBlock.Hash = _hashingServise.ComputeHash(newBlock);
            Chain.Add(newBlock);
        }
        public bool IsChainValid()
        {
            for (int i = 1; i < Chain.Count; i++)
            {
                var currentBlock = Chain[i];
                var previousBlock = Chain[i - 1];
                if (currentBlock.Hash != _hashingServise.ComputeHash(currentBlock))
                {
                    return false;
                }
                if (currentBlock.PreviousHash != previousBlock.Hash)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
