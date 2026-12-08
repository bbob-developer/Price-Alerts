

//Anything that doesn't fit anywhere neatly
using System.Dynamic;
using System.Net;
using System.Runtime.CompilerServices;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using FinnhubAPI;
using PriceAlerts.Models;
using Superpower.Parsers;

namespace Utils
{

    public static class Helper {
        public static void SaveToEnv(string identifier, string data)
        {
            //Find the path for the .env
            var envPath = Path.Combine(AppContext.BaseDirectory, ".env");

            var ENV_LINES = new List<string>();

            //Check if .env exists before attempting to load
            if (File.Exists(envPath))
            {
                //Load all lines from .env
                var existingLines = File.ReadAllLines(envPath);

                foreach (var line in existingLines)
                {
                    //Trimming
                    var trimmedLine = line.TrimStart();
                    var isTargetKey = trimmedLine.StartsWith($"{identifier}=", StringComparison.Ordinal);

                    //Adds every line back except the requested line
                    if (!isTargetKey)
                    {
                        ENV_LINES.Add(line);
                    }
                }
            }

            //Adds the requested line
            ENV_LINES.Add($"{identifier}={data}");

            //Writes to the file
            File.WriteAllLines(envPath, ENV_LINES);
        }




        public static void FatalError(string description)
        {
            Console.WriteLine($"Fatal Error: {description}");
            Console.WriteLine($"If the error continues please report it at https://github.com/bbob-developer/Price-Alerts/issues.");
            Environment.Exit(1);
        }

        public static void Error(string description)
        {
            Console.WriteLine($"Error: {description}");
            Console.WriteLine($"If the error continues please report it at https://github.com/bbob-developer/Price-Alerts/issues.");
        }

        public static void Suggestion(string description)
        {
            Console.WriteLine($"Suggestion: {description}");
        }
    }

    public static class API
    {
        public static Quote SaveCurrentQuote(string symbol, string FINNHUB_API_KEY)
        {
            //access to writing commands
            var dbWrite = new SQLite.Write();
            //api call
            var quote = apiCalls.GetQuote(symbol, FINNHUB_API_KEY);

            //write
            dbWrite.HistoricData(quote);

            //Safely returns price as a decimal, checks if the object exists, if it is a decimal and that it's not negative
            //Not needed with quote record????
            /*if (quote.TryGetValue("price", out object? rawPrice) && rawPrice is decimal price && price > 0)
            {
                return price;
            }
            else
            {
                return -1;
            }*/
            return quote;
        }

        public static void SaveCompanyData(string symbol, string FINNHUB_API_KEY)
        {
            //access to writing commands
            var dbWrite = new SQLite.Write();
            //api call
            var rawResponse = apiCalls.RawApiCall("stock/profile2",symbol, FINNHUB_API_KEY);
            //convert raw response to readable dictionary
            var response = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(rawResponse);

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



        }
    }
}