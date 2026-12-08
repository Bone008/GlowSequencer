using GlowSequencer.Model;
using System;
using System.Linq;

namespace GlowSequencer.ViewModel
{
    /// <summary>Timeline representation of a visual arrangement change.</summary>
    public class ArrangementEventViewModel : Observable
    {
        private readonly SequencerViewModel sequencer;
        private readonly ArrangementEvent model;

        public float TimeSeconds { get { return model.Time; } set { model.Time = value; } }
        public Guid ArrangementId => model.ArrangementId;
        public string ArrangementName
        {
            get
            {
                var arrangement = sequencer.GetModel().ClubArrangements
                    .FirstOrDefault(a => a.Id == model.ArrangementId);
                return arrangement?.Name ?? "Unknown arrangement";
            }
        }
        public double DisplayOffset => TimeSeconds * sequencer.TimePixelScale;

        public ArrangementEventViewModel(SequencerViewModel sequencer, ArrangementEvent model)
        {
            this.sequencer = sequencer;
            this.model = model;
            ForwardPropertyEvents(nameof(model.Time), model, nameof(TimeSeconds), nameof(DisplayOffset));
            ForwardPropertyEvents(nameof(sequencer.TimePixelScale), sequencer, nameof(DisplayOffset));
            ForwardPropertyEvents(nameof(model.ArrangementId), model, nameof(ArrangementId), nameof(ArrangementName));
            sequencer.GetModel().ClubArrangements.CollectionChanged += (s, e) => Notify(nameof(ArrangementName));
            foreach (var arrangement in sequencer.GetModel().ClubArrangements)
                arrangement.PropertyChanged += (s, e) => { if (e.PropertyName == nameof(ClubArrangement.Name)) Notify(nameof(ArrangementName)); };
        }

        public ArrangementEvent GetModel() => model;
    }
}