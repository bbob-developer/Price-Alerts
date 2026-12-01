using System.Net;
using DotNetEnv;
using System.Text.Json;
using System;
using Microsoft.Extensions.FileSystemGlobbing.Internal;
using Microsoft.Extensions.Configuration;

//Setup for http requests
HttpClient client = new HttpClient();

//Allows the program to access .env
Env.TraversePath().Load();

//Load local Finnhub API key
//stings? allows varible to be null if necessary
string? FINNHUB_API_KEY = Environment.GetEnvironmentVariable("FINNHUB_API_KEY");

//Check if local Finnhub API key exists
if (String.IsNullOrWhiteSpace(FINNHUB_API_KEY))
{
    Console.WriteLine("No API key for Finnhub was found.");
    FinnhubKeyInstallHelp();
} else
{
    Console.WriteLine("Finnhub API key exists.");

    //Check if the Finnhub API key is valid
    await ValidateFinnhubKey();
}



async Task<float> GetStockPrice(string symbol)
{
    string rawResponse = "";

    try
    {
        //Get the API data
        rawResponse = await client.GetStringAsync($"https://finnhub.io/api/v1/quote?symbol={symbol}&token={FINNHUB_API_KEY}");
    }
    //If error code is returned
    catch (HttpRequestException e)
    {
        //Failed authentication errors
        if(e.StatusCode == HttpStatusCode.Unauthorized || e.StatusCode == HttpStatusCode.Forbidden)
        {
            Console.WriteLine("Finnhub authentication failed. Try resetting your API key.");
            FinnhubKeyInstallHelp();
            //using -1 as error code
            return -1;
        }
        else
        {
            FatalError($"An unusual error was recived while pinging Finnhub. Request error: {e.Message}");
        }
    }

    //Convert the raw JSON to a varible c# can understand
    var response = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(rawResponse);
    //Declare price as to not fail if converting it doesn't work
    float price = 0;
    
    try
    {
        price = (float)response["c"].GetDecimal();
    } catch (Exception)
    {
        FatalError($"Failed to pharse data from Finnhub API. Check that you are running the lastest version.");
    }
    
    //Check that price isn't 0
    if (price == 0)
    {
        Error($"The price of {symbol} returned as 0, either {symbol} is not a valid stock or there is an error with the Finnhub API.");
    }

    return price;
}

async Task ValidateFinnhubKey()
{
    //Check Apple stock to verify API key authenticity
    //TODO move to away from single request, should use normal stock check once implemented
    await GetStockPrice("AAPL");
    Console.WriteLine("Finnhub authentication passed.");

}



void FinnhubKeyInstallHelp()
{
    Console.WriteLine("To get your free Finnhub API key:");
    Console.WriteLine("1. Navigate to https://finnhub.io/register");
    Console.WriteLine("2. Enter a Name, Email and Password");
    Console.WriteLine("3. Press sign up");
    Console.WriteLine("4. Copy your API key");
    Console.WriteLine("5. Paste the API key below");
    FINNHUB_API_KEY = Console.ReadLine();
    //if empty prompt user on how to exit the program and give them a chance to retry
    while (String.IsNullOrWhiteSpace(FINNHUB_API_KEY))
    {
        Console.WriteLine("No API key was entered. Press CTRL + C to exit or enter your API key below.");
        FINNHUB_API_KEY = Console.ReadLine();
    }

   //Save key to .env
   //Recheck key

}


void FatalError(string description)
{
    Console.WriteLine($"Fatal Error: {description}");
    Console.WriteLine("If the error continues please report it at https://github.com/bbob-developer/Price-Alerts/issues.");
    Environment.Exit(1);
}

void Error(string description)
{
    Console.WriteLine($"Error: {description}");
    Console.WriteLine("If the error continues please report it at https://github.com/bbob-developer/Price-Alerts/issues.");
}