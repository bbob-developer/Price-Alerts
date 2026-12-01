using System.Net;
using DotNetEnv;
using System.Text.Json;
using System;
using Microsoft.Extensions.FileSystemGlobbing.Internal;
using Microsoft.Extensions.Configuration;
using System.Runtime.InteropServices;

//TODO
//Implemet checking anything the user can edit for special characters to not break https requests. (API keys, stock symbols etc)



//Setup for http requests
HttpClient client = new HttpClient();

//Find the path for the .env
var envPath = Path.Combine(AppContext.BaseDirectory, ".env");
//Loads .env only if it exists
if (File.Exists(envPath))
{
    Env.Load(envPath);
} else
{
    //Creates .env if it doesn't exist
    File.Create(envPath);
    Console.WriteLine("No .env file existed, automatically created one.");
    //Although it is loading a empty file it helps with error handling later on.
    Env.Load(envPath);
}


//Load local Finnhub API key
//stings? allows varible to be null if necessary
string? FINNHUB_API_KEY = Environment.GetEnvironmentVariable("FINNHUB_API_KEY");

//Check if local Finnhub API key exists
if (String.IsNullOrWhiteSpace(FINNHUB_API_KEY))
{
    Console.WriteLine("No API key for Finnhub was found.");
    await FinnhubKeyInstallHelp();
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
            await FinnhubKeyInstallHelp();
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
    await GetStockPrice("AAPL");
    Console.WriteLine("Finnhub authentication passed.");

}



async Task FinnhubKeyInstallHelp()
{
    Console.WriteLine("To get your free Finnhub API key:");
    Console.WriteLine("1. Navigate to https://finnhub.io/register");
    Console.WriteLine("2. Enter a Name, Email and Password");
    Console.WriteLine("3. Press sign up");
    Console.WriteLine("4. Copy your API key");
    Console.WriteLine("5. Paste the API key below");

    //POTENTIALLY UNSAFE, API KEY MAY BE INCLUDED IN LOGS
    FINNHUB_API_KEY = Console.ReadLine();
    //if empty prompt user on how to exit the program and give them a chance to retry
    while (String.IsNullOrWhiteSpace(FINNHUB_API_KEY))
    {
        Console.WriteLine("No API key was entered. Press CTRL + C to exit or enter your API key below.");
        FINNHUB_API_KEY = Console.ReadLine();
    }

    //Verify API key
    await ValidateFinnhubKey();
    //TODO FIX
    //POSSIBLE ERROR, ValidateFinnhubKey can call current method

    //Save key to .env
    SaveToEnv("FINNHUB_API_KEY",FINNHUB_API_KEY);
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

void SaveToEnv(string identifier, string data)
{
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