using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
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
            DataContextChanged += VisualizationControl_DataContextChanged;
        }

        private void VisualizationControl_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is INotifyPropertyChanged oldViewModel)
                oldViewModel.PropertyChanged -= ViewModel_PropertyChanged;

            if (e.NewValue is INotifyPropertyChanged newViewModel)
                newViewModel.PropertyChanged += ViewModel_PropertyChanged;

            ScheduleFitToContents();
        }

        private void ViewModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(VisualizationViewModel.SelectedArrangement) ||
                e.PropertyName == nameof(VisualizationViewModel.IsFreeformMode))
                ScheduleFitToContents();
        }

        private void ScheduleFitToContents()
        {
            if (!IsLoaded)
                return;

            Dispatcher.BeginInvoke(
                DispatcherPriority.Loaded,
                new Action(() =>
                {
                    if (stageCanvas.IsVisible)
                        FitToContents();
                }));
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
            Point position = ClampTrackPosition(
                draggedTrack, pointer.X - dragOffset.X, pointer.Y - dragOffset.Y);
            ViewModel?.MoveTrack(draggedTrack, position.X, position.Y);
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
            return new Point(
                (viewportPosition.X - stageTranslateTransform.X) / zoom,
                (viewportPosition.Y - stageTranslateTransform.Y) / zoom);
        }

        private void SetZoom(double value)
        {
            zoom = Math.Max(0.05, Math.Min(4.0, value));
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
            FitToContents();
        }

        private void VisualizationControl_Loaded(object sender, RoutedEventArgs e)
        {
            FitToContents();
        }

        private void StageCanvas_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (stageCanvas.IsVisible)
                FitToContents();
        }

        private void FitToContents()
        {
            if (stageCanvas.ActualWidth <= 0 || stageCanvas.ActualHeight <= 0 ||
                ViewModel?.VisualizedTracks == null)
                return;

            var tracks = ViewModel.VisualizedTracks.ToList();
            if (tracks.Count == 0)
            {
                SetZoom(1.0);
                stageTranslateTransform.X = 0;
                stageTranslateTransform.Y = 0;
                return;
            }

            const double clubWidth = 180.0;
            const double clubHeight = 36.0;
            const double margin = 30.0;

            double minX = double.MaxValue;
            double minY = double.MaxValue;
            double maxX = double.MinValue;
            double maxY = double.MinValue;

            foreach (var track in tracks)
            {
                double radians = track.Rotation * Math.PI / 180.0;
                double boundsWidth = Math.Abs(clubWidth * Math.Cos(radians)) +
                                     Math.Abs(clubHeight * Math.Sin(radians));
                double boundsHeight = Math.Abs(clubWidth * Math.Sin(radians)) +
                                      Math.Abs(clubHeight * Math.Cos(radians));
                double centerX = track.PositionX + clubWidth / 2.0;
                double centerY = track.PositionY + clubHeight / 2.0;

                minX = Math.Min(minX, centerX - boundsWidth / 2.0);
                maxX = Math.Max(maxX, centerX + boundsWidth / 2.0);
                minY = Math.Min(minY, centerY - boundsHeight / 2.0);
                maxY = Math.Max(maxY, centerY + boundsHeight / 2.0);
            }

            double contentWidth = Math.Max(1.0, maxX - minX);
            double contentHeight = Math.Max(1.0, maxY - minY);
            double availableWidth = Math.Max(1.0, stageCanvas.ActualWidth - margin * 2.0);
            double availableHeight = Math.Max(1.0, stageCanvas.ActualHeight - margin * 2.0);
            double fitZoom = Math.Min(availableWidth / contentWidth, availableHeight / contentHeight);

            SetZoom(fitZoom);
            stageTranslateTransform.X =
                (stageCanvas.ActualWidth - contentWidth * zoom) / 2.0 - minX * zoom;
            stageTranslateTransform.Y =
                (stageCanvas.ActualHeight - contentHeight * zoom) / 2.0 - minY * zoom;
        }

        private Point ClampTrackPosition(VisualizedTrackViewModel track, double x, double y)
        {
            const double clubWidth = 180.0;
            const double clubHeight = 36.0;

            double radians = track.Rotation * Math.PI / 180.0;
            double boundsWidth = Math.Abs(clubWidth * Math.Cos(radians)) +
                                 Math.Abs(clubHeight * Math.Sin(radians));
            double boundsHeight = Math.Abs(clubWidth * Math.Sin(radians)) +
                                  Math.Abs(clubHeight * Math.Cos(radians));

            double visibleLeft = -stageTranslateTransform.X / zoom;
            double visibleTop = -stageTranslateTransform.Y / zoom;
            double visibleRight = (stageCanvas.ActualWidth - stageTranslateTransform.X) / zoom;
            double visibleBottom = (stageCanvas.ActualHeight - stageTranslateTransform.Y) / zoom;

            double minCenterX = visibleLeft + boundsWidth / 2.0;
            double maxCenterX = visibleRight - boundsWidth / 2.0;
            double minCenterY = visibleTop + boundsHeight / 2.0;
            double maxCenterY = visibleBottom - boundsHeight / 2.0;

            double centerX = x + clubWidth / 2.0;
            double centerY = y + clubHeight / 2.0;

            if (minCenterX > maxCenterX)
                centerX = (visibleLeft + visibleRight) / 2.0;
            else
                centerX = Math.Max(minCenterX, Math.Min(maxCenterX, centerX));

            if (minCenterY > maxCenterY)
                centerY = (visibleTop + visibleBottom) / 2.0;
            else
                centerY = Math.Max(minCenterY, Math.Min(maxCenterY, centerY));

            return new Point(centerX - clubWidth / 2.0, centerY - clubHeight / 2.0);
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
