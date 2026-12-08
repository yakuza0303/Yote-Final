using System;
using System.Collections.Generic;
using System.Text;

namespace Yote.Moteur
{
    public class GestionObservateurs
    {
        private readonly List<IObservateurPartie> observateurs = new List<IObservateurPartie>();

        public void Abonner(IObservateurPartie observateur)
        {
            // Éviter les abonnements en double
            if (!observateurs.Contains(observateur))
            {
                observateurs.Add(observateur);
            }
        }

        public void Desabonner(IObservateurPartie observateur)
        {
            // Retirer l'observateur de la liste
            observateurs.Remove(observateur);
        }

        public void Notifier(Partie partie)
        {
            // Prévenir tous les observateurs abonnés
            foreach (IObservateurPartie observateur in observateurs)
            {
                observateur.Actualiser(partie);
            }
        }
    }
}
