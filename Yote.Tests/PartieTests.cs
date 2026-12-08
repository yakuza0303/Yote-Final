using System;
using System.Collections.Generic;
using System.Text;
using Yote.Moteur;

namespace Yote.Tests
{
    [TestClass]
    public class PartieTests
    {
        [TestMethod]
        public void VictoireParBlocage()
        {
            Partie partie = new Partie("Ali", "Moussa");

            // Placer les 12 pions blancs
            for (int ligne = 0; ligne < 2; ligne++)
            {
                for (int colonne = 0; colonne < 6; colonne++)
                {
                    partie.Plateau.PlacerPion(new Position(ligne, colonne), Couleur.Blanc);
                }
            }

            // Placer 11 pions noirs
            for (int ligne = 2; ligne < 4; ligne++)
            {
                for (int colonne = 0; colonne < 6; colonne++)
                {
                    if (ligne != 3 || colonne != 0)
                    {
                        partie.Plateau.PlacerPion(new Position(ligne, colonne), Couleur.Noir);
                    }
                }
            }

            // Placer le dernier pion noir
            partie.Plateau.PlacerPion(new Position(4, 0), Couleur.Noir);

            // Vider les réserves des deux joueurs
            for (int i = 0; i < 12; i++)
            {
                partie.JoueurNoir.RetirerPionReserve();
                partie.JoueurBlanc.RetirerPionReserve();
            }

            // Effectuer le déplacement qui bloque le joueur blanc
            Coup coup = new Coup(TypeCoup.Deplacement, new Position(4, 0), new Position(3, 0));

            bool reussi = partie.Jouer(coup);

            // Vérifier la victoire du joueur noir
            Assert.IsTrue(reussi);
            Assert.IsNotNull(partie.Resultat);
            Assert.AreEqual(Couleur.Noir, partie.Resultat.Gagnant);
            Assert.AreEqual(MotifDeFin.Blocage, partie.Resultat.Motif);
        }

        [TestMethod]
        public void MatchNulApres40ToursSansCapture()
        {
            Partie partie = new Partie("Ali", "Moussa");

            // Définir les positions
            Position noirA = new Position(0, 0);
            Position noirB = new Position(0, 1);

            Position blancA = new Position(4, 5);
            Position blancB = new Position(4, 4);

            // Placer un pion pour chaque joueur
            Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Placement, null, noirA)));
            Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Placement, null, blancA)));

            // Effectuer 38 déplacements sans capture
            for (int i = 0; i < 19; i++)
            {
                if (i % 2 == 0)
                {
                    Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Deplacement, noirA, noirB)));
                    Assert.IsNull(partie.Resultat);

                    Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Deplacement, blancA, blancB)));
                }
                else
                {
                    Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Deplacement, noirB, noirA)));
                    Assert.IsNull(partie.Resultat);

                    Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Deplacement, blancB, blancA)));
                }

                // Vérifier que la partie continue avant le 40e tour
                if (i < 18)
                {
                    Assert.IsNull(partie.Resultat);
                }
            }

            // Vérifier le match nul après 40 tours au total
            Assert.IsNotNull(partie.Resultat);
            Assert.IsNull(partie.Resultat.Gagnant);
            Assert.AreEqual(MotifDeFin.SansCapture, partie.Resultat.Motif);
        }

        [TestMethod]
        public void CaptureReinitialiseCompteurSansCapture()
        {
            Partie partie = new Partie("Ali", "Moussa");

            // Définir les positions
            Position noirA = new Position(0, 0);
            Position noirB = new Position(0, 1);

            Position blancA = new Position(4, 5);
            Position blancB = new Position(4, 4);

            Position departCapture = new Position(2, 1);
            Position pionCapture = new Position(2, 2);
            Position arriveeCapture = new Position(2, 3);

            // Placer les pions
            partie.Plateau.PlacerPion(noirA, Couleur.Noir);
            partie.Plateau.PlacerPion(departCapture, Couleur.Noir);

            partie.Plateau.PlacerPion(blancA, Couleur.Blanc);
            partie.Plateau.PlacerPion(pionCapture, Couleur.Blanc);

            // Ajuster les réserves
            for (int i = 0; i < 2; i++)
            {
                partie.JoueurNoir.RetirerPionReserve();
                partie.JoueurBlanc.RetirerPionReserve();
            }

            // Effectuer 38 tours sans capture
            for (int i = 0; i < 19; i++)
            {
                if (i % 2 == 0)
                {
                    Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Deplacement, noirA, noirB)));
                    Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Deplacement, blancA, blancB)));
                }
                else
                {
                    Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Deplacement, noirB, noirA)));
                    Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Deplacement, blancB, blancA)));
                }
            }

            // Effectuer une capture
            Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Capture, departCapture, arriveeCapture)));

            // Retirer un deuxième pion adverse de la réserve
            Assert.IsTrue(partie.RetirerPionAdverseDeLaReserve());

            // Effectuer deux nouveaux déplacements
            Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Deplacement, blancB, blancA)));
            Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Deplacement, noirB, noirA)));

            // Vérifier que la partie continue
            Assert.IsNull(partie.Resultat);
        }

        [TestMethod]
        public void ImpossibleDeJouerAvantRetraitSupplementaire()
        {
            Partie partie = new Partie("Ali", "Moussa");

            // Préparer les positions
            Position depart = new Position(2, 1);
            Position pionAdverse = new Position(2, 2);
            Position arrivee = new Position(2, 3);

            // Placer les pions
            partie.Plateau.PlacerPion(depart, Couleur.Noir);
            partie.Plateau.PlacerPion(pionAdverse, Couleur.Blanc);

            // Ajuster les réserves
            partie.JoueurNoir.RetirerPionReserve();
            partie.JoueurBlanc.RetirerPionReserve();

            // Effectuer une capture
            Coup capture = new Coup(TypeCoup.Capture, depart, arrivee);
            Assert.IsTrue(partie.Jouer(capture));

            // Vérifier qu'un retrait supplémentaire est attendu
            Assert.IsTrue(partie.RetraitJoueurAdverseEnAttente);

            // Essayer de jouer un autre coup
            Coup placement = new Coup(TypeCoup.Placement, null, new Position(0, 0));
            Assert.IsFalse(partie.Jouer(placement));

            // Vérifier que le joueur actif ne change pas
            Assert.AreEqual(Couleur.Noir, partie.JoueurActif.Couleur);

            // Terminer le retrait supplémentaire
            Assert.IsTrue(partie.RetirerPionAdverseDeLaReserve());

            // Vérifier que le tour passe au joueur blanc
            Assert.IsFalse(partie.RetraitJoueurAdverseEnAttente);
            Assert.AreEqual(Couleur.Blanc, partie.JoueurActif.Couleur);
        }

        [TestMethod]
        public void ImpossibleRetirerSonProprePion()
        {
            Partie partie = new Partie("Ali", "Moussa");

            Position depart = new Position(2, 1);
            Position pionAdverse = new Position(2, 2);
            Position arrivee = new Position(2, 3);
            Position pionNoir = new Position(0, 0);

            // Placer les pions nécessaires
            partie.Plateau.PlacerPion(depart, Couleur.Noir);
            partie.Plateau.PlacerPion(pionNoir, Couleur.Noir);
            partie.Plateau.PlacerPion(pionAdverse, Couleur.Blanc);

            // Ajuster les réserves
            partie.JoueurNoir.RetirerPionReserve();
            partie.JoueurNoir.RetirerPionReserve();
            partie.JoueurBlanc.RetirerPionReserve();

            // Effectuer la capture
            Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Capture, depart, arrivee)));

            // Essayer de retirer un pion noir
            bool reussi = partie.RetirerPionAdverseDuPlateau(pionNoir);

            // Vérifier que le retrait est refusé
            Assert.IsFalse(reussi);
            Assert.AreEqual(Couleur.Noir, partie.Plateau.Occupant(pionNoir));

            // Le retrait supplémentaire reste obligatoire
            Assert.IsTrue(partie.RetraitJoueurAdverseEnAttente);
            Assert.AreEqual(Couleur.Noir, partie.JoueurActif.Couleur);
        }

        [TestMethod]
        public void RetraitSupplementaireDuPlateauTermineTour()
        {
            Partie partie = new Partie("Ali", "Moussa");

            Position depart = new Position(2, 1);
            Position pionCapture = new Position(2, 2);
            Position arrivee = new Position(2, 3);
            Position deuxiemePionAdverse = new Position(0, 0);

            // Placer les pions
            partie.Plateau.PlacerPion(depart, Couleur.Noir);
            partie.Plateau.PlacerPion(pionCapture, Couleur.Blanc);
            partie.Plateau.PlacerPion(deuxiemePionAdverse, Couleur.Blanc);

            // Ajuster les réserves
            partie.JoueurNoir.RetirerPionReserve();
            partie.JoueurBlanc.RetirerPionReserve();
            partie.JoueurBlanc.RetirerPionReserve();

            // Effectuer une capture
            Assert.IsTrue(partie.Jouer(new Coup(TypeCoup.Capture, depart, arrivee)));

            // Retirer le deuxième pion blanc du plateau
            bool reussi = partie.RetirerPionAdverseDuPlateau(deuxiemePionAdverse);

            // Vérifier que le retrait est effectué
            Assert.IsTrue(reussi);
            Assert.IsTrue(partie.Plateau.EstLibre(deuxiemePionAdverse));

            // Vérifier que le tour est terminé
            Assert.IsFalse(partie.RetraitJoueurAdverseEnAttente);
            Assert.AreEqual(Couleur.Blanc, partie.JoueurActif.Couleur);
        }

        [TestMethod]
        public void CaptureDernierPionAdverseTerminePartie()
        {
            Partie partie = new Partie("Ali", "Moussa");

            Position depart = new Position(2, 1);
            Position pionAdverse = new Position(2, 2);
            Position arrivee = new Position(2, 3);

            // Placer les derniers pions
            partie.Plateau.PlacerPion(depart, Couleur.Noir);
            partie.Plateau.PlacerPion(pionAdverse, Couleur.Blanc);

            // Ajuster la réserve noire
            partie.JoueurNoir.RetirerPionReserve();

            // Vider entièrement la réserve blanche
            for (int i = 0; i < 12; i++)
            {
                partie.JoueurBlanc.RetirerPionReserve();
            }

            // Capturer le dernier pion blanc
            bool reussi = partie.Jouer(new Coup(TypeCoup.Capture, depart, arrivee));

            // Vérifier que la capture réussit
            Assert.IsTrue(reussi);

            // Aucun deuxième retrait n'est nécessaire
            Assert.IsFalse(partie.RetraitJoueurAdverseEnAttente);

            // Vérifier la victoire par élimination
            Assert.IsNotNull(partie.Resultat);
            Assert.AreEqual(Couleur.Noir, partie.Resultat.Gagnant);
            Assert.AreEqual(MotifDeFin.Elimination, partie.Resultat.Motif);
        }

        [TestMethod]
        public void CaptureInvalideNeModifiePasPartie()
        {
            Partie partie = new Partie("Ali", "Moussa");

            Position depart = new Position(2, 1);
            Position pionAdverse = new Position(2, 2);
            Position arriveeInvalide = new Position(2, 4);

            // Placer les pions
            partie.Plateau.PlacerPion(depart, Couleur.Noir);
            partie.Plateau.PlacerPion(pionAdverse, Couleur.Blanc);

            // Essayer de sauter trois cases
            Coup capture = new Coup(TypeCoup.Capture, depart, arriveeInvalide);
            bool reussi = partie.Jouer(capture);

            // Vérifier que le coup est refusé
            Assert.IsFalse(reussi);

            // Vérifier que le plateau n'a pas changé
            Assert.AreEqual(Couleur.Noir, partie.Plateau.Occupant(depart));
            Assert.AreEqual(Couleur.Blanc, partie.Plateau.Occupant(pionAdverse));
            Assert.IsTrue(partie.Plateau.EstLibre(arriveeInvalide));

            // Vérifier que le joueur actif ne change pas
            Assert.AreEqual(Couleur.Noir, partie.JoueurActif.Couleur);
        }

        [TestMethod]
        public void ObservateurNotifieApresCoup()
        {
            Partie partie = new Partie("Ali", "Moussa");

            // Créer et abonner un observateur
            ObservateurTest observateur = new ObservateurTest();

            partie.AbonnerObservateur(observateur);

            // Effectuer un placement légal
            Coup coup = new Coup(TypeCoup.Placement, null, new Position(0, 0));

            bool reussi = partie.Jouer(coup);

            // Vérifier que le coup a réussi
            Assert.IsTrue(reussi);

            // Vérifier que l'observateur a reçu une notification
            Assert.AreEqual(1, observateur.NombreNotifications);
        }

    }
}
