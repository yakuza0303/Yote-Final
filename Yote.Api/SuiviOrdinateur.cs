using Yote.Moteur;

namespace Yote.Api
{
    public sealed class SuiviOrdinateur : IObservateurPartie
    {
        private readonly Action enregistrer;

        public SuiviOrdinateur(Action enregistrer)
        {
            this.enregistrer = enregistrer;
        }

        public void Actualiser(Partie partie)
        {
            enregistrer();
        }
    }
}
