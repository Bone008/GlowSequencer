using ContinuousLinq;
using GlowSequencer.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Windows.Media;

namespace GlowSequencer.ViewModel
{
    public class VisualizationViewModel : Observable
    {
        private readonly SequencerViewModel sequencer;
        private bool _isEnabled = true;
        private ClubArrangement _selectedArrangement;
        private ArrangementEvent _selectedEvent;
        private ClubArrangement _displayedArrangement;
        private int _visualizationMode = 0;

        public bool IsEnabled { get { return _isEnabled; } set { SetProperty(ref _isEnabled, value); } }
        public int VisualizationMode
        {
            get { return _visualizationMode; }
            set
            {
                if (_visualizationMode != value)
                {
                    SetProperty(ref _visualizationMode, value);
                    Notify(nameof(IsFreeformMode));
                }
            }
        }
        public bool IsFreeformMode => VisualizationMode == 1;
        public ReadOnlyContinuousCollection<VisualizedTrackViewModel> VisualizedTracks { get; private set; }
        public ObservableCollection<ClubArrangement> Arrangements => sequencer == null ? new ObservableCollection<ClubArrangement>() : sequencer.GetModel().ClubArrangements;
        public ObservableCollection<ArrangementEvent> ArrangementEvents => sequencer == null ? new ObservableCollection<ArrangementEvent>() : sequencer.GetModel().ArrangementEvents;
        public ReadOnlyContinuousCollection<ArrangementEventViewModel> TimelineArrangementEvents { get; private set; }

        public ClubArrangement SelectedArrangement
        {
            get { return _selectedArrangement; }
            set
            {
                if (SetSelectedArrangement(value))
                    ApplyArrangement(value);
            }
        }

        public ArrangementEvent SelectedEvent { get { return _selectedEvent; } set { SetProperty(ref _selectedEvent, value); } }
        


        public VisualizationViewModel(SequencerViewModel sequencer)
        {
            this.sequencer = sequencer;
            VisualizedTracks = sequencer.GetModel().Tracks.Select(t => new VisualizedTrackViewModel(t, 0, 0));
            InitializeTrackPositions();
            VisualizedTracks.CollectionChanged += OnVisualizedTracksChanged;
            TimelineArrangementEvents = sequencer.GetModel().ArrangementEvents.Select(e => new ArrangementEventViewModel(sequencer, e));

            ForwardPropertyEvents(nameof(sequencer.CursorPosition), sequencer, OnCursorPositionChanged, true);
            ForwardPropertyEvents(nameof(IsEnabled), this, OnIsEnabledChanged);
            ForwardCollectionEvents(Arrangements, OnArrangementsChanged);

            SelectedArrangement = Arrangements.FirstOrDefault();
        }

        private bool SetSelectedArrangement(ClubArrangement value)
        {
            if (_selectedArrangement == value)
                return false;
            _selectedArrangement = value;
            Notify(nameof(SelectedArrangement));
            return true;
        }

        private static double DefaultX(int index) => 20 + (index % 4) * 195;
        private static double DefaultY(int index) => 20 + (index / 4) * 85;

        private void InitializeTrackPositions()
        {
            for (int i = 0; i < VisualizedTracks.Count; i++)
            {
                VisualizedTracks[i].PositionX = DefaultX(i);
                VisualizedTracks[i].PositionY = DefaultY(i);
            }
        }

        private void OnVisualizedTracksChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (VisualizedTrackViewModel vm in e.NewItems)
                {
                    int index = VisualizedTracks.IndexOf(vm);
                    vm.PositionX = DefaultX(index);
                    vm.PositionY = DefaultY(index);
                }
            }

        }

        private void OnArrangementsChanged()
        {
            if (_selectedArrangement != null && !Arrangements.Contains(_selectedArrangement))
            {
                SetSelectedArrangement(Arrangements.FirstOrDefault());
                ApplyArrangementForTime();
            }
            Notify(nameof(Arrangements));
        }

        private void OnIsEnabledChanged()
        {
            if (IsEnabled)
                UpdateTrackColors();
            else
                foreach (var vm in VisualizedTracks)
                    vm.CurrentColor = Colors.Black;
        }

        private void OnCursorPositionChanged()
        {
            ApplyArrangementForTime();
            if (IsEnabled)
                UpdateTrackColors();
        }

        private void ApplyArrangementForTime()
        {
            if (sequencer == null)
                return;

            ArrangementEvent activeEvent = ArrangementEvents
                .Where(e => e.Time <= sequencer.CursorPosition)
                .OrderBy(e => e.Time)
                .LastOrDefault();

            ClubArrangement arrangement = activeEvent == null
                ? SelectedArrangement
                : Arrangements.FirstOrDefault(a => a.Id == activeEvent.ArrangementId);

            SetSelectedArrangement(arrangement);
            ApplyArrangement(arrangement);
        }

        private void ApplyArrangement(ClubArrangement arrangement)
        {
            if (_displayedArrangement == arrangement)
                return;

            _displayedArrangement = arrangement;
            int index = 0;
            foreach (var vm in VisualizedTracks)
            {
                ClubPlacement placement = arrangement?.Placements.FirstOrDefault(p => p.TrackId == vm.track.VisualizationId);
                if (placement == null)
                {
                    vm.PositionX = DefaultX(index);
                    vm.PositionY = DefaultY(index);
                    vm.Rotation = 0;
                }
                else
                {
                    vm.PositionX = placement.X;
                    vm.PositionY = placement.Y;
                    vm.Rotation = placement.Rotation;
                }
                index++;
            }

        }

        private void UpdateTrackColors()
        {
            float now = sequencer.CursorPosition;
            List<Block> blockCandidates = ((IEnumerable<Block>)sequencer.GetModel().Blocks)
                .Where(b => b.IsTimeInOccupiedRange(now))
                .ToList();

            foreach (var vm in VisualizedTracks)
            {
                Block activeBlock = blockCandidates
                    .Where(b => b.Tracks.Contains(vm.track))
                    .LastOrDefault();

                vm.CurrentColor = activeBlock == null
                    ? Colors.Black
                    : activeBlock.GetColorAtTime(now, vm.track).ToViewColor();
            }
        }

        private ClubPlacement GetOrCreatePlacement(VisualizedTrackViewModel vm)
        {
            if (_displayedArrangement == null)
                return null;

            ClubPlacement placement = _displayedArrangement.Placements
                .FirstOrDefault(p => p.TrackId == vm.track.VisualizationId);

            if (placement == null)
            {
                placement = new ClubPlacement(vm.track.VisualizationId, vm.PositionX, vm.PositionY, vm.Rotation);
                _displayedArrangement.Placements.Add(placement);
            }
            return placement;
        }

        public void MoveTrack(VisualizedTrackViewModel vm, double x, double y)
        {
            vm.PositionX = Math.Max(0, x);
            vm.PositionY = Math.Max(0, y);
            ClubPlacement placement = GetOrCreatePlacement(vm);
            if (placement != null)
            {
                placement.X = vm.PositionX;
                placement.Y = vm.PositionY;
            }
        }

        public void RotateTrack(VisualizedTrackViewModel vm, double delta)
        {
            double rotation = (vm.Rotation + delta) % 360;
            if (rotation < 0)
                rotation += 360;

            vm.Rotation = rotation;
            ClubPlacement placement = GetOrCreatePlacement(vm);
            if (placement != null)
                placement.Rotation = vm.Rotation;
        }

        public void CreateArrangement()
        {
            var arrangement = new ClubArrangement("Arrangement " + (Arrangements.Count + 1));
            foreach (var vm in VisualizedTracks)
                arrangement.Placements.Add(new ClubPlacement(vm.track.VisualizationId, vm.PositionX, vm.PositionY, vm.Rotation));

            Arrangements.Add(arrangement);
            SelectedArrangement = arrangement;
        }

        public void DeleteSelectedArrangement()
        {
            if (SelectedArrangement == null)
                return;

            Guid id = SelectedArrangement.Id;
            for (int i = ArrangementEvents.Count - 1; i >= 0; i--)
                if (ArrangementEvents[i].ArrangementId == id)
                    ArrangementEvents.RemoveAt(i);

            Arrangements.Remove(SelectedArrangement);
            SelectedArrangement = Arrangements.FirstOrDefault();
        }

        public void AddEventAtCursor()
        {
            if (SelectedArrangement == null)
                return;

            var newEvent = new ArrangementEvent(sequencer.CursorPosition, SelectedArrangement.Id);
            for (int i = ArrangementEvents.Count - 1; i >= 0; i--)
                if (Math.Abs(ArrangementEvents[i].Time - newEvent.Time) < 0.001f)
                    ArrangementEvents.RemoveAt(i);

            int index = ArrangementEvents.TakeWhile(e => e.Time <= newEvent.Time).Count();
            ArrangementEvents.Insert(index, newEvent);
            SelectedEvent = newEvent;
            ApplyArrangementForTime();
        }

        public void DeleteSelectedEvent()
        {
            if (SelectedEvent == null)
                return;
            ArrangementEvents.Remove(SelectedEvent);
            SelectedEvent = null;
            ApplyArrangementForTime();
        }

        public void DeleteEvent(ArrangementEventViewModel eventViewModel)
        {
            if (eventViewModel == null)
                return;
            ArrangementEvents.Remove(eventViewModel.GetModel());
            ApplyArrangementForTime();
        }

        public void NavigateToEvent(ArrangementEventViewModel eventViewModel)
        {
            if (eventViewModel != null && sequencer != null)
                sequencer.CursorPosition = eventViewModel.TimeSeconds;
        }

        [Obsolete("only for designer", true)]
        public VisualizationViewModel()
        {
            sequencer = null;
            var tl = new Timeline();
            VisualizedTracks = new ObservableCollection<Track> {
                new Track(tl, "Track 01"),
                new Track(tl, "Track 02"),
                new Track(tl, "Track 03"),
                new Track(tl, "Track 04"),
                new Track(tl, "Track 05"),
                new Track(tl, "Track 06"),
            }.Select(t => new VisualizedTrackViewModel(t, 0, 0));
            InitializeTrackPositions();
            TimelineArrangementEvents = null;
        }
    }
}
