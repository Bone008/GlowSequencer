using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace GlowSequencer.Model
{
    /// <summary>
    /// A visual-only arrangement of clubs. It does not affect tracks or LED sequence data.
    /// </summary>
    public class ClubArrangement : Observable
    {
        private string _name;

        public static readonly Guid LegacyArrangementId = new Guid("00000000-0000-0000-0000-000000000001");

        public Guid Id { get; private set; }
        public bool IsLegacy => Id == LegacyArrangementId;
        public string Name
        {
            get { return _name; }
            set
            {
                if (!IsLegacy)
                    SetProperty(ref _name, value);
            }
        }
        public ObservableCollection<ClubPlacement> Placements { get; private set; }

        public ClubArrangement(string name)
        {
            Id = Guid.NewGuid();
            Name = name;
            Placements = new ObservableCollection<ClubPlacement>();
        }

        public static ClubArrangement CreateLegacy()
        {
            return new ClubArrangement(LegacyArrangementId, "Default");
        }

        private ClubArrangement(Guid id, string name)
        {
            Id = id;
            _name = name;
            Placements = new ObservableCollection<ClubPlacement>();
        }

        public XElement ToXML()
        {
            return new XElement("arrangement",
                new XAttribute("id", Id.ToString("D")),
                new XAttribute("name", Name ?? ""),
                new XElement("clubs", Placements.Select(p => p.ToXML()))
            );
        }

        public static ClubArrangement FromXML(XElement element)
        {
            Guid id;
            if (!Guid.TryParse((string)element.Attribute("id"), out id))
                id = Guid.NewGuid();

            var arrangementName = id == LegacyArrangementId
                ? "Default"
                : (string)element.Attribute("name") ?? "Arrangement";
            var result = new ClubArrangement(id, arrangementName);
            foreach (var placement in element.Element("clubs")?.Elements("club") ?? Enumerable.Empty<XElement>())
            {
                var parsedPlacement = ClubPlacement.FromXML(placement);
                if (parsedPlacement != null)
                    result.Placements.Add(parsedPlacement);
            }
            return result;
        }
    }

    /// <summary>A club's visual position and rotation within one arrangement.</summary>
    public class ClubPlacement : Observable
    {
        public Guid TrackId { get; private set; }

        private double _x;
        private double _y;
        private double _rotation;

        public double X { get { return _x; } set { SetProperty(ref _x, value); } }
        public double Y { get { return _y; } set { SetProperty(ref _y, value); } }
        public double Rotation { get { return _rotation; } set { SetProperty(ref _rotation, value); } }

        public ClubPlacement(Guid trackId, double x, double y, double rotation = 0)
        {
            TrackId = trackId;
            X = x;
            Y = y;
            Rotation = rotation;
        }

        public XElement ToXML()
        {
            return new XElement("club",
                new XAttribute("track", TrackId.ToString("D")),
                new XAttribute("x", X.ToString("R", CultureInfo.InvariantCulture)),
                new XAttribute("y", Y.ToString("R", CultureInfo.InvariantCulture)),
                new XAttribute("rotation", Rotation.ToString("R", CultureInfo.InvariantCulture))
            );
        }

        public static ClubPlacement FromXML(XElement element)
        {
            Guid trackId;
            if (!Guid.TryParse((string)element.Attribute("track"), out trackId))
                return null;

            double x, y, rotation;
            if (!double.TryParse((string)element.Attribute("x"), NumberStyles.Float, CultureInfo.InvariantCulture, out x)) x = 0;
            if (!double.TryParse((string)element.Attribute("y"), NumberStyles.Float, CultureInfo.InvariantCulture, out y)) y = 0;
            if (!double.TryParse((string)element.Attribute("rotation"), NumberStyles.Float, CultureInfo.InvariantCulture, out rotation)) rotation = 0;

            return new ClubPlacement(trackId, x, y, rotation);
        }
    }

    /// <summary>A scheduled switch to a named visual arrangement at an absolute music time.</summary>
    public class ArrangementEvent : Observable
    {
        private float _time;
        private Guid _arrangementId;

        public float Time { get { return _time; } set { SetProperty(ref _time, Math.Max(0, value)); } }
        public Guid ArrangementId { get { return _arrangementId; } set { SetProperty(ref _arrangementId, value); } }

        public ArrangementEvent(float time, Guid arrangementId)
        {
            Time = time;
            ArrangementId = arrangementId;
        }

        public XElement ToXML()
        {
            return new XElement("event",
                new XAttribute("time", Time.ToString("R", CultureInfo.InvariantCulture)),
                new XAttribute("arrangement", ArrangementId.ToString("D"))
            );
        }

        public static ArrangementEvent FromXML(XElement element)
        {
            float time;
            Guid arrangementId;
            if (!float.TryParse((string)element.Attribute("time"), NumberStyles.Float, CultureInfo.InvariantCulture, out time)) time = 0;
            if (!Guid.TryParse((string)element.Attribute("arrangement"), out arrangementId)) return null;
            return new ArrangementEvent(time, arrangementId);
        }
    }
}
