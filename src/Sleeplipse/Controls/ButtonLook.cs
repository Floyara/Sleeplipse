namespace Sleeplipse;

/// <summary>What a RoundButton looks like.</summary>
internal enum ButtonLook
{
    /// <summary>A grey button.</summary>
    Normal,

    /// <summary>The main action.</summary>
    Primary,

    /// <summary>An icon without a background.</summary>
    Flat,

    /// <summary>A quick choice; the selected one has high contrast.</summary>
    Chip,

    /// <summary>A list item with a check mark.</summary>
    Row,

    /// <summary>What is playing: cover, name of the action, and details below it.</summary>
    Media,

    /// <summary>One of several in a row: the selected one is bold, without a check mark.</summary>
    Choice,

    /// <summary>A switch: name, details below it, and the toggle on the right.</summary>
    Switch,

    /// <summary>Only the toggle.</summary>
    Toggle,

    /// <summary>A theme: a small eclipse in its colours and its name below.</summary>
    Tile,

    /// <summary>Name, details below it and an arrow: opens another page.</summary>
    Link,
}
