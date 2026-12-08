using System;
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
        private Point dragOffset;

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

        private void AddEvent_Click(object sender, RoutedEventArgs e)
        {
            ViewModel?.AddEventAtCursor();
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
            Point pointer = e.GetPosition(stageCanvas);
            dragOffset = new Point(pointer.X - track.PositionX, pointer.Y - track.PositionY);
            element.CaptureMouse();
            e.Handled = true;
        }

        private void Club_MouseMove(object sender, MouseEventArgs e)
        {
            if (draggedTrack == null || e.LeftButton != MouseButtonState.Pressed)
                return;

            Point pointer = e.GetPosition(stageCanvas);
            ViewModel?.MoveTrack(draggedTrack, pointer.X - dragOffset.X, pointer.Y - dragOffset.Y);
        }

        private void Club_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is UIElement element && element.IsMouseCaptured)
                element.ReleaseMouseCapture();

            draggedTrack = null;
            e.Handled = true;
        }

        private void Club_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            var track = (sender as FrameworkElement)?.DataContext as VisualizedTrackViewModel;
            if (track == null)
                return;

            ViewModel?.RotateTrack(track, e.Delta > 0 ? 5 : -5);
            e.Handled = true;
        }
    }
}
