using BlockChain1;

var displayService = new BlockChainDisplayService();

var blockChain1 = new BlockChain(1);

Console.WriteLine("Difficulty 1");
blockChain1.AddBlock("Block 1 Data", "Author");
blockChain1.AddBlock("Block 2 Data", "Author");
blockChain1.AddBlock("Block 3 Data", "Author");

blockChain1.AddBlock("Block 4 Data", "Author");
blockChain1.AddBlock("Block 5 Data", "Author");
blockChain1.AddBlock("Block 6 Data", "Author");

blockChain1.AddBlock("Block 7 Data", "Author");
blockChain1.AddBlock("Block 8 Data", "Author");
blockChain1.AddBlock("Block 9 Data", "Author");

blockChain1.Chain[2].Data = "Hacker";


var report = blockChain1.FindFirstInvalidBlock();
if(report != null)
{
    Console.WriteLine(report);
    blockChain1.RepairChain(report.Index);
}
displayService.DisplayChain(blockChain1);
displayService.DisplayDifficultyHistory(blockChain1);