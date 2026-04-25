using UnityEngine;

/// <summary>
/// Market ticaret aksiyonu (Buy/Sell Food, Wood)
/// ScriptableObject - Inspector'da asset olarak oluşturulur
/// </summary>
[CreateAssetMenu(fileName = "NewTradeAction", menuName = "RTS/Market/Trade Action")]
public class MarketTradeActionSO : UnitActionSO
{
    public enum TradeType { Buy, Sell }

    [Header("Trade Settings")]
    [Tooltip("İşlem türü (Al veya Sat)")]
    public TradeType tradeType = TradeType.Buy;
    
    [Tooltip("Hangi kaynak ile işlem yapılacak")]
    public ResourceType targetResource = ResourceType.Food;

    /// <summary>
    /// Aksiyonu çalıştır
    /// </summary>
    public override void Execute(ISelectable owner)
    {
        if (MarketManager.Instance == null)
        {
            Debug.LogError("MarketManager bulunamadı!");
            return;
        }

        bool success = false;

        switch (tradeType)
        {
            case TradeType.Buy:
                success = MarketManager.Instance.BuyResource(targetResource);
                break;
            case TradeType.Sell:
                success = MarketManager.Instance.SellResource(targetResource);
                break;
        }

        // UI'ı güncelle
        if (success && SelectableUIManager.Instance != null)
        {
            SelectableUIManager.Instance.ShowUI(owner);
        }
    }

    /// <summary>
    /// Aksiyon çalıştırılabilir mi?
    /// </summary>
    public override bool CanExecute(ISelectable owner)
    {
        if (MarketManager.Instance == null) return false;

        switch (tradeType)
        {
            case TradeType.Buy:
                return MarketManager.Instance.CanBuyResource(targetResource);
            case TradeType.Sell:
                return MarketManager.Instance.CanSellResource(targetResource);
            default:
                return false;
        }
    }

    /// <summary>
    /// Neden çalıştırılamıyor?
    /// </summary>
    public override string GetUnavailableReason(ISelectable owner)
    {
        if (MarketManager.Instance == null)
            return "Pazar mevcut değil!";

        switch (tradeType)
        {
            case TradeType.Buy:
                if (!MarketManager.Instance.CanBuyResource(targetResource))
                {
                    int price = MarketManager.Instance.GetBuyPrice(targetResource);
                    return $"Yetersiz Gold! ({price}G gerekli)";
                }
                break;
            case TradeType.Sell:
                if (!MarketManager.Instance.CanSellResource(targetResource))
                {
                    return $"Yetersiz {targetResource}! ({MarketManager.Instance.TradeAmount} gerekli)";
                }
                break;
        }

        return "";
    }

    /// <summary>
    /// Trade action için maliyet Execute'da harcanmaz
    /// </summary>
    protected override bool ShouldSpendOnExecute => false;
}
