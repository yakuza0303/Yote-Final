using System;
using System.Collections.Generic;
using System.Text;


namespace Yote.Moteur
{
    public class ControleurOrdinateur
    {
        private readonly IStrategie strategie;
        private readonly Couleur couleur;
        private readonly ReglesYote regles = new ReglesYote();

        public ControleurOrdinateur(Couleur couleur, IStrategie strategie)
        {
            this.couleur = couleur;
            this.strategie = strategie;
        }

        public bool JouerTour(Partie partie)
        {
            // Verifier que la partie continue et que c'est le tour de l'ordinateur
            if (partie.VerifierFinTemps() || partie.RetraitJoueurAdverseEnAttente || partie.JoueurActif.Couleur != couleur)
            {
                return false;
            }

            // Demander à la stratégie de choisir un coup
            Coup? coup = strategie.ChoisirCoup(partie.Plateau, partie.JoueurActif, regles);

            if (coup == null)
            {
                return false;
            }

            // Exécuter le coup
            if (!partie.Jouer(coup))
            {
                return false;
            }

            // Si aucun retrait supplémentaire n'est nécessaire, le tour est terminé
            if (!partie.RetraitJoueurAdverseEnAttente)
            {
                return true;
            }

            // Identifier le joueur adverse
            Joueur adversaire;

            if (couleur == Couleur.Noir)
            {
                adversaire = partie.JoueurBlanc;
            }
            else
            {
                adversaire = partie.JoueurNoir;
            }

            // Retirer un pion de la réserve adverse si possible
            if (adversaire.PionsEnReserve > 0)
            {
                return partie.RetirerPionAdverseDeLaReserve();
            }

            // Sinon, chercher un pion adverse sur le plateau
            for (int ligne = 0; ligne < 5; ligne++)
            {
                for (int colonne = 0; colonne < 6; colonne++)
                {
                    Position position = new Position(ligne, colonne);

                    if (partie.Plateau.Occupant(position) == adversaire.Couleur)
                    {
                        return partie.RetirerPionAdverseDuPlateau(position);
                    }
                }
            }

            return false;
        }
    }
}

