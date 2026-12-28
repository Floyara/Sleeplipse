using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;
using System.Windows.Forms;
using Windows.Media;
using Windows.Storage.Streams;

namespace Sleeplipse.UiTests;

/// <summary>
/// A program that plays media as far as Windows knows: it reports a title, a cover and the time through the system
/// media controls, exactly like browsers do, but makes no sound.
/// </summary>
internal sealed class FakePlayer : IDisposable
{
    private readonly Thread thread;
    private Form window; // never shown
    private SystemMediaTransportControls controls;
    private TimeSpan position, length;

    public FakePlayer()
    {
        using var ready = new ManualResetEventSlim();
        thread = new Thread(() =>
        {
            window = new Form();
            controls = SystemMediaTransportControlsInterop.GetForWindow(window.Handle);
            ready.Set();
            Application.Run();
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        if (!ready.Wait(Waiting.Usual)) throw new TimeoutException("Windows gave no media controls");
    }

    public void Play(string title, TimeSpan position, TimeSpan length, Color? cover = null) => Invoke(() =>
    {
        (this.position, this.length) = (position, length);
        controls.IsEnabled = controls.IsPlayEnabled = controls.IsPauseEnabled = true;
        var display = controls.DisplayUpdater;
        display.ClearAll();
        display.Type = MediaPlaybackType.Video;
        display.VideoProperties.Title = title;
        if (cover.HasValue) display.Thumbnail = Paint(cover.Value);
        display.Update();
        Report(MediaPlaybackStatus.Playing);
    });

    public void Pause() => Invoke(() => Report(MediaPlaybackStatus.Paused));

    public void Resume() => Invoke(() => Report(MediaPlaybackStatus.Playing));

    /// <summary>The page or the program is closed.</summary>
    public void Close() => Invoke(() =>
    {
        controls.PlaybackStatus = MediaPlaybackStatus.Closed;
        controls.DisplayUpdater.ClearAll();
        controls.DisplayUpdater.Update();
        controls.IsEnabled = false;
    });

    public void Dispose()
    {
        Close();
        Invoke(() =>
        {
            window.Dispose();
            Application.ExitThread();
        });
        thread.Join();
    }

    private static RandomAccessStreamReference Paint(Color color)
    {
        using var picture = new Bitmap(480, 270);
        using (var g = Graphics.FromImage(picture)) g.Clear(color);
        using var file = new System.IO.MemoryStream();
        picture.Save(file, ImageFormat.Png);
        var stream = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(stream.GetOutputStreamAt(0)))
        {
            writer.WriteBytes(file.ToArray());
            writer.StoreAsync().AsTask().Wait();
            writer.FlushAsync().AsTask().Wait();
        }
        return RandomAccessStreamReference.CreateFromStream(stream);
    }

    private void Report(MediaPlaybackStatus status)
    {
        controls.PlaybackStatus = status;
        controls.UpdateTimelineProperties(new SystemMediaTransportControlsTimelineProperties
        {
            StartTime = TimeSpan.Zero,
            MinSeekTime = TimeSpan.Zero,
            Position = position,
            MaxSeekTime = length,
            EndTime = length,
        });
    }

    private void Invoke(Action action) => window.Invoke(action);
}
