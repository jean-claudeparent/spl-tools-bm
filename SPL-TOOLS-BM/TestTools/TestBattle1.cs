using SPL_TOOLS_BM;


namespace TestTools
{
    [TestClass]
    public sealed class TestBattle1
    {




        [TestMethod]
        public async Task TestGetBattleAllOk ()
        {
            // correct account and correct encoded  key and   the real key of the account
            // wait 10 ms to deactivate replay protection of the api
            await Task.Delay(100);
            SPL_TOOLS_BM.Core myCore = new SPL_TOOLS_BM.Core();
            myCore.OutputFolder = myCore.OutputFolder + @"unit-test\variableresult\";
  

            string keyfile = @"c:\devcenter\secrets\spidereyes-postingkey.txt";
            Assert.IsTrue (File.Exists (keyfile), "the file containig the key for the test is missing : " + keyfile);
            string HiveKey = File.ReadAllText(keyfile);
            Assert.IsTrue(HiveKey.Length == 51, "The hive key must have a length of 51 characters" );
            
            try
            {

                string Token = await myCore.GetTokenAsync("spidereyes", HiveKey);
                Assert.IsGreaterThan(9, Token.Length,Token );
                String Result = await myCore.GetBattlesAsync (Token , "blindmage")  ;
                Assert.IsGreaterThan(10000, Result.Length );
                
            }
            catch (Exception ex)
            {
                Assert.Fail (ex.Message);
            }

            Assert.IsFalse(myCore.LogBM.Contains("Unprocessable"), myCore.LogBM ); 



        } // end method
          // end method

        // todo add this file in the ressources of the project
        // "C:\devcenter\source\spl-tools-bm\SPL-TOOLS-BM\specs\battles_blindmage_20261125_140423.json.txt"
        // to get a relative path
        
        [TestMethod]
        public void TestProcessBattleSurrenderWin()
        {
            
            
            try
            {

                string BattleHistory = File.ReadAllText(@"C:\devcenter\source\spl-tools-bm\SPL-TOOLS-BM\specs\Test001.txt");
                SPL_TOOLS_BM.Core myCore = new SPL_TOOLS_BM.Core();
                myCore.Player = "blindmage";
                myCore.ExtractID = "sm_545TmhYt6SNpGaaAroZi";
                myCore.OutputFolder = myCore.OutputFolder + @"unit-test\";
                string Filename = myCore.OutputFolder  + @"blindmage Guild Brawl 2026-12-09 00-50-15 sm_545TmhYt6SNpGaaAroZi.story.txt";
                if (File.Exists (Filename ))
                    File.Delete (Filename);
                myCore.ProcessBattles(BattleHistory );
                Assert.IsFalse(myCore.LogBM.Contains("Unprocessable"), myCore.LogBM);
                String Result = File.ReadAllText(Filename );

                Assert.Contains("This is the story of the battle between blindmage and olygator.", Result );
                Assert.Contains("The guild brawl battle was faught on 2026-12-09 at 00:50:15.", Result);
                Assert.Contains("blindmage won the battle.", Result);
                Assert.Contains("olygator has surrended to blindmage.", Result);
                Assert.Contains("To replay the battle use this url : https://splinterlands.com/battle/sm_545TmhYt6SNpGaaAroZi.", Result);

            }
            catch (Exception ex)
            {
                Assert.Fail(ex.ToString ());
            }
        } // method
     
    [TestMethod]
        public void TestProcessBattleSurrenderLose()
        {
            SPL_TOOLS_BM.Core myCore = new SPL_TOOLS_BM.Core();

            try
            {

                string BattleHistory = File.ReadAllText(@"C:\devcenter\source\spl-tools-bm\SPL-TOOLS-BM\specs\Test002.txt");
                
                myCore.Player = "blindmage";
                myCore.ExtractID = "sm_111TmhYt6SNpGaaAroZi";
                myCore.OutputFolder = myCore.OutputFolder + @"unit-test\";
                string Filename = myCore.OutputFolder + @"blindmage Guild Brawl 2026-12-09 00-50-15 sm_111TmhYt6SNpGaaAroZi.story.txt";
                if (File.Exists(Filename))
                    File.Delete(Filename);
                myCore.ProcessBattles(BattleHistory);

                Assert.IsGreaterThan(25, myCore.LogBM.Length   ); 
                Assert.IsFalse(myCore.LogBM.Contains("Unprocessable"), myCore.LogBM);
                String Result = File.ReadAllText(Filename);
                 
                Assert.Contains("This is the story of the battle between blindmage and spidereyes.", Result);
                Assert.Contains("The guild brawl battle was faught on 2026-12-09 at 00:50:15.", Result);//
                Assert.Contains("spidereyes won the battle.", Result);
                Assert.Contains("blindmage has surrended to spidereyes.", Result);
                Assert.Contains("To replay the battle use this url : https://splinterlands.com/battle/sm_111TmhYt6SNpGaaAroZi.", Result);

            }
            catch (Exception ex)
            {
                
                Assert.Fail(ex.ToString());
            }
        } // method
    }
    // end class
}  //end namespace
