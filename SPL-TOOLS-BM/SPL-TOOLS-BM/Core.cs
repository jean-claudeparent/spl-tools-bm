        using Microsoft.VisualBasic;
        using NBitcoin;
        using System;
        using System.IO;
        using System.Net.Http;
        using System.Security.Cryptography;
        using System.Text;
        using System.Text.Json;
        using System.Text.Json.Nodes;
        using System.Threading.Tasks;


        namespace SPL_TOOLS_BM
        {
        public class Core
        {
            private static readonly HttpClient _httpClient = new HttpClient();
            private const string SplinterlandsApiBase = "https://api2.splinterlands.com";
        private const string MatchSurrender = "Surrender";
        private Dictionary<int, string>? _cardNamesCache = null;


        private const string  SPLUIbase = "https://splinterlands.com/battle/";
        public string OutputFolder = @"c:\devcenter\data\spl-tools-bm\";
        public string Player = "";
        private   Battle CurrentBattle = new Battle();
        public  string LogBM =   "";
        private  JsonNode? battleToProcess = null ;
        private  JsonNode? battleDetailToProcess = null;
        public string ExtractID = "";
       


        public async Task<string> GetTokenAsync(string hiveAccount, string postingKey)
            {
                try
                {
                                    if ((postingKey.Length  == 51) && (postingKey [0] == '5'))                    {
                        // the key is not compressed, compress it
                        postingKey  = HiveKeyConverter.CompressHiveWif(postingKey );



                            } // end if
                    long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    string message = $"{hiveAccount}{timestamp}";

                    // 1. Hach the raw message in SHA-256 (without  Bitcoin prefix)
                    byte[] messageBytes = Encoding.UTF8.GetBytes(message);
                    byte[] hashBytes = SHA256.HashData(messageBytes);
                    uint256 hash = new uint256(hashBytes);

                    // 2. Load' the private key in WIF Hive format and génerate a signature compressed (65 bytes)
                    BitcoinSecret secret = new BitcoinSecret(postingKey, Network.Main);
                    CompactSignature compactSig = secret.PrivateKey.SignCompact(hash, forceLowR: true);

                    // 3. Assemble the byte of recovery (RecoveryId + 31 for compress key) and the 64 bytes
                    byte[] fullSig = new byte[65];
                    fullSig[0] = (byte)(compactSig.RecoveryId + 31);
                    Array.Copy(compactSig.Signature, 0, fullSig, 1, 64);

                    // 4. convert to hex lowercase (the format that splinterlands use)
                    string signatureHex = Convert.ToHexString(fullSig).ToLowerInvariant();

                // 5. Call the connection API for Splinterlands using POST
                string url = $"{SplinterlandsApiBase}/players/v2/login";

                var payload = new
                {
                    name = hiveAccount,
                    ts = timestamp,
                    sig = signatureHex
                };

                string jsonPayload = JsonSerializer.Serialize(payload);
                using var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await _httpClient.PostAsync(url, content);

                // Optional: Read response before EnsureSuccessStatusCode to log exact API error messages if it fails
                string responseString = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    Logging($"s02 HTTP {(int)response.StatusCode} ({response.ReasonPhrase}): {responseString}");
                    throw new Exception($"HTTP {(int)response.StatusCode} ({response.ReasonPhrase}) - {responseString}");
                }

                using (JsonDocument doc = JsonDocument.Parse(responseString))
                    {
                        if (doc.RootElement.TryGetProperty("token", out JsonElement tokenElement))
                        {
                        Logging("The token has been received");
                            return tokenElement.GetString();
                        } // end if
                    Logging("s01 Connection was successfull but the token has a problem : json=" + JsonSerializer.Serialize(doc));
                        throw new Exception("s01 Connection was successfull but the token has a problem : json=" +  JsonSerializer.Serialize(doc));
                    } // end using
                } // end try
                catch (Exception ex)
                {
                Logging("s02 Error while getting the token : " + ex.Message);
                 
                    throw new Exception("s02 Error while getting the token : " + ex.Message );

                } // end catch
            }  // end method

            public string GetToken(string hiveAccount, string postingKey)
            {
                return GetTokenAsync(hiveAccount, postingKey).GetAwaiter().GetResult();
            }  // end method
            public async Task<string> GetBattlesAsync(string Token, string Player)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(Player))
                    {
                        throw new ArgumentException("Player name cannot be null or empty.");
                    }  // end if

                    if (!Directory.Exists(OutputFolder))
                    {
                        Directory.CreateDirectory(OutputFolder);
                    }  // end if

                    // Build the request URL with player, username, and authentication token
                    string url = $"{SplinterlandsApiBase}/battle/history?player={Uri.EscapeDataString(Player)}";

                    if (!string.IsNullOrWhiteSpace(Token))
                    {
                        url += $"&username={Uri.EscapeDataString(Player)}&token={Uri.EscapeDataString(Token)}";
                    }

                    HttpResponseMessage response = await _httpClient.GetAsync(url);
                    response.EnsureSuccessStatusCode();

                    string jsonResponse = await response.Content.ReadAsStringAsync();
                    jsonResponse = FormatJson(jsonResponse);

                    // Save the raw JSON response to your OutputFolder
                    string fileName = $"battles_{Player}_yyyyMMdd_HHmmss.json.txt";
                    string filePath = Path.Combine(OutputFolder, fileName);
                    await File.WriteAllTextAsync(filePath, jsonResponse, Encoding.UTF8);

                    return jsonResponse;
                }
                catch (Exception ex)
                {
                Logging($"s03 Error while getting battles for {Player}: {ex.Message}");
                    throw new Exception($"s03 Error while getting battles for {Player}: {ex.Message}");
                }
            }

            public static string FormatJson (string  rawawjson)
            {
                using JsonDocument doc = JsonDocument.Parse(rawawjson);
                return  JsonSerializer.Serialize(doc, new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                });


            }
            // end method

            public void ProcessBattles(string BattleHistory)
            {


                JsonNode root = JsonNode.Parse(BattleHistory)!;
                JsonArray battles = root["battles"]!.AsArray();
            Logging("Number of battles from splinterlands: " + battles.Count.ToString ());

                for (int i = 0; i < battles.Count; i++)
                {
                    CurrentBattle = new Battle() ;
                CurrentBattle.DebugStory("p1,p2,w l" + CurrentBattle.Player1
                + CurrentBattle.Player2 + CurrentBattle.Winner + CurrentBattle.Looser);

                battleToProcess = battles[i];
                    if (battleToProcess == null) continue;
                    ExtractData();
                CurrentBattle.DebugStory("after extract p1,p2,w l" + CurrentBattle.Player1 
                + CurrentBattle.Player2 + CurrentBattle.Winner + CurrentBattle.Looser     ); 
            
                
                if ((ExtractID.Length > 1) && (!  CurrentBattle.id.Contains (ExtractID ))) continue;
                
                HeaderStory();
                TellTeams();
                TellStory();
                FooterStory();
                CurrentBattle.DebugStory("p1,p2,w l" + CurrentBattle.Player1
                + CurrentBattle.Player2 + CurrentBattle.Winner + CurrentBattle.Looser);

                PostProcessStory();



                    WriteStory( CurrentBattle.FileName ,CurrentBattle.StoryContent   );
                }  // end for
            } // end method

            public void WriteStory(string FileName , string StoryContent)
            {
            
                string StoryFile = OutputFolder + CurrentBattle.FileName  ;
                File.WriteAllText(StoryFile , StoryContent); 

            } // end method


            public void ExtractData()
            {

            string Matchtype = battleToProcess["match_type"].ToString ()   ;
                                    string Leaderboard = battleToProcess["leaderboard"].ToString () ;


                                   switch (Matchtype)
                {
                    case "Tournament":
                        CurrentBattle.TypeBattle = TypeTourniment(Leaderboard, Matchtype);
                        break;
                case "Ranked":
                    CurrentBattle.TypeBattle = TypeRanked(Leaderboard);
                    break;

                default:
                    CurrentBattle.TypeBattle = Matchtype;
                    break;
            } // end switch


            CurrentBattle.Winner = battleToProcess["winner"].ToString();
             
            CurrentBattle.id = battleToProcess["battle_queue_id_1"].ToString();
            CurrentBattle.DateBattle  = battleToProcess["created_date"]!.GetValue<DateTime>().ToLocalTime();

            CurrentBattle.Player1 = Player;
            if (CurrentBattle.Winner != CurrentBattle.Player1)
                CurrentBattle.Player2 = CurrentBattle.Winner;
            ExtractDetail( );
//             keep the construction of the filename last in the method
            CurrentBattle.FileName = Player + " " + CurrentBattle.TypeBattle + " " + CurrentBattle.DateBattle.ToString("yyyy-MM-dd HH-mm-ss ")
                + CurrentBattle.id +   ".story.txt"  ;
    } //  end method

        public void TellStory()
        {
            if (battleDetailToProcess == null) return;
            if (CurrentBattle.TypeResult == MatchSurrender) return ;
            JsonArray? rounds = battleDetailToProcess["rounds"]?.AsArray();
            if (rounds == null) return;

            foreach (JsonNode? round in rounds)
            {
                if (round == null) continue;

                int roundNum = round["num"]?.GetValue<int>() ?? 0;
                CurrentBattle.AddStory($"\n--- Round {roundNum} ---");

                JsonArray? actions = round["actions"]?.AsArray();
                if (actions == null) continue;

                string lastDamageSource = "Unknown";

                foreach (JsonNode? action in actions)
                {
                    if (action == null) continue;

                    string type = action["type"]?.ToString() ?? "";
                    string rawInitiator = action["initiator"]?.ToString() ?? "";
                    string rawTarget = action["target"]?.ToString() ?? "";

                    string initiatorCard = GetNameCard(rawInitiator);
                    string InitiatorPlayer = GetPlayerFromUid(rawInitiator);
                    string initiator = string.IsNullOrWhiteSpace(rawInitiator) ? "" : $"{InitiatorPlayer}'s {initiatorCard}";

                    string targetCard = GetNameCard(rawTarget);
                    string TargetPlayer = GetPlayerFromUid(rawTarget);
                    string Target = string.IsNullOrWhiteSpace(rawTarget) ? "" : $"{TargetPlayer}'s {targetCard}";

                    UpdatePlayer2(InitiatorPlayer);
                    UpdatePlayer2(TargetPlayer);

                    int amount = action["damage"]?.GetValue<int>() ?? 0;

                    switch (type.ToLowerInvariant())
                    {
                        case "death":
                            string rawKiller = action["killedBy"]?.ToString() ?? "";
                            string killerName = !string.IsNullOrWhiteSpace(rawKiller)
                                ? GetNameCard(rawKiller)
                                : lastDamageSource;
                            CurrentBattle.Death(Target, killerName);
                            break;

                        case string t when t.Contains("attack"):
                            string result = action["result"]?.ToString() ?? "";
                            lastDamageSource = initiatorCard;
                            CurrentBattle.AddStory($"{initiator} performs a {type} on {Target} ({result}) for {amount} damage.");
                            break;

                        case "trample":
                            string trampleResult = action["result"]?.ToString() ?? "hit";
                            lastDamageSource = initiatorCard;
                            CurrentBattle.AddStory($"{initiator} tramples {Target} ({trampleResult}) for {amount} damage.");
                            break;

                        case "blast":
                            lastDamageSource = initiatorCard;
                            CurrentBattle.AddStory($"{initiator} deals {amount} blast damage to {Target}.");
                            break;

                        case "cripple":
                            lastDamageSource = "cripple";
                            CurrentBattle.AddStory($"{Target} is crippled and loses {amount} max health.");
                            break;

                        case "thorns":
                        case "backfire":
                        case "reflect":
                        case "return fire":
                        case "magic reflect":
                            lastDamageSource = type;
                            CurrentBattle.AddStory(amount > 0
                                ? $"{initiator} triggers {type} on {Target} for {amount} damage."
                                : $"{initiator} triggers {type} on {Target} (0 damage).");
                            break;

                        case "redemption":
                            lastDamageSource = "redemption";
                            CurrentBattle.AddStory(amount > 0
                                ? $"{Target} takes {amount} damage from redemption."
                                : $"{Target} is unaffected by redemption.");
                            break;

                        case "shatter":
                            CurrentBattle.AddStory($"{Target}'s armor is shattered ({amount} armor destroyed).");
                            break;

                        case "dispel":
                            CurrentBattle.AddStory($"{initiator} dispels positive effects from {Target}.");
                            break;

                        case "repair":
                            CurrentBattle.AddStory($"{initiator} repairs {amount} armor on {Target}.");
                            break;

                        case "heal":
                        case "corrupted_heal":
                            string healName = type.Replace("_", " ");
                            CurrentBattle.AddStory($"{initiator} uses {healName} on {Target} for {amount} health.");
                            break;

                        case "cleanse":
                            CurrentBattle.AddStory($"{initiator} cleanses all negative effects from {Target}.");
                            break;

                        case "mimic":
                            string mimickedAbility = action["ability"]?.ToString() ?? "an ability";
                            CurrentBattle.AddStory($"{Target} mimics {mimickedAbility}.");
                            break;

                        case "martyr":
                            CurrentBattle.AddStory($"{Target} receives a Martyr stat boost!");
                            break;

                        case "brutal":
                            CurrentBattle.AddStory($"{Target} triggers Brutal!");
                            break;

                        case "scavenge":
                            CurrentBattle.AddStory($"{Target} scavenges and gains {amount} max health.");
                            break;

                        case "bloodlust":
                            CurrentBattle.AddStory($"{Target} is empowered by bloodlust!");
                            break;

                            case "impeded":
                        case "life leech":
                        case "halving":
                        case "poison":
                        case "earthquake":
                        case "noxious fumes":
                            if (action["group_state"] is JsonArray stateGroup && stateGroup.Count > 0)
                            {
                                foreach (JsonNode? item in stateGroup)
                                {
                                    string rawMonster = item?["monster"]?.ToString() ?? "";
                                    string monsterFull = $"{GetPlayerFromUid(rawMonster)}'s {GetNameCard(rawMonster)}";
                                    int dmg = item?["dmg"]?.GetValue<int>() ?? 0;

                                    if (type.Equals("halving", StringComparison.OrdinalIgnoreCase))
                                    {
                                        CurrentBattle.AddStory($"{initiator} applies halving to {monsterFull}.");
                                    }
                                    else
                                    {
                                        lastDamageSource = type;
                                        CurrentBattle.AddStory($"{monsterFull} takes {dmg} damage from {type}.");
                                    }
                                }
                            }
                            break;

                        case "buff":
                        case "remove_buff":
                            string effectName = action["details"]?["name"]?.ToString() ?? type;
                            string verb = type.Equals("buff", StringComparison.OrdinalIgnoreCase) ? "applies" : "removes";
                            string source = string.IsNullOrWhiteSpace(rawInitiator) ? "An effect" : initiator;

                            if (action["group_state"] is JsonArray buffGroup && buffGroup.Count > 0)
                            {
                                var affected = buffGroup
                                    .Select(m => m?["monster"]?.ToString() ?? "")
                                    .Where(uid => !string.IsNullOrWhiteSpace(uid))
                                    .Select(uid => $"{GetPlayerFromUid(uid)}'s {GetNameCard(uid)}");
                                CurrentBattle.AddStory($"{source} {verb} {effectName} on {string.Join(", ", affected)}.");
                            }
                            else if (!string.IsNullOrWhiteSpace(rawTarget))
                            {
                                CurrentBattle.AddStory($"{source} {verb} {effectName} on {Target}.");
                            }
                            else
                            {
                                CurrentBattle.AddStory($"{source} {verb} {effectName}.");
                            }
                            break;

                        case "resurrect":
                            CurrentBattle.AddStory($"{Target} is resurrected!");
                            break;

                        case "exhausted":
                            CurrentBattle.AddStory($"{Target} is exhausted and skips its turn.");
                            break; 
                        default:
                            if (action["group_state"] is JsonArray groupState && groupState.Count > 0)
                            {
                                foreach (JsonNode? item in groupState)
                                {
                                    string rawMonster = item?["monster"]?.ToString() ?? "";
                                    
string monsterName = $"{GetPlayerFromUid(rawMonster)}'s {GetNameCard(rawMonster)}";
                                    int dmg = item?["dmg"]?. GetValue<int>() ?? 0;
                                    if (dmg > 0)
                                        CurrentBattle.AddStory($"{monsterName} takes {dmg} damage from {type}.");
                                    else
                                        CurrentBattle.AddStory($"{monsterName} is affected by {type}.");
                                }
                            }
                            else if (!string.IsNullOrWhiteSpace(rawInitiator) && !string.IsNullOrWhiteSpace(rawTarget))
                            {
                                CurrentBattle.AddStory(amount > 0
                                ? $"{initiator} triggers {type} on {Target} for {amount} damage."
                                : $"{initiator} triggers {type} on {Target}.");
                            }
                            else if (!string.IsNullOrWhiteSpace(rawTarget))
                            {
                                CurrentBattle.AddStory(amount > 0
                                ? $"{Target} takes {amount} damage from {type}."
                                : $"{Target} is affected by {type}.");
                            }
                            else
                            {
                                CurrentBattle.AddStory($"Event triggered: {type}.");
                            }
                            Logging($"Unprocessable action '{type}' in battle: {CurrentBattle.id}");
                            break;
                    }
                }
            }
        }

        private void Logging(string Message)
        {
            LogBM = LogBM + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + Message + "\n";
        } //  end method


        private void InitStory()
        {
            CurrentBattle.StoryContent = ""; 
        }



        public  void HeaderStory()
        {
            CurrentBattle.AddStory("This is the story of the battle between " + CurrentBattle.Player1 + " and " + CurrentBattle.Player2 + ".");
            CurrentBattle.AddStory("The battle was faught on "
                + CurrentBattle.DateBattle.ToString("yyyy-MM-dd 'at' HH:mm:ss")  
                + ".");
            CurrentBattle.AddStory(CurrentBattle.Winner  + " won the battle." );

            if (CurrentBattle.TypeResult == MatchSurrender)
                CurrentBattle.AddStory(CurrentBattle.Looser + " has surrended to " + CurrentBattle.Winner  ); 

    }// end method
    
    public string TypeRanked(string  Leaderboard)
        {
            switch (Leaderboard)
            {
                case "0":
                    return  "Frontier";
                    break;

                case "1":
                    return  "Modern";
                    break;
                case "2":
                    return  "Survival";
                    break;
                case "3":
                    return  "Wild";
                    break;

                case "4":
                    return  "Wild";
                    break;

                default:
                    return  "Unknown " + Leaderboard ;
                    break;


            } // end switch

        } // end method

        public string TypeTourniment(string Leaderboard, string theTourniment)
        {

            if (Leaderboard == "3")
            {
                return "Guild Browl";
            }
            else
            {
                return theTourniment + " " + Leaderboard;
            }
        }  // end method
         
        private void FooterStory()
        {
            CurrentBattle.AddStory("To replay the battle use this url : "
                + SPLUIbase + CurrentBattle.id + ".");


            CurrentBattle.AddStory(
  "\n json of the details of the battle \n " + battleDetailToProcess.ToString());
          //  AddStory(
 // "\n json of the battle \n " + battleToProcess.ToString());
        }  // end method

        private void PostProcessStory()
        {
            CurrentBattle.DebugStory("p1,p2,w l" + CurrentBattle.Player1 
                + CurrentBattle.Player2 + CurrentBattle.Winner + CurrentBattle.Looser     ); 
            if (CurrentBattle.Player2 == Battle.TagPlayer2)
                CurrentBattle.Player2  = "Unknown entity";
            CurrentBattle.UpdateStory(Battle.TagPlayer2, CurrentBattle.Player2);
        }

        private void ExtractDetail()
        {
            CurrentBattle.DebugStory("before extract data p1:" 
                + CurrentBattle.Player1  + "P2:"  + CurrentBattle.Player2 
                + "w:" + CurrentBattle.Winner  + "l:" + CurrentBattle.Looser   );  
            // extract battle detail to battleDetailToProcess
            string detailString = battleToProcess["details"].ToString();

            if (string.IsNullOrEmpty(detailString))
            {
                throw new Exception("s04 there is no details for the battle");
                         }
            
                battleDetailToProcess = JsonNode.Parse(detailString);
            CurrentBattle.Looser = battleDetailToProcess["loser"]?.ToString() ?? "";
            CurrentBattle.TypeResult = battleDetailToProcess["type"]?.ToString() ?? "";
            if ((CurrentBattle.Looser != "") && (CurrentBattle.Looser != CurrentBattle.Player1))
            {
                CurrentBattle.DebugStory("in if" + CurrentBattle.Player2  ); 
            CurrentBattle.Player2 = CurrentBattle.Looser;
                CurrentBattle.DebugStory("fin if " + CurrentBattle.Player2  ); 
            }
            else
            {
                CurrentBattle.DebugStory("in else " + CurrentBattle.Player2  ); 
            CurrentBattle.Player2 = Battle.TagPlayer2;
            }
            CurrentBattle.DebugStory("there:end of extract data " + CurrentBattle.Player2    ); 

        } // end method


        public async Task LoadCardDetailsAsync()
        {
            if (_cardNamesCache != null) return; // Déjà chargé

            try
            {
                string url = $"{SplinterlandsApiBase}/cards/get_details";
                string jsonResponse = await _httpClient.GetStringAsync(url);

                JsonArray? cardsArray = JsonNode.Parse(jsonResponse)?.AsArray();
                _cardNamesCache = new Dictionary<int, string>();

                if (cardsArray != null)
                {
                    foreach (JsonNode? card in cardsArray)
                    {
                        if (card == null) continue;

                        int id = card["id"]?.GetValue<int>() ?? -1;
                        string name = card["name"]?.ToString() ?? "Unknown Card";

                        if (id != -1 && !_cardNamesCache.ContainsKey(id))
                        {
                            _cardNamesCache.Add(id, name);
                        }
                    }
                }
                Logging($"Card details loaded: {_cardNamesCache.Count} cards cached.");
            }
            catch (Exception ex)
            {
                Logging($"Error loading card details: {ex.Message}");
                _cardNamesCache = new Dictionary<int, string>(); // Évite de relancer en boucle en cas d'échec
            }
        }

        public string GetNameCard(string cardUid)
        {
            if (string.IsNullOrWhiteSpace(cardUid)) return "Unknown";

            // Charge automatiquement le dictionnaire au premier appel s'il n'est pas encore en mémoire
            if (_cardNamesCache == null)
            {
                LoadCardDetailsAsync().GetAwaiter().GetResult();
            }

            // Format de l'UID dans le JSON : "C15-856-MWL00IO9R4-blindmage" ou "starter-832-8LCCx-..."
            // Le 2ème élément (index 1) est toujours le card_detail_id
            string[] parts = cardUid.Split('-');
            if (parts.Length >= 2 && int.TryParse(parts[1], out int cardDetailId))
            {
                if (_cardNamesCache != null && _cardNamesCache.TryGetValue(cardDetailId, out string? cardName))
                {
                    return cardName;
                }
            }

            // Si non trouvé, on retourne l'UID d'origine par sécurité
            return cardUid;
        }
        public static string GetPlayerFromUid(string cardUid)
        {
            if (string.IsNullOrWhiteSpace(cardUid))
                return string.Empty;

          //  int lastHyphenIndex = cardUid.LastIndexOf('-');

                       if (20 < cardUid.Length - 1)
            {
                string Result =  cardUid.Substring(18);
                if (Result.Substring(0, 1) == "-") Result = Result.Substring(1);
                return Result;
            }

            return string.Empty;
        }
        private void UpdatePlayer2(string Player)
        {
            if ((CurrentBattle.Player2  == Battle.TagPlayer2) && (CurrentBattle.Player1 != Player))

            {
                CurrentBattle.Player2  = Player;  
             
            }
        }
        public void TellTeams()
        {
            if (battleDetailToProcess == null) return;
            if (CurrentBattle.TypeResult == MatchSurrender) return; 
            CurrentBattle.AddStory("\n=== Teams Lineup ===");
            FormatTeamLineup(battleDetailToProcess["team1"]);
            FormatTeamLineup(battleDetailToProcess["team2"]);
        }

        private void FormatTeamLineup(JsonNode? teamNode)
        {
            if (teamNode == null) return;

            // Extract player general info
            string playerName = teamNode["player"]?.ToString() ?? "Unknown Player";
            int rating = teamNode["rating"]?.GetValue<int>() ?? 0;
            string splinterColor = teamNode["color"]?.ToString() ?? "Unknown";

            CurrentBattle.AddStory($"\nPlayer: {playerName} (Rating: {rating}, Splinter: {splinterColor})");

            // Extract Summoner details
            JsonNode? summoner = teamNode["summoner"];
            if (summoner != null)
            {
                string summonerUid = summoner["uid"]?.ToString() ?? "";
                string summonerName = GetNameCard(summonerUid);
                int level = summoner["level"]?.GetValue<int>() ?? 1;
                string foilType = GetFoilLabel(summoner["foil"]?.GetValue<int>() ?? 0);

                // Extract Summoner modifiers (stats & abilities)
                List<string> modifiers = new List<string>();
                if (summoner["state"]?["stats"] is JsonArray sumStats && sumStats.Count >= 6)
                {
                    int melee = sumStats[0]?.GetValue<int>() ?? 0;
                    int ranged = sumStats[1]?.GetValue<int>() ?? 0;
                    int magic = sumStats[2]?.GetValue<int>() ?? 0;
                    int armor = sumStats[3]?.GetValue<int>() ?? 0;
                    int health = sumStats[4]?.GetValue<int>() ?? 0;
                    int speed = sumStats[5]?.GetValue<int>() ?? 0;

                    if (melee != 0) modifiers.Add($"{(melee > 0 ? "+" : "")}{melee} Melee");
                    if (ranged != 0) modifiers.Add($"{(ranged > 0 ? "+" : "")}{ranged} Ranged");
                    if (magic != 0) modifiers.Add($"{(magic > 0 ? "+" : "")}{magic} Magic");
                    if (armor != 0) modifiers.Add($"{(armor > 0 ? "+" : "")}{armor} Armor");
                    if (health != 0) modifiers.Add($"{(health > 0 ? "+" : "")}{health} Health");
                    if (speed != 0) modifiers.Add($"{(speed > 0 ? "+" : "")}{speed} Speed");
                }

                if (summoner["state"]?["abilities"] is JsonArray sumAbilities)
                {
                    foreach (JsonNode? ab in sumAbilities)
                    {
                        if (ab != null) modifiers.Add(ab.ToString());
                    }
                }

                string modText = modifiers.Count > 0 ? $" | Modifiers: {string.Join(", ", modifiers)}" : "";
                CurrentBattle.AddStory($"  Summoner: {summonerName} [Lvl {level}{foilType}]{modText}");
            }

            // Extract Monsters lineup
            JsonArray? monsters = teamNode["monsters"]?.AsArray();
            if (monsters != null && monsters.Count > 0)
            {
                CurrentBattle.AddStory("  Monsters:");
                for (int i = 0; i < monsters.Count; i++)
                {
                    JsonNode? monster = monsters[i];
                    if (monster == null) continue;

                    string uid = monster["uid"]?.ToString() ?? "";
                    string cardName = GetNameCard(uid);
                    int level = monster["level"]?.GetValue<int>() ?? 1;
                    string foilType = GetFoilLabel(monster["foil"]?.GetValue<int>() ?? 0);

                    // Parse stats array: [melee, ranged, magic, armor, health, speed, mana]
                    string statsText = "";
                    if (monster["state"]?["stats"] is JsonArray stats && stats.Count >= 7)
                    {
                        int melee = stats[0]?.GetValue<int>() ?? 0;
                        int ranged = stats[1]?.GetValue<int>() ?? 0;
                        int magic = stats[2]?.GetValue<int>() ?? 0;
                        int armor = stats[3]?.GetValue<int>() ?? 0;
                        int health = stats[4]?.GetValue<int>() ?? 0;
                        int speed = stats[5]?.GetValue<int>() ?? 0;
                        int mana = stats[6]?.GetValue<int>() ?? 0;

                        List<string> attacks = new List<string>();
                        if (melee > 0) attacks.Add($"Melee: {melee}");
                        if (ranged > 0) attacks.Add($"Ranged: {ranged}");
                        if (magic > 0) attacks.Add($"Magic: {magic}");
                        string attackDisplay = attacks.Count > 0 ? string.Join(", ", attacks) : "No Attack";

                        statsText = $"Mana: {mana}, {attackDisplay}, Armor: {armor}, Health: {health}, Speed: {speed}";
                    }

                    // Extract monster abilities
                    List<string> abilities = new List<string>();
                    if (monster["abilities"] is JsonArray abilityArray)
                    {
                        foreach (JsonNode? ability in abilityArray)
                        {
                            if (ability != null) abilities.Add(ability.ToString());
                        }
                    }
                    string abilitiesText = abilities.Count > 0 ? string.Join(", ", abilities) : "None";

                    CurrentBattle.AddStory($"    {i + 1}. {cardName} [Lvl {level}{foilType}] - {statsText} | Abilities: {abilitiesText}");
                }
            }
        }

        private string GetFoilLabel(int foil)
        {
            // Convert Splinterlands foil integer into a readable label
            return foil switch
            {
                1 => ", Gold Foil",
                2 => ", Arcane Foil",
                _ => ""
            };
        }



    }    // end class
}  // end namespace
