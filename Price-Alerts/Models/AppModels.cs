namespace PriceAlerts.Models;
public record Quote(string Ticker, decimal Price, long Time);
public record CompanyProfile(string Ticker = "", string CommonName = "", string Country = "", string Currency = "", string Ipo = "", string CachedLogoUrl = "", string Industry = "", string Phone = "", string Website = "", decimal OutstandingShares = 0, decimal MarketCap = 0);
public record SymbolSearch(string Symbol, string CommonName);
public record CompanySettings(string Ticker, bool Tracking, string Trigger, decimal TriggerAmount);

public record Config(int RefreshTime,
                        bool OnlyRefreshWhenMarketOpen,
                        int TimeBetweenMarketCheck,
                        bool BatchSQLiteWrites,
                        int TimeBetweenWriteBatch,
                        List<CompanySettings> CompanyTrackingSettings);