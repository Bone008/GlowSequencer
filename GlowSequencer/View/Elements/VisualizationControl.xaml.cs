using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GlowSequencer.ViewModel;

namespace GlowSequencer.View
{
    /// <summary>
    /// Interaction logic for VisualizationControl.xaml
    /// </summary>
    public partial class VisualizationControl : UserControl
    {
        private VisualizedTrackViewModel draggedTrack;
        private double zoom = 1.0;
        private Point dragOffset;
        private bool isPanning;
        private Point panStart;
        private Point panOffsetStart;
        private readonly Dictionary<VisualizedTrackViewModel, int> pendingWheelDelta =
            new Dictionary<VisualizedTrackViewModel, int>();

        private VisualizationViewModel ViewModel => DataContext as VisualizationViewModel;

        public VisualizationControl()
        {
            InitializeComponent();
        }

        private void NewArrangement_Click(object sender, RoutedEventArgs e)
        {
            ViewModel?.CreateArrangement();
        }

        private void DeleteArrangement_Click(object sender, RoutedEventArgs e)
        {
            ViewModel?.DeleteSelectedArrangement();
        }

        private void RenameArrangement_Click(object sender, RoutedEventArgs e)
        {
            var arrangement = ViewModel?.SelectedArrangement;
            if (arrangement == null)
                return;

            if (arrangement.IsLegacy)
                return;

            var dialog = new PromptWindow("Rename arrangement")
            {
                Owner = Window.GetWindow(this),
                PromptText = arrangement.Name
            };

            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.PromptText))
            {
                string newName = dialog.PromptText.Trim();
                bool nameAlreadyExists = ViewModel.Arrangements.Any(a =>
                    a != arrangement && string.Equals(a.Name?.Trim(), newName, StringComparison.OrdinalIgnoreCase));

                if (nameAlreadyExists)
                {
                    MessageBox.Show(Window.GetWindow(this),
                        "Another arrangement already uses that name. Please choose a different name.",
                        "Duplicate arrangement name", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                arrangement.Name = newName;
            }
        }

        private void DeleteEvent_Click(object sender, RoutedEventArgs e)
        {
            ViewModel?.DeleteSelectedEvent();
        }

        private void Club_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var element = sender as UIElement;
            var track = (element as FrameworkElement)?.DataContext as VisualizedTrackViewModel;
            if (element == null || track == null)
                return;

            draggedTrack = track;
            Point pointer = GetStagePosition(e.GetPosition(stageCanvas));
            dragOffset = new Point(pointer.X - track.PositionX, pointer.Y - track.PositionY);
            element.CaptureMouse();
            e.Handled = true;
        }

        private void Club_MouseMove(object sender, MouseEventArgs e)
        {
            if (draggedTrack == null || e.LeftButton != MouseButtonState.Pressed)
                return;

            Point pointer = GetStagePosition(e.GetPosition(stageCanvas));
            ViewModel?.MoveTrack(draggedTrack, pointer.X - dragOffset.X, pointer.Y - dragOffset.Y);
        }

        private void Club_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is UIElement element && element.IsMouseCaptured)
                element.ReleaseMouseCapture();

            draggedTrack = null;
            e.Handled = true;
        }

        private Point GetStagePosition(Point viewportPosition)
        {
            double centerX = stageCanvas.ActualWidth / 2.0;
            double centerY = stageCanvas.ActualHeight / 2.0;
            return new Point(
                (viewportPosition.X - stageTranslateTransform.X) / zoom,
                (viewportPosition.Y - stageTranslateTransform.Y) / zoom);
        }

        private void SetZoom(double value)
        {
            zoom = Math.Max(0.25, Math.Min(4.0, value));
            stageScaleTransform.ScaleX = zoom;
            stageScaleTransform.ScaleY = zoom;
            zoomLabel.Text = Math.Round(zoom * 100).ToString("0") + "%";
        }

        private void ZoomIn_Click(object sender, RoutedEventArgs e)
        {
            SetZoom(zoom * 1.2);
        }

        private void ZoomOut_Click(object sender, RoutedEventArgs e)
        {
            SetZoom(zoom / 1.2);
        }

        private void ResetZoom_Click(object sender, RoutedEventArgs e)
        {
            SetZoom(1.0);
            stageTranslateTransform.X = 0;
            stageTranslateTransform.Y = 0;
        }

        private void StageCanvas_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.MiddleButton != MouseButtonState.Pressed)
                return;

            isPanning = true;
            panStart = e.GetPosition(stageCanvas);
            panOffsetStart = new Point(stageTranslateTransform.X, stageTranslateTransform.Y);
            stageCanvas.CaptureMouse();
            e.Handled = true;
        }

        private void StageCanvas_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!isPanning || e.MiddleButton != MouseButtonState.Pressed)
                return;

            Point current = e.GetPosition(stageCanvas);
            stageTranslateTransform.X = panOffsetStart.X + current.X - panStart.X;
            stageTranslateTransform.Y = panOffsetStart.Y + current.Y - panStart.Y;
        }

        private void StageCanvas_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Middle || !isPanning)
                return;

            isPanning = false;
            stageCanvas.ReleaseMouseCapture();
            e.Handled = true;
        }

        private void StageCanvas_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) != ModifierKeys.Control)
                return;

            SetZoom(zoom * Math.Pow(1.2, e.Delta / 120.0));
            e.Handled = true;
        }

        private void Club_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            var track = (sender as FrameworkElement)?.DataContext as VisualizedTrackViewModel;
            if (track == null)
                return;

            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
            {
                // Shift disables snapping. Small wheel deltas produce small angle changes.
                pendingWheelDelta.Remove(track);
                ViewModel?.RotateTrack(track, e.Delta / 120.0);
            }
            else
            {
                // Some mice and touchpads send many small wheel deltas. Accumulate
                // them so rotation only changes after a complete wheel notch.
                int accumulated;
                pendingWheelDelta.TryGetValue(track, out accumulated);
                accumulated += e.Delta;

                while (accumulated >= 120)
                {
                    ViewModel?.RotateTrackToNextSnap(track, 1);
                    accumulated -= 120;
                }
                while (accumulated <= -120)
                {
                    ViewModel?.RotateTrackToNextSnap(track, -1);
                    accumulated += 120;
                }

                pendingWheelDelta[track] = accumulated;
            }

            e.Handled = true;
        }
    }
}
