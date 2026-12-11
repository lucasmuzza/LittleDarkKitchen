using System;
using UnityConsole;
using UnityEngine;

[ConsoleContainer("economy_system")]
public class EconomySystem : MonoBehaviour, ISceneManager
{
    public static EconomySystem Instance;

    public int InitializationOrder => throw new NotImplementedException();

    public event Action OnCurrencyAdded;
    public event Action OnCurrencyRemoved;
    public event Action<EconomySystem> OnInitialized;


    [ConsoleCommand("add_currency")]
    public void AddCurrency(uint addAmount)
    {

        Logger.Debug(true, "EconomySystem", $"Adding to the currency, the amount of {addAmount}");
        // Logger.Debug(true, "EconomySystem", $"The current currency amount now is:  {currentCurrency.Value}");
    }

    public void OnSceneInitialize(SceneContext context)
    {
        Instance = this;
        OnInitialized?.Invoke(this);
    }

    public void OnSceneShutdown()
    {
        Instance = null;
    }
}