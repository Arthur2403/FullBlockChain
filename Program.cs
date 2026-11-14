using BlockChain1;

var blockChain = new BlockChain();
var displayService = new BlockChainDisplayService();

blockChain.AddBlock("Alex send 1 BTC to Bob", "Alex");
blockChain.AddBlock("Bob send 0.5 BTC to Charlie", "Bob");
blockChain.AddBlock("Charlie send 0.2 BTC to Dave", "Charlie");
blockChain.AddBlock("Dave send 0.1 BTC to Eve", "Dave");
blockChain.AddBlock("Eve send 0.05 BTC to Frank", "Eve");

displayService.DisplayChain(blockChain);
Console.WriteLine("Is valid: " + blockChain.IsChainValid());


blockChain.Chain[2].Data = "Bob send 100 BTC to Charlie";
displayService.DisplayChain(blockChain);
Console.WriteLine("Is valid: " + blockChain.IsChainValid());
