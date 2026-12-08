using System;
using System.Collections.Generic;
using System.Text;

namespace Yote.Moteur
{

    public class EtatTourNormal : IEtatPartie
    {
        public bool Jouer(Partie partie, Coup coup)
        {
            bool reussi;

            if (coup.Type == TypeCoup.Placement)
            {
                reussi = JouerPlacement(partie, coup);
            }
            else if (coup.Type == TypeCoup.Deplacement)
            {
                reussi = JouerDeplacement(partie, coup);
            }
            else if (coup.Type == TypeCoup.Capture)
            {
                reussi = JouerCapture(partie, coup);
            }
            else
            {
                return false;
            }

            if (!reussi)
            {
                return false;
            }

            partie.EnregistrerCoup(coup.Type);

            // Après une capture, vérifier si un retrait est nécessaire
            if (coup.Type == TypeCoup.Capture && !partie.EstAdversaireElimine())
            {
                partie.ChangerEtat(new EtatRetraitSupplementaire());
            }
            else
            {
                partie.TerminerTour();
            }

            return true;
        }

        private bool JouerPlacement(Partie partie, Coup coup)
        {
            if (coup.Depart != null)
            {
                return false;
            }

            if (!partie.Regles.EstPlacementLegal(partie.Plateau, partie.JoueurActif, coup.Arrivee))
            {
                return false;
            }

            if (!partie.Plateau.PlacerPion(coup.Arrivee, partie.JoueurActif.Couleur))
            {
                return false;
            }

            partie.JoueurActif.RetirerPionReserve();

            return true;
        }

        private bool JouerDeplacement(Partie partie, Coup coup)
        {
            Position? depart = coup.Depart;

            if (depart == null)
            {
                return false;
            }

            if (!partie.Regles.EstDeplacementLegal(partie.Plateau, partie.JoueurActif, depart, coup.Arrivee))
            {
                return false;
            }

            return partie.Plateau.DeplacerPion(depart, coup.Arrivee);
        }

        private bool JouerCapture(Partie partie, Coup coup)
        {
            if (coup.Depart == null)
            {
                return false;
            }

            Position depart = coup.Depart;

            if (!partie.Regles.EstCaptureLegale(partie.Plateau, partie.JoueurActif, depart, coup.Arrivee))
            {
                return false;
            }

            // Calculer la position du pion capturé
            int ligneCapture = (depart.Ligne + coup.Arrivee.Ligne) / 2;
            int colonneCapture = (depart.Colonne + coup.Arrivee.Colonne) / 2;

            Position positionCapture = new Position(ligneCapture, colonneCapture);

            // Déplacer le pion puis retirer le pion adverse
            partie.Plateau.DeplacerPion(depart, coup.Arrivee);
            partie.Plateau.RetirerPion(positionCapture);

            return true;
        }

        public bool RetirerPionAdverseDuPlateau(Partie partie, Position position)
        {
            return false;
        }

        public bool RetirerPionAdverseDeLaReserve(Partie partie)
        {
            return false;
        }

    }
}
