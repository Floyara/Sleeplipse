using System;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>One page of the main window. It shows the state of the app and passes the user's actions on.</summary>
internal abstract class Page : Sheet
{
    /// <summary>The width of every page and the place of its top in the window, at 100 % scaling.</summary>
    public const int Inner = 248, FromTop = 76;

    protected Page(AppController app)
    {
        App = app;
        Visible = false;
        this.DragsWindow();
    }

    /// <summary>Something was changed on the page that the whole window may have to show.</summary>
    public event Action Changed;

    public abstract string Title { get; }

    /// <summary>A control in the title row of the window, on the right; null for none.</summary>
    public virtual Control TitleControl => null;

    protected AppController App { get; }

    public abstract void RefreshState();

    /// <summary>The theme was changed: what is not painted from Theme has to be made anew.</summary>
    public virtual void ApplyTheme() { }

    /// <summary>The interface language was changed, and the fonts with it.</summary>
    public virtual void ApplyLanguage() { }

    protected static int Px(float value) => Theme.Px(value);

    protected void OnChanged() => Changed?.Invoke();
}
