using System;
using System.Collections.Generic;
using System.Text;

namespace Yote.Moteur
{
    public class EtatRetraitSupplementaire : IEtatPartie
    {
        public bool Jouer(Partie partie, Coup coup)
        {
            return false;
        }

        public bool RetirerPionAdverseDuPlateau(Partie partie, Position position)
        {
            if (!partie.Plateau.EstDansPlateau(position))
            {
                return false;
            }

            Joueur adversaire = partie.ObtenirAdversaire();

            // Vérifier que le pion appartient à l'adversaire
            if (partie.Plateau.Occupant(position) != adversaire.Couleur)
            {
                return false;
            }

            // Retirer le pion adverse
            if (!partie.Plateau.RetirerPion(position))
            {
                return false;
            }

            // Terminer le retrait et le tour
            partie.TerminerRetraitSupplementaire();

            return true;
        }

        public bool RetirerPionAdverseDeLaReserve(Partie partie)
        {
            Joueur adversaire = partie.ObtenirAdversaire();

            // Vérifier que l'adversaire possède un pion en réserve
            if (!adversaire.RetirerPionReserve())
            {
                return false;
            }

            // Terminer le retrait et le tour
            partie.TerminerRetraitSupplementaire();

            return true;
        }
    }


}
