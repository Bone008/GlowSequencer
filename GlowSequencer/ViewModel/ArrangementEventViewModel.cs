using GlowSequencer.Model;
using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace GlowSequencer.ViewModel
{
    /// <summary>Timeline representation of a visual arrangement change.</summary>
    public class ArrangementEventViewModel : Observable
    {
        private readonly SequencerViewModel sequencer;
        private readonly ArrangementEvent model;

        public float TimeSeconds { get { return model.Time; } set { model.Time = value; } }
        public Guid ArrangementId { get { return model.ArrangementId; } }
        public string ArrangementName
        {
            get
            {
                var arrangement = sequencer.GetModel().ClubArrangements
                    .FirstOrDefault(a => a.Id == model.ArrangementId);
                if (arrangement != null)
                    return arrangement.Name;
                if (model.ArrangementId == ClubArrangement.LegacyArrangementId)
                    return "Default";
                return "Unknown arrangement";
            }
        }
        // The marker graphic is 16 px wide. Offset it by half its width so its
        // vertical line is centred on the exact event time.
        public double DisplayOffset => TimeSeconds * sequencer.TimePixelScale - 8;

        public ArrangementEventViewModel(SequencerViewModel sequencer, ArrangementEvent model)
        {
            this.sequencer = sequencer;
            this.model = model;
            ForwardPropertyEvents(nameof(model.Time), model, nameof(TimeSeconds), nameof(DisplayOffset));
            ForwardPropertyEvents(nameof(sequencer.TimePixelScale), sequencer, nameof(DisplayOffset));
            ForwardPropertyEvents(nameof(model.ArrangementId), model, nameof(ArrangementId), nameof(ArrangementName));
            sequencer.GetModel().ClubArrangements.CollectionChanged += OnArrangementsChanged;
            foreach (var arrangement in sequencer.GetModel().ClubArrangements)
                arrangement.PropertyChanged += OnArrangementPropertyChanged;
        }

        private void OnArrangementsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
                foreach (ClubArrangement arrangement in e.NewItems)
                    arrangement.PropertyChanged += OnArrangementPropertyChanged;

            Notify(nameof(ArrangementName));
        }

        private void OnArrangementPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ClubArrangement.Name))
                Notify(nameof(ArrangementName));
        }

        public void SetArrangement(Guid arrangementId)
        {
            if (model.ArrangementId == arrangementId)
                return;

            model.ArrangementId = arrangementId;
            Notify(nameof(ArrangementName));
        }

        public ArrangementEvent GetModel() => model;
    }
}