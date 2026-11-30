using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using BlockChain1.Models;

namespace BlockChain1.Service
{
    public class ChainStorageService
    {
        private readonly string _filePath;

        public ChainStorageService(int port)
        {
            _filePath = Path.Combine(AppContext.BaseDirectory, $"chain_{port}.json");
        }

        public void SaveChain(List<Block> chain)
        {
            if (chain == null)
            {
                return;
            }

            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            var json = JsonSerializer.Serialize(chain, options);
            File.WriteAllText(_filePath, json);
        }

        public List<Block>? LoadChain()
        {
            if (!File.Exists(_filePath))
            {
                return null;
            }

            var json = File.ReadAllText(_filePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonSerializer.Deserialize<List<Block>>(json);
        }
    }
}