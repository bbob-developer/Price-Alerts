using System.Collections.ObjectModel;
using System.Text.Json;
using FinnhubAPI;
using SQLitePCL;

//TODO
//Implemet checking anything the user can edit for special characters to not break https requests. (API keys, stock symbols etc)
//Don't allow FINNHUB_API_KEY to be null, always replace with string.Empty instead

namespace PriceAlerts
{
    class Program
    {
        static void Main(string[] args)
        {
        var dbHelper = new SQLite.Helper();
        var dbWrite = new SQLite.Write();
        var dbRead = new SQLite.Read();
        string FINNHUB_API_KEY = FinnhubAPI.keyManagement.Initialize();
        dbHelper.Initialize();
        dbHelper.SetupDatabase();

        string profile = apiCalls.RawCompanyProfile("aapl", FINNHUB_API_KEY);
        var response = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(profile);

        //TODO don't error out if something is missing
        var writeProfile = new Dictionary<string, object>
        {
            ["ticker"] = response["ticker"].GetString(),
            ["common_name"] = response["name"].GetString(),
            ["country"] = response["country"].GetString(),
            ["currency"] = response["currency"].GetString(),
            ["ipo"] = response["ipo"].GetString(),
            ["cached_logo_url"] = response["logo"].GetString(),
            ["industry"] = response["finnhubIndustry"].GetString(),
            ["phone"] = response["phone"].GetString(),
            ["website"] = response["weburl"].GetString(),
            ["outstanding_shares"] = response["shareOutstanding"].GetDecimal(),
            ["market_cap"] = response["marketCapitalization"].GetDecimal()
        };
        dbWrite.CompanyProfile(writeProfile);

        var companyProfile = dbRead.CompanyProfile("aapl");
        var historicData = dbRead.HistoricData("aapl");
        }
    }
}
















