namespace Yote.Api
{
    public class DemandeCoup
    {
        public string Type { get; set; } = "";
        public DemandePosition? Depart { get; set; }
        public DemandePosition? Arrivee { get; set; }
    }
}
