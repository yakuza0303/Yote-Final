using System;
using System.Collections.Generic;
using System.Text;

namespace Yote.Moteur
{
    public class GestionFinPartie
    {
        private readonly TimeSpan tempsLimite = TimeSpan.FromMinutes(10);

        public int CompterPionsRestants(Plateau plateau, Joueur joueur)
        {
            int pionsSurPlateau = plateau.CompterPions(joueur.Couleur);
            int pionsEnReserve = joueur.PionsEnReserve;

            return pionsSurPlateau + pionsEnReserve;
        }

        public bool EstElimine(Plateau plateau, Joueur joueur)
        {
            return CompterPionsRestants(plateau, joueur) == 0;
        }

        public bool EstBloque(Plateau plateau, Joueur joueur, ReglesYote regles)
        {
            return regles.ObtenirCoupsLegaux(plateau, joueur).Count == 0;
        }

        public bool EstMatchNulSansCapture(int toursSansCapture)
        {
            return toursSansCapture >= 40;
        }

        public TimeSpan CalculerTempsRestant(DateTime debutPartie)
        {
            TimeSpan dureeEcoulee = DateTime.UtcNow - debutPartie;
            TimeSpan tempsRestant = tempsLimite - dureeEcoulee;

            if (tempsRestant < TimeSpan.Zero)
            {
                return TimeSpan.Zero;
            }

            return tempsRestant;
        }

        public ResultatPartie? DeterminerResultatFinTemps(Plateau plateau, Joueur joueurNoir, Joueur joueurBlanc, TimeSpan duree)
        {
            if (duree < tempsLimite)
            {
                return null;
            }

            int pionsNoirs = CompterPionsRestants(plateau, joueurNoir);
            int pionsBlancs = CompterPionsRestants(plateau, joueurBlanc);

            Couleur? gagnant = null;

            if (pionsNoirs > pionsBlancs)
            {
                gagnant = Couleur.Noir;
            }
            else if (pionsBlancs > pionsNoirs)
            {
                gagnant = Couleur.Blanc;
            }

            return new ResultatPartie(gagnant, MotifDeFin.TempsEcoule, duree);
        }

        public ResultatPartie? DeterminerResultat(Plateau plateau, Joueur joueurActif, Joueur adversaire, ReglesYote regles, int toursSansCapture, TimeSpan duree)
        {
            if (EstElimine(plateau, adversaire))
            {
                return new ResultatPartie(joueurActif.Couleur, MotifDeFin.Elimination, duree);
            }

            if (EstBloque(plateau, adversaire, regles))
            {
                return new ResultatPartie(joueurActif.Couleur, MotifDeFin.Blocage, duree);
            }

            if (EstMatchNulSansCapture(toursSansCapture))
            {
                return new ResultatPartie(null, MotifDeFin.SansCapture, duree);
            }

            return null;
        }
    }
}
