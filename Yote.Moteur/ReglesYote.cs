using System;
using System.Collections.Generic;
using System.Text;

namespace Yote.Moteur
{
    public class ReglesYote
    {
        public bool EstPlacementLegal(Plateau plateau, Joueur joueur, Position position)
        {
            return joueur.PionsEnReserve > 0
                && plateau.EstLibre(position);
        }


        public bool EstDeplacementLegal(Plateau plateau, Joueur joueur, Position depart, Position arrivee)
        {
            if (!plateau.EstDansPlateau(depart) || !plateau.EstLibre(arrivee))
            {
                return false;
            }

            if (plateau.Occupant(depart) != joueur.Couleur)
            {
                return false;
            }

            int differenceLigne = Math.Abs(arrivee.Ligne - depart.Ligne);
            int differenceColonne = Math.Abs(arrivee.Colonne - depart.Colonne);

            bool horizontal = differenceLigne == 0 && differenceColonne == 1;
            bool vertical = differenceLigne == 1 && differenceColonne == 0;

            return horizontal || vertical;
        }


        public bool EstCaptureLegale(Plateau plateau, Joueur joueur, Position depart, Position arrivee)
        {
            if (!plateau.EstDansPlateau(depart) || !plateau.EstLibre(arrivee))
            {
                return false;
            }

            if (plateau.Occupant(depart) != joueur.Couleur)
            {
                return false;
            }

            int differenceLigne = Math.Abs(arrivee.Ligne - depart.Ligne);
            int differenceColonne = Math.Abs(arrivee.Colonne - depart.Colonne);

            bool horizontal = differenceLigne == 0 && differenceColonne == 2;
            bool vertical = differenceLigne == 2 && differenceColonne == 0;

            if (!horizontal && !vertical)
            {
                return false;
            }

            int ligneCapture = (depart.Ligne + arrivee.Ligne) / 2;
            int colonneCapture = (depart.Colonne + arrivee.Colonne) / 2;

            Position positionCapture = new Position(ligneCapture, colonneCapture);

            Couleur couleurAdverse = joueur.Couleur == Couleur.Noir
                ? Couleur.Blanc
                : Couleur.Noir;

            return plateau.Occupant(positionCapture) == couleurAdverse;
        }


        public IReadOnlyList<Coup> ObtenirCoupsLegaux(Plateau plateau, Joueur joueur)
        {
            List<Coup> coups = new List<Coup>();

            for (int ligne = 0; ligne < 5; ligne++)
            {
                for (int colonne = 0; colonne < 6; colonne++)
                {
                    Position arrivee = new Position(ligne, colonne);

                    if (EstPlacementLegal(plateau, joueur, arrivee))
                    {
                        coups.Add(new Coup(TypeCoup.Placement, null, arrivee));
                    }

                    for (int ligneDepart = 0; ligneDepart < 5; ligneDepart++)
                    {
                        for (int colonneDepart = 0; colonneDepart < 6; colonneDepart++)
                        {
                            Position depart = new Position(ligneDepart, colonneDepart);

                            if (EstDeplacementLegal(plateau, joueur, depart, arrivee))
                            {
                                coups.Add(new Coup(TypeCoup.Deplacement, depart, arrivee));
                            }
                            else if (EstCaptureLegale(plateau, joueur, depart, arrivee))
                            {
                                coups.Add(new Coup(TypeCoup.Capture, depart, arrivee));
                            }
                        }
                    }
                }
            }

            return coups;
        }



    }
}
