#if TUNIT
// Adapted from Avalonia's headless tests with John Campion's TUnit integration.
// Copyright (c) AvaloniaUI OÜ. All Rights Reserved. MIT license, see LICENSE.
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Rendering.Composition;

namespace Avalonia.Headless.Integrations.UnitTests;

public class RenderingTests
{
    private readonly Window _window = new();

    [After(HookType.Test)]
    public void CloseWindow() => _window.Close();

    [Test]
    public void Should_Render_Last_Frame_To_Bitmap()
    {
        _window.Content = new ContentControl
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Padding = new Thickness(4),
            Content = new PathIcon
            {
                Data = StreamGeometry.Parse("M0,9 L10,0 20,9 19,10 10,2 1,10 z")
            }
        };
        _window.SizeToContent = SizeToContent.WidthAndHeight;

        _window.Show();

        using var frame = _window.CaptureRenderedFrame();

        AssertHelper.NotNull(frame);
    }

    [Test]
    public void Should_Not_Crash_On_GeometryGroup()
    {
        _window.Content = new ContentControl
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Padding = new Thickness(4),
            Content = new PathIcon
            {
                Data = new GeometryGroup()
                {
                    Children = new GeometryCollection(new[]
                    {
                        new RectangleGeometry(new Rect(0, 0, 50, 50)),
                        new RectangleGeometry(new Rect(50, 50, 100, 100))
                    })
                }
            }
        };
        _window.SizeToContent = SizeToContent.WidthAndHeight;

        _window.Show();

        using var frame = _window.CaptureRenderedFrame();

        AssertHelper.NotNull(frame);
    }

    [Test]
    public void Should_Not_Crash_On_CombinedGeometry()
    {
        _window.Content = new ContentControl
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Padding = new Thickness(4),
            Content = new PathIcon
            {
                Data = new CombinedGeometry(GeometryCombineMode.Union,
                    new RectangleGeometry(new Rect(0, 0, 50, 50)),
                    new RectangleGeometry(new Rect(50, 50, 100, 100)))
            }
        };
        _window.SizeToContent = SizeToContent.WidthAndHeight;

        _window.Show();

        using var frame = _window.CaptureRenderedFrame();

        AssertHelper.NotNull(frame);
    }

    [Test]
    public void Should_Not_Hang_With_Non_Trivial_Layout()
    {
        _window.Content = new ContentControl
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Padding = new Thickness(1),
            Content = new ListBox
            {
                ItemsSource = new ObservableCollection<string>()
                {
                    "Test 1",
                    "Test 2"
                }
            }
        };
        _window.SizeToContent = SizeToContent.WidthAndHeight;

        _window.Show();

        using var frame = _window.CaptureRenderedFrame();
        AssertHelper.NotNull(frame);
    }

    [Test]
    public async Task Should_Render_To_A_Compositor_Snapshot_Capture()
    {
        _window.Content = new ContentControl
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Width = 100,
            Height = 100,
            Background = Brushes.Green
        };
        _window.SizeToContent = SizeToContent.WidthAndHeight;

        _window.Show();

        // A dispatcher drain alone can leave the visual unattached until the first render tick.
        using var frame = _window.CaptureRenderedFrame();
        AssertHelper.NotNull(frame);

        var compositionVisual = ElementComposition.GetElementVisual(_window)!;
        using var snapshot = await compositionVisual.Compositor.CreateCompositionVisualSnapshot(compositionVisual, 1);

        AssertHelper.NotNull(snapshot);
        AssertHelper.Equal(100, snapshot.Size.Width);
        AssertHelper.Equal(100, snapshot.Size.Height);
    }

    [Test]
    public void Should_Change_Render_Scaling()
    {
        _window.Content = new Border
        {
            Background = Brushes.Red
        };
        _window.Width = 100;
        _window.Height = 100;

        _window.Show();

        using var frameBefore = _window.CaptureRenderedFrame();
        AssertHelper.NotNull(frameBefore);

        var sizeBefore = frameBefore.PixelSize;

        _window.SetRenderScaling(2.0);

        AssertHelper.Equal(2.0, _window.RenderScaling);

        using var frameAfter = _window.CaptureRenderedFrame();
        AssertHelper.NotNull(frameAfter);

        var sizeAfter = frameAfter.PixelSize;

        AssertHelper.Equal(sizeBefore.Width * 2, sizeAfter.Width);
        AssertHelper.Equal(sizeBefore.Height * 2, sizeAfter.Height);
    }

    [Test]
    public void Should_Keep_Client_Size_After_Scaling_Change()
    {
        _window.Width = 200;
        _window.Height = 150;

        _window.Show();
        using var frameBefore = _window.CaptureRenderedFrame();
        AssertHelper.NotNull(frameBefore);

        var clientSizeBefore = _window.ClientSize;

        _window.SetRenderScaling(2.0);
        using var frameAfter = _window.CaptureRenderedFrame();
        AssertHelper.NotNull(frameAfter);

        AssertHelper.Equal(clientSizeBefore.Width, _window.ClientSize.Width);
        AssertHelper.Equal(clientSizeBefore.Height, _window.ClientSize.Height);
    }
}
#endif
