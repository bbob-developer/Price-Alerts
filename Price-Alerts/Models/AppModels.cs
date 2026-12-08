namespace PriceAlerts.Models;
public record Quote(string Ticker, decimal Price, long Time);
public record CompanyProfile(string Ticker, string CommonName, string Country, string Currency, string Ipo, string CachedLogoUrl, string Industry, string phone, string Website, decimal OutstandingShares, decimal MarketCap);
public record SymbolSearch(string Symbol, string CommonName);