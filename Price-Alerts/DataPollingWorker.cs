using FinnhubAPI;
using PriceAlerts.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;

public class DataPollingWorker : BackgroundService
{
    int refreshTime = 60;
    bool onlyRefreshWhenMarketOpen = true;
    int timeBetweenMarketChecks = 10;
    bool batchSQLiteWrites = true;
    int timeBetweenSQLiteBatches = 60;


    List<Quote> QuotesToSave = [];
    bool StockMarketOpen;
    private readonly string FinnhubApiKey;



    public DataPollingWorker(string finnhubApiKey)
    {
       FinnhubApiKey = finnhubApiKey;
    }

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        if (onlyRefreshWhenMarketOpen)
        {
            _ = CheckMarketStatus(cancellationToken, FinnhubApiKey);
        } else
        {
            StockMarketOpen = true;
        }

        if (batchSQLiteWrites)
        {
            _ = BatchSQLiteWrites(cancellationToken);
        }

        _ = ApiRequests(cancellationToken, FinnhubApiKey);
    }


    async Task ApiRequests(CancellationToken cancellationToken, string FinnhubApiKey)
    {
        //TODO actually load company settings
        var companySettings = new List<CompanySettings>();

        //Api calls are split equally apart in the refresh time
        float timeBetweenApiCalls = refreshTime / companySettings.Count;
        int currentPostion = 0;
        Quote currentQuote;

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(timeBetweenApiCalls));
        try
        {
            //Do while runs it at the start instead of waiting for the first time
            do
            {
                if (!(StockMarketOpen == false && onlyRefreshWhenMarketOpen))
                {
                    currentPostion++;
                    if (currentPostion > companySettings.Count)
                    {
                        currentPostion = 0;
                    } 
                    Console.WriteLine($"Checking quote for {companySettings[currentPostion].Ticker}");
                    if (batchSQLiteWrites)
                    {
                        currentQuote = ApiCalls.GetQuote(companySettings[currentPostion].Ticker,FinnhubApiKey);
                        QuotesToSave.Add(currentQuote);
                    } else
                    {
                        Utils.API.SaveCurrentQuote(companySettings[currentPostion].Ticker,FinnhubApiKey);
                    }
                } else
                {
                    //Skip stock check since market is closed
                }
            } while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (OperationCanceledException)
        {
            // Handle graceful shutdown when cancellationToken is triggered
        }
    }

    async Task CheckMarketStatus(CancellationToken cancellationToken, string FinnhubApiKey)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(timeBetweenMarketChecks));
        try
        {
            do
            {
                StockMarketOpen = ApiCalls.GetMarketStatus(FinnhubApiKey);
                Console.WriteLine($"Market Open: {StockMarketOpen}");
            } while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (OperationCanceledException)
        {
            // Handle graceful shutdown when cancellationToken is triggered
        }
    }

    async Task BatchSQLiteWrites(CancellationToken cancellationToken)
    {
        var dbWrite = new SQLite.Write();
        
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(timeBetweenSQLiteBatches));
        try
        {
            do
            {
                //Get a local copy of quotes then reset quotes so other methods can use
                var quotes = QuotesToSave;
                QuotesToSave = [];

                dbWrite.MultiWriteHistoricData(quotes);
                Console.WriteLine($"Saved {quotes.Count} quotes to database");
            } while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (OperationCanceledException)
        {
            // Handle graceful shutdown when cancellationToken is triggered
        }
    }
}