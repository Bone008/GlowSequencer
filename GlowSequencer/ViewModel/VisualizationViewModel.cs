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
        private ClubArrangement _baseArrangement;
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
        public bool CanRenameSelectedArrangement =>
            SelectedArrangement != null && !SelectedArrangement.IsLegacy;
        public bool CanDeleteSelectedArrangement =>
            SelectedArrangement != null && !SelectedArrangement.IsLegacy;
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
                {
                    _baseArrangement = value;
                    ApplyArrangement(value);
                }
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

            EnsureBuiltInArrangements();

            ForwardPropertyEvents(nameof(sequencer.CursorPosition), sequencer, OnCursorPositionChanged, true);
            ForwardPropertyEvents(nameof(sequencer.Playback.IsPlaying), sequencer.Playback, OnPlaybackStateChanged);
            ForwardPropertyEvents(nameof(IsEnabled), this, OnIsEnabledChanged);
            ForwardCollectionEvents(Arrangements, OnArrangementsChanged);

            SelectedArrangement = Arrangements.FirstOrDefault(a => !a.IsLegacy);
            // Apply the permanent time-zero Default event immediately, even
            // before the playback cursor has emitted its first change notification.
            ApplyArrangementForTime();
        }

        private void EnsureBuiltInArrangements()
        {
            if (!Arrangements.Any(a => a.IsLegacy))
                Arrangements.Add(ClubArrangement.CreateLegacy());

            // Do not create a custom arrangement automatically. The user
            // creates the first one explicitly with the plus button.
            // Every project has a Default event at exactly zero seconds.
            EnsureLegacyStartEvent();
        }

        private void EnsureLegacyStartEvent()
        {
            ArrangementEvent startEvent = ArrangementEvents
                .FirstOrDefault(e => Math.Abs(e.Time) < 0.001f);

            for (int i = ArrangementEvents.Count - 1; i >= 0; i--)
            {
                if (Math.Abs(ArrangementEvents[i].Time) < 0.001f &&
                    ArrangementEvents[i] != startEvent)
                    ArrangementEvents.RemoveAt(i);
            }

            if (startEvent == null)
            {
                startEvent = new ArrangementEvent(0, ClubArrangement.LegacyArrangementId);
                ArrangementEvents.Insert(0, startEvent);
            }
            else
            {
                startEvent.Time = 0;
                // Keep the user's saved arrangement assignment. Only repair it
                // if it references an arrangement that no longer exists.
                if (!Arrangements.Any(a => a.Id == startEvent.ArrangementId))
                    startEvent.ArrangementId = ClubArrangement.LegacyArrangementId;
                int index = ArrangementEvents.IndexOf(startEvent);
                if (index > 0)
                {
                    ArrangementEvents.RemoveAt(index);
                    ArrangementEvents.Insert(0, startEvent);
                }
            }
        }

        private bool SetSelectedArrangement(ClubArrangement value)
        {
            if (_selectedArrangement == value)
                return false;

            _selectedArrangement = value;
            VisualizationMode = value != null && value.IsLegacy ? 0 : 1;
            Notify(nameof(SelectedArrangement));
            Notify(nameof(CanRenameSelectedArrangement));
            Notify(nameof(CanDeleteSelectedArrangement));
            return true;
        }

        private static double DefaultX(int index) => 20 + (index % 4) * 195;
        private static double DefaultY(int index) => 20 + (index / 4) * 85;

        private ClubArrangement CreateDefaultArrangement(string name)
        {
            var arrangement = new ClubArrangement(name);
            for (int i = 0; i < VisualizedTracks.Count; i++)
            {
                var track = VisualizedTracks[i].track;
                arrangement.Placements.Add(new ClubPlacement(
                    track.VisualizationId, DefaultX(i), DefaultY(i), 0));
            }
            return arrangement;
        }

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
                    double x = DefaultX(index);
                    double y = DefaultY(index);
                    vm.PositionX = x;
                    vm.PositionY = y;

                    foreach (var arrangement in Arrangements.Where(a => !a.IsLegacy))
                    {
                        if (!arrangement.Placements.Any(p => p.TrackId == vm.track.VisualizationId))
                            arrangement.Placements.Add(new ClubPlacement(vm.track.VisualizationId, x, y, 0));
                    }
                }
            }

        }

        private void OnArrangementsChanged()
        {
            if (_baseArrangement != null && !Arrangements.Contains(_baseArrangement))
                _baseArrangement = Arrangements.FirstOrDefault(a => !a.IsLegacy);

            if (_selectedArrangement != null && !Arrangements.Contains(_selectedArrangement))
            {
                SetSelectedArrangement(_baseArrangement ?? Arrangements.FirstOrDefault());
                ApplyArrangementForTime();
            }
            Notify(nameof(Arrangements));
            Notify(nameof(CanDeleteSelectedArrangement));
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

        private void OnPlaybackStateChanged()
        {
            if (sequencer.Playback.IsPlaying)
                ApplyArrangementForTime();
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
                ? (_baseArrangement ?? Arrangements.FirstOrDefault(a => a.IsLegacy))
                : Arrangements.FirstOrDefault(a => a.Id == activeEvent.ArrangementId);

            SetSelectedArrangement(arrangement);
            ApplyArrangement(arrangement);
        }

        private void ApplyArrangement(ClubArrangement arrangement)
        {
            if (_displayedArrangement == arrangement)
                return;

            _displayedArrangement = arrangement;
            if (arrangement == null || arrangement.IsLegacy)
                return;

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
            // Positions are in unscaled canvas coordinates. They may be negative
            // when the user pans the view and places a club beyond the original origin.
            vm.PositionX = x;
            vm.PositionY = y;
            ClubPlacement placement = GetOrCreatePlacement(vm);
            if (placement != null)
            {
                placement.X = vm.PositionX;
                placement.Y = vm.PositionY;
            }
        }

        public void RotateTrack(VisualizedTrackViewModel vm, double delta)
        {
            SetTrackRotation(vm, vm.Rotation + delta);
        }

        public void RotateTrackToNextSnap(VisualizedTrackViewModel vm, int direction)
        {
            if (vm == null || direction == 0)
                return;

            double current = (vm.Rotation % 360 + 360) % 360;
            double target;
            const double step = 45;
            const double epsilon = 0.000001;

            if (direction > 0)
                target = (Math.Floor((current + epsilon) / step) + 1) * step;
            else
                target = (Math.Ceiling((current - epsilon) / step) - 1) * step;

            SetTrackRotation(vm, target);
        }

        private void SetTrackRotation(VisualizedTrackViewModel vm, double rotation)
        {
            if (vm == null)
                return;

            rotation = (rotation % 360 + 360) % 360;
            vm.Rotation = rotation;
            ClubPlacement placement = GetOrCreatePlacement(vm);
            if (placement != null)
                placement.Rotation = vm.Rotation;
        }

        public void CreateArrangement()
        {
            int number = 1;
            string name;
            do
            {
                name = "Arrangement " + number++;
            }
            while (Arrangements.Any(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase)));

            var arrangement = CreateDefaultArrangement(name);
            Arrangements.Insert(Arrangements.Count(a => !a.IsLegacy), arrangement);
            SelectedArrangement = arrangement;
        }

        public void DeleteSelectedArrangement()
        {
            if (SelectedArrangement == null || SelectedArrangement.IsLegacy)
                return;

            Guid id = SelectedArrangement.Id;
            ClubArrangement defaultArrangement = Arrangements.FirstOrDefault(a => a.IsLegacy);
            for (int i = ArrangementEvents.Count - 1; i >= 0; i--)
            {
                if (ArrangementEvents[i].ArrangementId != id)
                    continue;

                if (Math.Abs(ArrangementEvents[i].Time) < 0.001f && defaultArrangement != null)
                    ArrangementEvents[i].ArrangementId = defaultArrangement.Id;
                else
                    ArrangementEvents.RemoveAt(i);
            }

            Arrangements.Remove(SelectedArrangement);
            SelectedArrangement = Arrangements.FirstOrDefault();
        }

        public void AddEventAtCursor(ClubArrangement arrangement)
        {
            if (arrangement == null || !Arrangements.Contains(arrangement))
                return;

            // The permanent start event can be reassigned, but never moved or deleted.
            if (sequencer.CursorPosition < 0.001f)
            {
                ArrangementEvent startEvent = ArrangementEvents
                    .FirstOrDefault(e => Math.Abs(e.Time) < 0.001f);
                if (startEvent != null)
                {
                    startEvent.ArrangementId = arrangement.Id;
                    SelectedEvent = startEvent;
                    ApplyArrangementForTime();
                }
                return;
            }

            var newEvent = new ArrangementEvent(sequencer.CursorPosition, arrangement.Id);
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
            if (SelectedEvent == null || IsLegacyStartEvent(SelectedEvent))
                return;
            ArrangementEvents.Remove(SelectedEvent);
            SelectedEvent = null;
            ApplyArrangementForTime();
        }

        public void DeleteEvent(ArrangementEventViewModel eventViewModel)
        {
            if (eventViewModel == null || IsLegacyStartEvent(eventViewModel.GetModel()))
                return;
            ArrangementEvents.Remove(eventViewModel.GetModel());
            ApplyArrangementForTime();
        }

        public void NavigateToEvent(ArrangementEventViewModel eventViewModel)
        {
            if (eventViewModel != null && sequencer != null)
                sequencer.CursorPosition = eventViewModel.TimeSeconds;
        }

        public void SetEventArrangement(ArrangementEventViewModel eventViewModel, ClubArrangement arrangement)
        {
            if (eventViewModel == null || arrangement == null)
                return;

            eventViewModel.SetArrangement(arrangement.Id);
            ApplyArrangementForTime();
        }

        private static bool IsLegacyStartEvent(ArrangementEvent arrangementEvent)
        {
            // The event is fixed at time zero regardless of its assigned arrangement.
            return arrangementEvent != null && Math.Abs(arrangementEvent.Time) < 0.001f;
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
