using SPL_TOOLS_BM;
using System.Transactions;

Console.WriteLine("Beginning the program");
SPL_TOOLS_BM.Core myCORE = new Core();

try
{
    myCORE.OutputFolder = myCORE.OutputFolder + @"prod\";
    if (!Directory.Exists(myCORE.OutputFolder))
    {
        Directory.CreateDirectory(myCORE.OutputFolder);
    }

    // Use the first command-line argument if provided; otherwise default to "blindmage"
    myCORE.Player = (args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
        ? args[0]
        : "blindmage";

    string Token = myCORE.GetToken(
        File.ReadAllText(@"C:\devcenter\secrets\extract-accoubnt.txt"),
        File.ReadAllText(@"C:\devcenter\secrets\extract-posting-key.txt"));

    String BattleHistory = await myCORE.GetBattlesAsync(Token, myCORE.Player);
    myCORE.ProcessBattles(BattleHistory);
}
catch (Exception ex)
{
    Console.WriteLine(ex.ToString());
    Environment.Exit (99); 
}

Console.WriteLine(myCORE.LogBM);
Console.WriteLine("Finishing the program");
