using System;

public static class GlobalUIEvents
{
    // Fade Menu
    public static Action<float> OnFadeIn;
    public static Action<float> OnFadeOut;

    public static Action<string, string, string> OnDisplayBanner;
}

public static class BannerVariants
{
    public const string Day = "banner-host--day";
    public const string Night = "banner-host--night";
    public const string Lost = "banner-host--lost";
    public const string Completed = "banner-host--completed";
}