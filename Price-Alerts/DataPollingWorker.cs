using System.ComponentModel;
using System.Runtime.CompilerServices;
using FinnhubAPI;
using Microsoft.Data.Sqlite;
using Microsoft.VisualBasic;
using PriceAlerts.Models;

public class DataPollingWorker : BackgroundWorker
{
    int refreshTime = 60;
    bool onlyRefreshWhenMarketOpen = true;
    int timeBetweenMarketChecks = 300;
    bool batchSQLiteWrites = true;
    int timeBetweenSQLiteBatches = 60;


    List<Quote> QuotesToSave = [];
    bool StockMarketOpen;
    async Task ExecuteAsync(CancellationToken cancellationToken, string FinnhubApiKey)
    {

        _ = ApiRequests(cancellationToken, FinnhubApiKey);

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


    }


    async Task ApiRequests(CancellationToken cancellationToken, string FinnhubApiKey)
    {
        var companySettings = new List<CompanyConfig>();

        //Api calls are split equally apart in the refresh time
        float timeBetweenApiCalls = refreshTime / companySettings.Count;
        int currentPostion = 0;
        Quote currentQuote;

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(timeBetweenApiCalls));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                if (!(StockMarketOpen == false && onlyRefreshWhenMarketOpen))
                {
                    currentPostion++;
                    if (currentPostion > companySettings.Count)
                    {
                        currentPostion = 0;
                    } 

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
            }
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
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                StockMarketOpen = ApiCalls.GetMarketStatus(FinnhubApiKey);
            }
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
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                //Get a local copy of quotes then reset quotes so other methods can use
                var quotes = QuotesToSave;
                QuotesToSave = [];

                dbWrite.MultiWriteHistoricData(quotes);
            }
        }
        catch (OperationCanceledException)
        {
            // Handle graceful shutdown when cancellationToken is triggered
        }
    }
}