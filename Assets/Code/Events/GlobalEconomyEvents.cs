using System;

public static class GlobalEconomyEvents
{
    public static Func<int> OnGetFairyEssence;
    public static Action<int> OnAddFairyEssence;
    public static Action<int> OnRemoveFairyEssence;
}