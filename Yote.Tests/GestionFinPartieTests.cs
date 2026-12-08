using System;
using System.Collections.Generic;
using System.Text;
using Yote.Moteur;

namespace Yote.Tests
{
    [TestClass]
    public class GestionFinPartieTests
    {
        [TestMethod]
        public void JoueurSansCoupsPossiblesEstBloque()
        {
            Plateau plateau = new Plateau();
            Joueur joueurNoir = new Joueur("Ali", Couleur.Noir);
            ReglesYote regles = new ReglesYote();
            GestionFinPartie gestionFinPartie = new GestionFinPartie();

            // Placer les pions noirs sur les deux premières lignes
            // et les pions blancs sur les deux suivantes
            for (int ligne = 0; ligne < 4; ligne++)
            {
                for (int colonne = 0; colonne < 6; colonne++)
                {
                    Position position = new Position(ligne, colonne);

                    if (ligne < 2)
                    {
                        plateau.PlacerPion(position, Couleur.Noir);
                    }
                    else
                    {
                        plateau.PlacerPion(position, Couleur.Blanc);
                    }
                }
            }

            // Vider la réserve du joueur noir
            for (int i = 0; i < 12; i++)
            {
                joueurNoir.RetirerPionReserve();
            }

            // Vérifier que le joueur noir est bloqué
            bool resultat = gestionFinPartie.EstBloque(plateau, joueurNoir, regles);

            Assert.IsTrue(resultat);
        }

        [TestMethod]
        public void JoueurAvecReserveEtCaseLibreNestPasBloque()
        {
            Plateau plateau = new Plateau();
            Joueur joueur = new Joueur("Ali", Couleur.Noir);
            ReglesYote regles = new ReglesYote();
            GestionFinPartie gestionFinPartie = new GestionFinPartie();

            // Le plateau est vide et le joueur possède une réserve
            // Il peut donc encore placer un pion
            bool resultat = gestionFinPartie.EstBloque(plateau, joueur, regles);

            Assert.IsFalse(resultat);
        }

        [TestMethod]
        public void VictoireAuTempsAvecPlusDePions()
        {
            Plateau plateau = new Plateau();
            Joueur joueurNoir = new Joueur("Ali", Couleur.Noir);
            Joueur joueurBlanc = new Joueur("Moussa", Couleur.Blanc);
            GestionFinPartie gestionFinPartie = new GestionFinPartie();

            // Retirer deux pions de la réserve blanche
            joueurBlanc.RetirerPionReserve();
            joueurBlanc.RetirerPionReserve();

            // Simuler la fin des 10 minutes
            TimeSpan duree = TimeSpan.FromMinutes(10);

            // Déterminer le résultat
            ResultatPartie? resultat = gestionFinPartie.DeterminerResultatFinTemps(plateau, joueurNoir, joueurBlanc, duree);

            // Vérifier la victoire du joueur noir
            Assert.IsNotNull(resultat);
            Assert.AreEqual(Couleur.Noir, resultat.Gagnant);
            Assert.AreEqual(MotifDeFin.TempsEcoule, resultat.Motif);
        }

        [TestMethod]
        public void MatchNulFinTempsSiEgalite()
        {
            Plateau plateau = new Plateau();
            Joueur joueurNoir = new Joueur("Ali", Couleur.Noir);
            Joueur joueurBlanc = new Joueur("Moussa", Couleur.Blanc);
            GestionFinPartie gestionFinPartie = new GestionFinPartie();

            // Les deux joueurs possèdent 12 pions

            // Simuler la fin des 10 minutes
            TimeSpan duree = TimeSpan.FromMinutes(10);

            // Déterminer le résultat
            ResultatPartie? resultat = gestionFinPartie.DeterminerResultatFinTemps(plateau, joueurNoir, joueurBlanc, duree);

            // Vérifier le match nul
            Assert.IsNotNull(resultat);
            Assert.IsNull(resultat.Gagnant);
            Assert.AreEqual(MotifDeFin.TempsEcoule, resultat.Motif);
        }

        [TestMethod]
        public void PartieContinueAvantFinTemps()
        {
            Plateau plateau = new Plateau();
            Joueur joueurNoir = new Joueur("Ali", Couleur.Noir);
            Joueur joueurBlanc = new Joueur("Moussa", Couleur.Blanc);
            GestionFinPartie gestionFinPartie = new GestionFinPartie();

            // Simuler une durée de 9 minutes
            TimeSpan duree = TimeSpan.FromMinutes(9);

            // Déterminer le résultat
            ResultatPartie? resultat = gestionFinPartie.DeterminerResultatFinTemps(plateau, joueurNoir, joueurBlanc, duree);

            // Vérifier que la partie continue
            Assert.IsNull(resultat);
        }
    }
}
