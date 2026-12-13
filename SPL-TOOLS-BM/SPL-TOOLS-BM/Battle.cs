using NBitcoin;
using System;
using System.Collections.Generic;
using System.Text;

namespace SPL_TOOLS_BM
{
    public  class Battle
    {

        public string TypeBattle="";
        public DateTime DateBattle = DateTime.Now  ;
        public string? id;
        public string Player1 ="";
        public string Player2 ="";
        public  string FileName = "error.txt";
        public string StoryContent = "";
        public string Winner = "" ;
        public string DebugInfo = "";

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

        private void AddStory(string Text)
        {
            StoryContent = StoryContent + Text + "\n";
        }


    }  // end class  }  
} // end namespace
