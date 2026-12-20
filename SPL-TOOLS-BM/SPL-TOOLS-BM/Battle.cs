using NBitcoin;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using static NBitcoin.RPC.BlockchainTimestamp;

namespace SPL_TOOLS_BM
{
    public  class Battle
    {

        public const string TagPlayer2 = "{{player2}}";
        public string TypeBattle="";
        public DateTime DateBattle = DateTime.Now  ;
        public string id= "";
        public string Player1 ="";
        public string Player2 ="";
        public  string FileName = "error.txt";
        public string StoryContent = "";
        public string Winner = "" ;
        public string DebugInfo = "";
        public string TypeResult = "";
        public string Looser = "";

        public void Death (string Target, string killedBy)
        {
            if (string.IsNullOrEmpty (killedBy))
                {
                AddStory(Target + " died.");
            }
            else;
            { 
            AddStory($"{Target} was killed by {killedBy}.");
            }
        }

        public  void AddStory(string Text)
        {
            StoryContent = StoryContent + Text + "\n";
        }

        public void UpdateStory(string OldValue1 , string NewValue1)
        {
            StoryContent = StoryContent.Replace(OldValue1, NewValue1);
        }

        public void DebugStory(string Text)
        {
            StoryContent = StoryContent + "Debug: " +  Text + "\n";
        }



    }  // end class  }  
} // end namespace
