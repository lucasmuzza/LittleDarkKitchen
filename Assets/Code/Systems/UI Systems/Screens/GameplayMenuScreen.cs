using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[DisallowMultipleComponent]
public class GameplayMenuScreen : UIScreen
{
    [SerializeField] private VisualTreeAsset bannerTemplate;

    [Header("Banner Timing")]
    [SerializeField] private long typeIntervalMs = 80;
    [SerializeField] private long holdMs = 1800;

    private const string ActiveClass = "banner-host--active";
    private EconomySystem boundEconomySystem;

    private VisualElement headerContainer;
    private VisualElement mainContainer;
    private VisualElement footerContainer;
    private VisualElement coinCounterContainer;
    private Label coinCounterLabel;

    private VisualElement bannerHost;
    private Label subtitleLabel;
    private Label titleLabel;

    // Every scheduled job belonging to the current banner, so we can cancel them all at once
    private readonly List<IVisualElementScheduledItem> bannerJobs = new List<IVisualElementScheduledItem>();

    // ---------------------------------------------------------------- Public API

    public void ShowDay(int day)
    {
        DisplayBanner("DAY", $"DAY {day:00}", BannerVariants.Day);
    }

    public void ShowNight(int night)
    {
        DisplayBanner("NIGHT", $"NIGHT {night:00}", BannerVariants.Night);
    }

    public void ShowLevelFailed(string title = "LEVEL FAILED")
    {
        DisplayBanner(title, "", BannerVariants.Lost);
    }

    public void ShowLevelCompleted(string title = "LEVEL COMPLETE", string subtitle = "")
    {
        DisplayBanner(title, subtitle, BannerVariants.Completed);
    }

    public void HideBanner()
    {
        CancelBannerJobs();
        bannerHost?.RemoveFromClassList(ActiveClass);
    }

    public void DisplayBanner(string title, string subtitle, string variantClass)
    {
        if (bannerHost == null || titleLabel == null)
        {
            Debug.LogWarning("[GameplayMenuScreen] Banner template is not set up. Assign it in the inspector.");
            return;
        }

        // Stop anything left over from a previous banner
        CancelBannerJobs();

        bannerHost.RemoveFromClassList(BannerVariants.Day);
        bannerHost.RemoveFromClassList(BannerVariants.Night);
        bannerHost.RemoveFromClassList(BannerVariants.Lost);
        bannerHost.RemoveFromClassList(BannerVariants.Completed);
        if (!string.IsNullOrEmpty(variantClass))
        {
            bannerHost.AddToClassList(variantClass);
        }

        titleLabel.text = string.Empty;
        if (subtitleLabel != null)
        {
            subtitleLabel.text = string.Empty;
        }

        bannerHost.AddToClassList(ActiveClass);

        // Title types first, then subtitle, then hold, then fade out
        TypeText(titleLabel, title, () =>
        {
            TypeText(subtitleLabel, subtitle, () =>
            {
                IVisualElementScheduledItem hide = bannerHost.schedule.Execute(HideBanner);
                hide.ExecuteLater(holdMs);
                bannerJobs.Add(hide);
            });
        });
    }

    // ---------------------------------------------------------------- Typewriter

    private void TypeText(Label label, string text, Action onDone)
    {
        if (label == null || string.IsNullOrEmpty(text))
        {
            onDone?.Invoke();
            return;
        }

        int index = 0;
        IVisualElementScheduledItem job = null;

        job = label.schedule.Execute(() =>
        {
            index++;
            label.text = text.Substring(0, Mathf.Min(index, text.Length));

            if (index >= text.Length)
            {
                job.Pause();
                onDone?.Invoke();
            }
        }).Every(typeIntervalMs);

        bannerJobs.Add(job);
    }

    private void CancelBannerJobs()
    {
        for (int i = 0; i < bannerJobs.Count; i++)
        {
            bannerJobs[i]?.Pause();
        }

        bannerJobs.Clear();
    }

    private void UpdateCoinAmount()
    {
        // coinCounterLabel.text = $"{boundEconomySystem.GetCurrentCurrency()}";
    }

    // ---------------------------------------------------------------- Unity lifecycle

    protected override void Awake()
    {
        base.Awake();

        headerContainer = rootVisualElement.Q<VisualElement>("header");
        mainContainer = rootVisualElement.Q<VisualElement>("main");
        footerContainer = rootVisualElement.Q<VisualElement>("footer");

        coinCounterContainer = headerContainer.Q<VisualElement>("CoinCounterContainer");
        coinCounterLabel = coinCounterContainer.Q<Label>("coinCounterLabel");
        coinCounterLabel.text = "0";

        if (bannerTemplate == null)
        {
            Debug.LogWarning("[GameplayMenuScreen] bannerTemplate is not assigned.");
            return;
        }

        if (mainContainer == null)
        {
            Debug.LogWarning("[GameplayMenuScreen] 'main' container not found.");
            return;
        }

        TemplateContainer bannerInstance = bannerTemplate.Instantiate();
        bannerInstance.pickingMode = PickingMode.Ignore;

        // Make the template container fill the main area so the absolute BannerHost has a real size
        bannerInstance.style.position = Position.Absolute;
        bannerInstance.style.left = 0;
        bannerInstance.style.right = 0;
        bannerInstance.style.top = 0;
        bannerInstance.style.bottom = 0;

        mainContainer.Add(bannerInstance);

        bannerHost = bannerInstance.Q<VisualElement>("BannerHost");
        subtitleLabel = bannerInstance.Q<Label>("SubtitleLabel");
        titleLabel = bannerInstance.Q<Label>("TitleLabel");
    }

    private void OnEnable()
    {
        GlobalUIEvents.OnDisplayBanner += DisplayBanner;

        if (SceneLifecycleSystem.Instance != null)
        {
            SceneLifecycleSystem.Instance.OnSceneInitialized += HandleSceneInitialized;
            SceneLifecycleSystem.Instance.OnSceneShutdown += HandleSceneShutdown;
        }

        // TryBindLevelManager(LevelManager.Current);
        TryBindEconomySystem(EconomySystem.Instance);
    }

    private void OnDisable()
    {
        GlobalUIEvents.OnDisplayBanner -= DisplayBanner;

        if (SceneLifecycleSystem.Instance != null)
        {
            SceneLifecycleSystem.Instance.OnSceneInitialized -= HandleSceneInitialized;
            SceneLifecycleSystem.Instance.OnSceneShutdown -= HandleSceneShutdown;
        }

        // UnbindLevelManager();
        UnbindEconomySystem();
        HideBanner();
    }

    // ---------------------------------------------------------------- Level manager binding

    private void HandleSceneInitialized(Scene scene)
    {
        // TryBindLevelManager(LevelManager.Current);
        TryBindEconomySystem(EconomySystem.Instance);
    }

    private void HandleSceneShutdown(Scene scene)
    {
        // if (boundLevelManager == null || boundLevelManager.gameObject.scene != scene)
        //     return;

        if (boundEconomySystem == null || boundEconomySystem.gameObject.scene != scene)
            return;

        // UnbindLevelManager();
        UnbindEconomySystem();
    }

    // private void TryBindLevelManager(LevelManager target)
    // {
    //     if (target == null || boundLevelManager == target)
    //     {
    //         return;
    //     }

    //     UnbindLevelManager();

    //     boundLevelManager = target;
    //     boundLevelManager.OnDayStarted += ShowDay;
    //     boundLevelManager.OnNightStarted += ShowNight;
    // }

    // private void UnbindLevelManager()
    // {
    //     if (boundLevelManager == null)
    //         return;

    //     boundLevelManager.OnDayStarted -= ShowDay;
    //     boundLevelManager.OnNightStarted -= ShowNight;
    //     boundLevelManager = null;

    // }

    private void TryBindEconomySystem(EconomySystem target)
    {
        if (target == null || boundEconomySystem == target)
            return;

        boundEconomySystem = target;
        boundEconomySystem.OnCurrencyAdded += UpdateCoinAmount;
        boundEconomySystem.OnCurrencyRemoved += UpdateCoinAmount;
    }

    private void UnbindEconomySystem()
    {
        if (boundEconomySystem == null)
            return;

        boundEconomySystem.OnCurrencyAdded -= UpdateCoinAmount;
        boundEconomySystem.OnCurrencyRemoved -= UpdateCoinAmount;
        boundEconomySystem = null;
    }
}