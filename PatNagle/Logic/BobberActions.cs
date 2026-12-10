using System;
using Avalonia.Input;

namespace PatNagle.Logic;

internal class BobberActions
{
    public BobberActions(Action<int, int> foundDelegate, Action hookDelegate, Action castDelegate, Action<Key> periodicDelegate)
    {
        this.FoundDelegate = foundDelegate;
        this.HookDelegate = hookDelegate;
        this.CastDelegate = castDelegate;
        this.PeriodicDelegate = periodicDelegate;
    }

    internal Action<int, int> FoundDelegate { get; }
    internal Action HookDelegate { get; }
    internal Action CastDelegate { get; }
    internal Action<Key> PeriodicDelegate { get; }
}