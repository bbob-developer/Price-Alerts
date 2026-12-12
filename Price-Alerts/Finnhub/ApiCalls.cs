using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.VisualBasic;
using SQLitePCL;
using PriceAlerts.Models;
using System.ComponentModel;

//Anything that directly interacts with the FinnHub API

//TODO add better error handling for HttpRequestException
//TODO add more error handling for methods
namespace FinnhubAPI
{
    internal class MarketStatusResponse
    {
        [JsonPropertyName("holiday")] public string Holiday {get; set;} = "";
        [JsonPropertyName("isOpen")] public bool Open {get; set;}
        [JsonPropertyName("session")] public string Session {get; set;} = "";
        [JsonPropertyName("t")] public long Time {get; set;}
    }
       
    internal class QuoteResponse
    {
        [JsonPropertyName("c")] public decimal Price {get; set;}
        [JsonPropertyName("t")] public long Time {get; set;}
    }
    internal class ProfileResponse
    {
        [JsonPropertyName("ticker")] public string Ticker {get; set;} = "";
        [JsonPropertyName("name")] public string CommonName {get; set;} = "";
        [JsonPropertyName("country")] public string Country {get; set;} = "";
        [JsonPropertyName("currency")] public string Currency {get; set;} = "";
        [JsonPropertyName("ipo")] public string Ipo {get; set;} = "";
        [JsonPropertyName("logo")] public string CachedLogoUrl {get; set;} = "";
        [JsonPropertyName("finnhubIndustry")] public string Industry {get; set;} = "";
        [JsonPropertyName("phone")] public string Phone {get; set;} = "";
        [JsonPropertyName("weburl")] public string Website {get; set;} = "";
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


    public static class ApiCalls 
    {
        //Setup for http requests
        //static to fit everything else, and it never needs to change so readonly.
        static readonly HttpClient client = new HttpClient();

        public static SymbolSearch[] SearchStocks (string searchTerm, string FinnhubApiKey)
        {
            var rawResponse = RawApiCall("search","",FinnhubApiKey,$"q={Uri.EscapeDataString(searchTerm)}");
            //convert raw response to readable dictionary
            var response = JsonSerializer.Deserialize<SearchResponse>(rawResponse) ?? new SearchResponse();

            //format dicionary for easier reader
            var results = new SymbolSearch[response.Result.Count];

            for (int i = 0; i < response.Result.Count; i++)
            {
                results[i] = new SymbolSearch(response.Result[i].Symbol, response.Result[i].Name);
            }

            return results;
        }

        public static Quote GetQuote(string symbol, string FinnhubApiKey)
        {
            var ErrorQuote = new Quote("ERROR", -1, -1);
            //Remove potential whitespace from symbol
            symbol = symbol.Trim();
            symbol = symbol.ToUpper();

            if (string.IsNullOrEmpty(symbol))
            {
                return ErrorQuote;
            }

            var rawResponse = RawApiCall("quote",symbol, FinnhubApiKey);
            //Checks if an error was passed from the request
            if (rawResponse == "-1")
            {
                Utils.Helper.Error("Finnhub authentication failed. Try resetting your API key.");
                //pass it on
                return ErrorQuote;
            }
            
            //convert raw response to readable dictionary
            var response = JsonSerializer.Deserialize<QuoteResponse>(rawResponse) ?? new QuoteResponse();
            
            if (response == new QuoteResponse())
            {
                Utils.Helper.Error($"Data error while fetching the price of {symbol}");
                return ErrorQuote;
            }

            if (response.Price == 0)
            {
                Utils.Helper.Error($"The price of {symbol} returned as 0, most likely {symbol} is not a valid stock ticker.");
                return ErrorQuote;
            }

            //format for easier reader
            var quote = new Quote(symbol, response.Price, response.Time);
            return quote;
        }


        public static CompanyProfile GetCompanyProfile(string symbol, string FinnhubApiKey)
        {
            var ErrorProfile = new CompanyProfile("ERROR");

            //Remove potential whitespace from symbol
            symbol = symbol.Trim();
            symbol = symbol.ToUpper();

            var rawResponse = RawApiCall("stock/profile2",symbol, FinnhubApiKey);
            
            //convert raw response to readable dictionary
            var response = JsonSerializer.Deserialize<ProfileResponse>(rawResponse) ?? new ProfileResponse();
            
            if (response == new ProfileResponse())
            {
                Utils.Helper.Error($"Data error while fetching the price of {symbol}");
                return ErrorProfile;
            }
  
            //format for easier reader
            var profile = new CompanyProfile(response.Ticker, response.CommonName, response.Country, response.Currency, response.Ipo, response.CachedLogoUrl, response.Industry, response.Phone, response.Website, response.OutstandingShares, response.MarketCap);
            return profile;
        }

        public static bool GetMarketStatus(string FinnhubApiKey, string market = "US")
        {
            var rawResponse = RawApiCall("stock/market-status","",FinnhubApiKey,$"exchange={Uri.EscapeDataString(market)}");
            //convert raw response to readable dictionary
            var response = JsonSerializer.Deserialize<MarketStatusResponse>(rawResponse) ?? new MarketStatusResponse();


            //TODO return more data than just if it's open
            return response.Open;
        }


        public static string RawApiCall(string call, string symbol, string FinnhubApiKey, string additionalArgument = "")
        {
            string response = "";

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
            var URL = $"https://finnhub.io/api/v1/{call}?symbol={Uri.EscapeDataString(symbol)}&token={Uri.EscapeDataString(FinnhubApiKey)}{additionalArgument}";

            try
            {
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