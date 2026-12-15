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
        
        private Dictionary<int, string>? _cardNamesCache = null;


        private const string  SPLUIbase = "https://splinterlands.com/battle/";
        public string OutputFolder = @"c:\devcenter\data\spl-tools-bm\";
        public string Player = "";
        private   Battle CurrentBattle = new Battle();
        public  string LogBM =   "";
        private  JsonNode? battleToProcess = null ;
        private  JsonNode? battleDetailToProcess = null;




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

                    // 5. Call the connection api for splinterlands
                    string url = $"{SplinterlandsApiBase}/players/v2/login?name={Uri.EscapeDataString(hiveAccount)}&ts={timestamp}&sig={signatureHex}";
                    HttpResponseMessage response = await _httpClient.GetAsync(url);
                    response.EnsureSuccessStatusCode();

                    string responseString = await response.Content.ReadAsStringAsync();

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
                    battleToProcess = battles[i];
                    if (battleToProcess == null) continue;
                    ExtractData(battleToProcess);
                
                if (CurrentBattle.TypeBattle == "Nothing-Wild") continue;
                
                HeaderStory();
                TellStory(battleToProcess);
                FooterStory();
                PostProcessStory();



                    WriteStory( CurrentBattle.FileName ,CurrentBattle.StoryContent   );
                }  // end for
            } // end method

            public void WriteStory(string FileName , string StoryContent)
            {
            
                string StoryFile = OutputFolder + CurrentBattle.FileName  ;
                File.WriteAllText(StoryFile , StoryContent); 

            } // end method


            public void ExtractData(JsonNode BattleNode)
            {

            string Matchtype = BattleNode["match_type"].ToString ()   ;
                                    string Leaderboard = BattleNode["leaderboard"].ToString () ;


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


            CurrentBattle.Winner = BattleNode["winner"].ToString();
            CurrentBattle.id = BattleNode["battle_queue_id_1"].ToString();
            CurrentBattle.DateBattle  = BattleNode["created_date"]!.GetValue<DateTime>().ToLocalTime();

            CurrentBattle.Player1 = Player ;
            CurrentBattle.Player2 = Battle.TagPlayer2 ;
            if (CurrentBattle.Winner != CurrentBattle.Player1)
                CurrentBattle.Player2 = CurrentBattle.Winner;
            ExtractDetail(BattleNode );
            // keep the construction of the filename last in the method
            CurrentBattle.FileName = Player + " " + CurrentBattle.TypeBattle + " " + CurrentBattle.DateBattle.ToString("yyyy-MM-dd HH-mm-ss ")
                + CurrentBattle.id +   ".story.txt"  ;
    } //  end method

        public void TellStory(JsonNode BattleNode)
        {
            if (battleDetailToProcess == null) return;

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
            if (CurrentBattle.Player2 == Battle.TagPlayer2)
                CurrentBattle.Player2  = "Unknown entity";
            CurrentBattle.UpdateStory(Battle.TagPlayer2, CurrentBattle.Player2);
        }

        private void ExtractDetail(JsonNode BattleNode)
        {
            // extract battle detail to battleDetailToProcess
            string detailString = BattleNode["details"].ToString();

            if (string.IsNullOrEmpty(detailString))
            {
                throw new Exception("s04 there is not details for the battle");
                         }
            else
            {
                battleDetailToProcess = JsonNode.Parse(detailString);
            }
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



    }    // end class
}  // end namespace
