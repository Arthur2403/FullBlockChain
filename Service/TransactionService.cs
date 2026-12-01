using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BlockChain1.Models;

namespace BlockChain1.Service
{
    public class TransactionService
    {
        private readonly WalletService _walletService;
        public TransactionService()
        {
            _walletService = new WalletService();
        }
        public Transaction CreateTransaction(Wallet sender, string to, decimal amount)
        {
            var tx = new Transaction(sender.Address, to, amount);
            tx.SenderPublicKey = sender.PublicKey;
            tx.Signature = sender.Sign(tx.GetDataToSign());
            var validationResult = ValidateTransaction(tx);

            if (!validationResult.isValid)
            {
                throw new ArgumentException(validationResult.errorMessage);
            }

            return tx;
        }
        public (bool isValid, string errorMessage) ValidateTransaction(Transaction tx)
        {
            if (tx.isCoinbase)
            {
                return (true, string.Empty);
            }
            if (string.IsNullOrEmpty(tx.From))
            {
                return (false, "Invalid sender address");
            }
            if (string.IsNullOrEmpty(tx.To))
            {
                return (false, "Invalid recipient address");
            }
            if (tx.Amount <= 0)
            {
                return (false, "Invalid transaction amount");
            }
            if (tx.Signature == null || tx.SenderPublicKey == null)
            {
                return (false, "Transaction must have a signature and sender public key");
            }
            if(!_walletService.VerifySignature(tx.GetDataToSign(), tx.Signatue, tx.SenderPublicKey)){
                return (false, "Invalid signature");
            }


            return (true, string.Empty);
        }
    }
}
