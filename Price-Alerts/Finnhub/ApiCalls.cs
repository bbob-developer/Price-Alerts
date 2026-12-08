using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.VisualBasic;
using SQLitePCL;

//Anything that directly interacts with the FinnHub API
//Also currently includes some helper methods(GetStockPrice), plan on moving them away so it's just raw, but might intergrate json deserialize in raw

//TODO add better error handling for HttpRequestException
//TODO Move to pulic record templates for each query type
//TODO Add helper for company profile

namespace FinnhubAPI
{
    internal class QuoteResponse
    {
        [JsonPropertyName("c")] public decimal Price {get; set;}
        [JsonPropertyName("t")] public long Time {get; set;}
    }
    internal class SearchResponse
    {
        [JsonPropertyName("result")] public List<IndividualSearchResult> Result {get; set;} = new();
    }
    internal class IndividualSearchResult
    {
        [JsonPropertyName("description")] public string Name {get; set;} = "";
        [JsonPropertyName("symbol")] public string Symbol {get; set;} = "";
    }


    public static class apiCalls 
    {
        //Setup for http requests
        //static to fit everything else, and it never needs to change so readonly.
        static readonly HttpClient client = new HttpClient();

        public static decimal GetStockPrice(string symbol, string FINNHUB_API_KEY)
        {
            string rawResponse = "";
            rawResponse = RawApiCall("quote",symbol,FINNHUB_API_KEY);
            if (string.IsNullOrWhiteSpace(rawResponse))
            {
                Utils.Helper.Error($"No response was recived when quoting {symbol}.");
                //-2 for this error i guess
                return -2;
            } else if (rawResponse == "-1")
            {
                Utils.Helper.Error("Finnhub authentication failed. Try resetting your API key.");
                //pass it on
                return -1;
            }

            //Convert the raw JSON to a varible c# can understand
            var response = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(rawResponse);

            //Declare price as to not fail if converting it doesn't work
            //Decimal is better in this context over float
            decimal price = 0;
            
            try
            {
                price = response["c"].GetDecimal();
            } catch (Exception)
            {
                //TODO add better error handling, one peice of miss formated data could be a one off error.
                Utils.Helper.FatalError($"Failed to pharse data from Finnhub API. Check that you are running the lastest version.");
            }
            
            //Check that price isn't 0
            if (price == 0)
            {
                //TODO add more error handling than just say there is an error.
                Utils.Helper.Error($"The price of {symbol} returned as 0, either {symbol} is not a valid stock or there is an error with the Finnhub API.");
            }

            return price;
        }

        public static Dictionary<string, string> SearchStocks(string searchTerm, string FINNHUB_API_KEY)
        {
            var rawResponse = RawApiCall("search","",FINNHUB_API_KEY,$"q={Uri.EscapeDataString(searchTerm)}");
            //convert raw response to readable dictionary
            var response = JsonSerializer.Deserialize<SearchResponse>(rawResponse);

            //format dicionary for easier reader
            var results = new Dictionary<string, object>();


            //TODO Move to pulic record templates for each query type
            return new Dictionary<string, string>();
        }

        public static Dictionary<string, object> GetQuote(string symbol, string FINNHUB_API_KEY)
        {
            var rawResponse = RawApiCall("quote",symbol, FINNHUB_API_KEY);
            //convert raw response to readable dictionary
            var response = JsonSerializer.Deserialize<QuoteResponse>(rawResponse);
                
            //format dicionary for easier reader
            //TODO Move to pulic record templates for each query type
            var quote = new Dictionary<string, object>
            {
                ["ticker"] = symbol,
                ["price"] = response.Price,
                ["time"] = response.Time
            };
            return quote;
        }

        public static string RawApiCall(string call, string symbol, string FINNHUB_API_KEY, string additionalArgument = "")
        {
            string response = "";
            try
            {
                //Remove potential whitespace from symbol
                symbol = symbol.Trim();
                symbol = symbol.ToUpper();
                //Uri.EscapeDataString replaces symbols with correct URL formating. eg ? becomes %3F
                if (!String.IsNullOrWhiteSpace(additionalArgument))
                {
                    additionalArgument = $"&{additionalArgument}";
                } else
                {
                    additionalArgument = "";
                }
                var URL = $"https://finnhub.io/api/v1/{call}?symbol={Uri.EscapeDataString(symbol)}&token={Uri.EscapeDataString(FINNHUB_API_KEY)}{additionalArgument}";
                //Get the API data
                response = client.GetStringAsync(URL).GetAwaiter().GetResult();
                //GetAwaiter().GetResults() blocks the http calling thread, worth researching if doing many calls becomes an issue in the future.
            }
            //If error code is returned
            catch (HttpRequestException e)
            {
                //Failed authentication errors
                if(e.StatusCode == HttpStatusCode.Unauthorized || e.StatusCode == HttpStatusCode.Forbidden)
                {
                    //using -1 as error code
                    return "-1";
                }
                else
                {
                    Utils.Helper.FatalError($"An unusual error was recived while pinging Finnhub. Request error: {e.Message}");
                }
            } catch (Exception)
            {
                //TODO add error handling for other errors
            }
            return response;
        }
        
        
    }
}