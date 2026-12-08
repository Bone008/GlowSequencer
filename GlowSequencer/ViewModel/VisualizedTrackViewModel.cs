using GlowSequencer.Model;
using System;
using System.Windows.Media;

namespace GlowSequencer.ViewModel
{
    public class VisualizedTrackViewModel : Observable
    {
        internal readonly Track track;
        private Color _currentColor = Colors.Black;
        private double _positionX;
        private double _positionY;
        private double _rotation;

        public Color CurrentColor { get { return _currentColor; } set { SetProperty(ref _currentColor, value); } }
        public string Label => track.Label;
        public double PositionX { get { return _positionX; } set { SetProperty(ref _positionX, value); } }
        public double PositionY { get { return _positionY; } set { SetProperty(ref _positionY, value); } }
        public double Rotation { get { return _rotation; } set { SetProperty(ref _rotation, value); } }

        public VisualizedTrackViewModel(Track track, double x = 0, double y = 0)
        {
            this.track = track;
            PositionX = x;
            PositionY = y;
            ForwardPropertyEvents(nameof(track.Label), track, nameof(Label));
        }
    }
}
