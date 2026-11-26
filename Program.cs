using BlockChain1.Service;
using BlockChain1.Models;

var blockChain = new BlockChain(1);
var displayService = new BlockChainDisplayService();
var transactionService = new TransactionService();

var listTransaction = new List<Transaction> 
{
    transactionService.CreateTransaction("Alice", "Bob", 10);
    transactionService.CreateTransaction("Bob", "Charlie", 5);
    transactionService.CreateTransaction("Charlie", "Dave", 2);
};


Console.WriteLine("Menu");
var enter = Console.ReadLine();
while (enter != "exit")
{
    if (enter == "addTr")
    {
        listTransaction.Add(transactionService.CreateTransaction("Eve", "Frank", 3));
    }
    else if (enter == "add")
    {
        blockChain.AddBlock(listTransaction, "Author");
        Console.WriteLine("Block added.");
    }
    else if (enter == "display")
    {
        displayService.DisplayChain(blockChain);
    }
    else if(enter == "validate")
    {
        Console.WriteLine("Is valid: " + blockChain.IsChainValid());
    }
    Console.WriteLine("Menu");
    enter = Console.ReadLine();
}

