using System.Text.Json.Serialization;
using System.Text.Json;
using PriceAlerts.Models;

namespace Utils
{
    public static class ConfigManagment
    {
        internal class RawConfig
        {
            [JsonPropertyName("refreshTime")] public int RefreshTime {get; set;} = 60;
            [JsonPropertyName("tryRefreshOnlyWhenMarketOpen")] public bool OnlyRefreshWhenMarketOpen {get; set;} = true;
            [JsonPropertyName("timeBetweenMarketStatusCheck")] public int TimeBetweenMarketCheck {get; set;} = 300;
            [JsonPropertyName("batchSQLiteWrites")] public bool BatchSQLiteWrites {get; set;} = true;
            [JsonPropertyName("timeBetweenWriteBatch")] public int TimeBetweenWriteBatch {get; set;} = 60;
            [JsonPropertyName("companySettings")] public List<RawCompanySettings> CompanySettings {get; set;} = [];
        }
        internal class RawCompanySettings
        {
            [JsonPropertyName("ticker")] public string Ticker {get; set;} = "";
            [JsonPropertyName("tracking")] public bool Tracking {get; set;} = false;
            [JsonPropertyName("trigger")] public string Trigger {get; set;} = "";
            [JsonPropertyName("triggerAmount")] public decimal TriggerAmount {get; set;} = 0;
        }


        public static Config LoadConfig()
        {

            string filePath = Path.Combine(AppContext.BaseDirectory, "config.json");

            using FileStream rawConfigData = File.OpenRead(filePath);
            
            //convert raw response to readable dictionary
            var rawConfig = JsonSerializer.Deserialize<RawConfig>(rawConfigData) ?? new RawConfig();


            var finalConfig = new Config(60,true,300,true,60,[]);
            return finalConfig;
        }

        public static void UpdateConfig()
        {
            
        }

        public static void UpdateCompanySettings()
        {
            
        }
    }
}