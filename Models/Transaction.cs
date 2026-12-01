using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace BlockChain1.Models
{
    public class Transaction
    {
        public string Id { get; set; }
        public string From { get; set; }
        public decimal Amount { get; set; }
        public string To { get; set; }
        public byte[] SenderPublicKey { get; set; }
        public byte[]? Signature { get; set; }
        public DateTime TimeStamp { get; set; }
        public bool isCoinbase { get; set; }
        public Transaction(string from, string to, decimal amount) 
        {
            Id = Guid.NewGuid().ToString();
            From = from;
            To = to;
            Amount = amount;
            TimeStamp = DateTime.UtcNow;
        }
        public static Transaction CreateCoinbaseTransaction(string to, decimal amount)
        {
            return new Transaction("Coinbase", to, amount) { isCoinbase = true };
        }
        public byte[] GetDataToSign()
        {
            var data = $"{From}{To}{Amount}{TimeStamp}{Id}";
            return Encoding.UTF8.GetBytes(data);
        }
        public string ToRawString()
        {
            return $"{Id}\t{From}\t{To}\t{Amount}\t{TimeStamp}";
        }
        public override string ToString()
        {
            return $"Transaction ID: {Id}, From: {From}, To: {To}, Amount: {Amount}, Timestamp: {TimeStamp}";
        }
    }
}
