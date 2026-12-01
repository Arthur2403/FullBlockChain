using BlockChain1.Models;
using BlockChain1.Service;
using System.Globalization;

Console.WriteLine("Enter Port");
var port = int.Parse(Console.ReadLine());

var blockChain = new BlockChain(1);
var displayService = new BlockChainDisplayService();
var transactionService = new TransactionService();
var walletService = new WalletService();
var balanceService = new BalanceService();
var auditService = new TransactionAuditService(transactionService, balanceService);
var storageService = new ChainStorageService(port);
var p2pService = new P2pService(blockChain, port);

var savedChain = storageService.LoadChain();
if (savedChain != null)
{
    bool restored;
    lock (blockChain)
    {
        restored = blockChain.TryLoadChain(savedChain);
    }
    Console.WriteLine(restored
        ? $"Chain restored from file. Blocks: {blockChain.Chain.Count}"
        : "Saved chain invalid");
}

Console.WriteLine("Other node port");
var connectPort = int.Parse(Console.ReadLine());
if (connectPort > 0 && connectPort != port)
{
    p2pService.AddPeer("127.0.0.1", connectPort);
}

_ = p2pService.ListenAsync();

if (connectPort > 0 && connectPort != port)
{
    p2pService.AddPeer("127.0.0.1", connectPort);
    await p2pService.SyncPeersAsync();
    await p2pService.SyncChainAsync();
}

var aliceWallet = walletService.CreateWallet("Alice");
var bobWallet = walletService.CreateWallet("Bob");
var charlieWallet = walletService.CreateWallet("Charlie");
var eveWallet = walletService.CreateWallet("Eve");
var frankWallet = walletService.CreateWallet("Frank");

var wallets = new List<Wallet> { aliceWallet, bobWallet, charlieWallet, eveWallet, frankWallet };
var activeWallet = aliceWallet;

var enter = "";
do
{
    Console.WriteLine("Menu");
    Console.WriteLine("1. Add Transaction");
    Console.WriteLine("2. Add Block");
    Console.WriteLine("3. Display Chain");
    Console.WriteLine("4. Validate Chain");
    Console.WriteLine("5. Balance");
    Console.WriteLine("6. Display Mempool");
    Console.WriteLine("7. Sync chain");
    Console.WriteLine("8. Create wallet");
    Console.WriteLine("9. Select active wallet");
    Console.WriteLine("10. Transaction history");
    Console.WriteLine("11. Display Peers");
    Console.WriteLine("12. Check transaction by Id");
    Console.WriteLine("13. Transaction audit report");
    Console.WriteLine("14. Corrupted transactions");
    Console.WriteLine("15. Chain diagnostic");
    enter = Console.ReadLine();

    switch (enter)
    {
        case "1":
            try
            {
                Console.WriteLine("Enter recipient address:");
                var toAddress = Console.ReadLine();

                Console.WriteLine("Enter amount:");
                var amount = decimal.Parse(Console.ReadLine()!.Replace(',', '.'), CultureInfo.InvariantCulture);

                var transaction = transactionService.CreateTransaction(activeWallet, toAddress!, amount);
                lock (blockChain)
                {
                    blockChain.Mempool.RemoveExpiredTransactions();
                    blockChain.SubmitTransaction(transaction);
                }
                auditService.RecordAccepted();
                Console.WriteLine("Transaction added successfully");
                await p2pService.BroadcastTransaction(transaction);
            }
            catch (Exception ex)
            {
                auditService.RecordRejected();
                Console.WriteLine($"Error: {ex.Message}");
            }
            break;
        case "2":
            try
            {
                (Block data, bool success) result;
                lock (blockChain)
                {
                    blockChain.Mempool.RemoveExpiredTransactions();
                    result = blockChain.MinePending(activeWallet.Address);
                    if (result.success)
                    {
                        storageService.SaveChain(blockChain.Chain);
                    }
                }

                if (result.success)
                {
                    Console.WriteLine("Block added successfully");
                    await p2pService.BroadcastBlock(result.data);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            break;
        case "3":
            displayService.DisplayChain(blockChain);
            break;
        case "4":
            var isValid = blockChain.IsChainValid(blockChain.Chain);
            Console.WriteLine($"BlockChain is valid: {isValid}");
            break;
        case "5":
            var confirmed = balanceService.GetBalance(activeWallet.Address, blockChain.Chain);
            var available = balanceService.GetAvailableBalance(activeWallet.Address, blockChain.Chain, blockChain.Mempool.PendingTransactions);
            Console.WriteLine($"{activeWallet.Name} balance: {confirmed} (available: {available})");
            break;
        case "6":
            lock (blockChain)
            {
                blockChain.Mempool.RemoveExpiredTransactions();
                displayService.DisplayMempool(blockChain.Mempool);
            }
            break;

        case "7":
            await p2pService.SyncChainAsync();
            lock (blockChain)
            {
                blockChain.Mempool.RemoveExpiredTransactions();
                storageService.SaveChain(blockChain.Chain);
            }
            break;
        case "8":
            Console.WriteLine("Enter wallet name:");
            var walletName = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(walletName))
            {
                var createdWallet = walletService.CreateWallet(walletName);
                wallets.Add(createdWallet);
                activeWallet = createdWallet;
                Console.WriteLine($"Wallet created: {createdWallet.Name}, Address: {createdWallet.Address}");
            }
            break;
        case "9":
            for (int i = 0; i < wallets.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {wallets[i].Name} ({wallets[i].Address})");
            }
            Console.WriteLine("Select wallet number:");
            if (int.TryParse(Console.ReadLine(), out int idx) && idx >= 1 && idx <= wallets.Count)
            {
                activeWallet = wallets[idx - 1];
                Console.WriteLine($"Active wallet: {activeWallet.Name} ({activeWallet.Address})");
            }
            else
            {
                Console.WriteLine("Invalid option. Please try again.");
            }
            break;
        case "10":
            displayService.DisplayTransactionHistory(blockChain, activeWallet.Address);
            break;
        case "11":
            foreach (var peer in p2pService.Peers)
            {
                Console.WriteLine($"{peer.ip}:{peer.port}");
            }
            break;
        case "12":
            Console.WriteLine("Enter transaction Id:");
            var txId = Console.ReadLine() ?? string.Empty;
            (bool isValid, string reason) checkResult;
            lock (blockChain)
            {
                checkResult = auditService.ValidateTransactionById(txId, blockChain);
            }
            Console.WriteLine(checkResult.isValid
                ? $"Result: Valid ({checkResult.reason})"
                : $"Result: Invalid. Reason: {checkResult.reason}");
            break;

        case "13":
            Console.WriteLine($"Checked transactions: {auditService.CheckedCount}");
            Console.WriteLine($"Accepted transactions: {auditService.AcceptedCount}");
            Console.WriteLine($"Rejected transactions: {auditService.RejectedCount}");
            break;
        case "14":
            List<CorruptedTransactionInfo> corrupted;
            lock (blockChain)
            {
                corrupted = blockChain.FindCorruptedTransactions();
            }
            displayService.DisplayCorruptedTransactions(corrupted);
            break;
        case "15":
            ChainDiagnosticResult diagnostic;
            lock (blockChain)
            {
                diagnostic = blockChain.FindFirstInvalidBlock();
            }
            displayService.DisplayChainDiagnostic(diagnostic);
            break;
        case "16":
            Console.Write("Enter block index to re-broadcast: ");
            if (int.TryParse(Console.ReadLine(), out int blockIndex))
            {
                await p2pService.BroadcastBlockByIndexAsync(blockIndex);
            }
            else
            {
                Console.WriteLine("Invalid block index.");
            }
            break;
        case "exit":
            break;
        default:
            Console.WriteLine("Invalid option. Please try again.");
            break;
    }
} while (enter != "exit");