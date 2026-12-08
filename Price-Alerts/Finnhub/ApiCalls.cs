using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.VisualBasic;
using SQLitePCL;
using PriceAlerts.Models;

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
    internal class ProfileResponse
    {
        [JsonPropertyName("ticker")] public string Ticker {get; set;}
        [JsonPropertyName("name")] public string CommonName {get; set;}
        [JsonPropertyName("country")] public string Country {get; set;}
        [JsonPropertyName("currency")] public string Currency {get; set;}
        [JsonPropertyName("ipo")] public string Ipo {get; set;}
        [JsonPropertyName("logo")] public string CachedLogoUrl {get; set;}
        [JsonPropertyName("finnhubIndustry")] public string Industry {get; set;}
        [JsonPropertyName("phone")] public string Phone {get; set;}
        [JsonPropertyName("weburl")] public string Website {get; set;}
        [JsonPropertyName("shareOutstanding")] public decimal OutstandingShares {get; set;}
        [JsonPropertyName("marketCapitalization")] public decimal MarketCap {get; set;}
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

        public static SymbolSearch[] SearchStocks (string searchTerm, string FINNHUB_API_KEY)
        {
            var rawResponse = RawApiCall("search","",FINNHUB_API_KEY,$"q={Uri.EscapeDataString(searchTerm)}");
            //convert raw response to readable dictionary
            var response = JsonSerializer.Deserialize<SearchResponse>(rawResponse);

            //format dicionary for easier reader
            var results = new SymbolSearch[response.Result.Count];

            for (int i = 0; i < response.Result.Count; i++)
            {
                results[i] = new SymbolSearch(response.Result[i].Symbol, response.Result[i].Name);
            }

            return results;
        }

        public static Quote GetQuote(string symbol, string FINNHUB_API_KEY)
        {
            //Remove potential whitespace from symbol
            symbol = symbol.Trim();
            symbol = symbol.ToUpper();

            var rawResponse = RawApiCall("quote",symbol, FINNHUB_API_KEY);
            //Checks if an error was passed from the request
            if (rawResponse == "-1")
            {
                Utils.Helper.Error("Finnhub authentication failed. Try resetting your API key.");
                //pass it on
                return new Quote("ERROR", -1, -1);
            }
            
            //convert raw response to readable dictionary
            var response = JsonSerializer.Deserialize<QuoteResponse>(rawResponse);
                

            if (response.Price == 0)
            {
                Utils.Helper.Error($"The price of {symbol} returned as 0, most likely {symbol} is not a valid stock ticker.");
                var stockSearch = SearchStocks(symbol, FINNHUB_API_KEY);
                Utils.Helper.Suggestion($"Did you mean {stockSearch[0].Symbol}: {stockSearch[0].CommonName}");
            }

            //format for easier reader
            var quote = new Quote(symbol, response.Price, response.Time);
            return quote;
        }


        public static CompanyProfile GetCompanyProfile(string symbol, string FINNHUB_API_KEY)
        {
            //Remove potential whitespace from symbol
            symbol = symbol.Trim();
            symbol = symbol.ToUpper();

            var rawResponse = apiCalls.RawApiCall("stock/profile2",symbol, FINNHUB_API_KEY);
            
            //convert raw response to readable dictionary
            var response = JsonSerializer.Deserialize<ProfileResponse>(rawResponse);
  
            //format for easier reader
            var profile = new CompanyProfile(response.Ticker, response.CommonName, response.Country, response.Currency, response.Ipo, response.CachedLogoUrl, response.Industry, response.Phone, response.Website, response.OutstandingShares, response.MarketCap);
            return profile;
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