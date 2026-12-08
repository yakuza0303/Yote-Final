using System;
using System.Collections.Generic;
using System.Text;
using Yote.Moteur;

namespace Yote.Tests
{
    [TestClass]
    public class ControleurOrdinateurTests
    {
        [TestMethod]
        public void OrdinateurEffectueCaptureEtTermineTour()
        {
            Partie partie = new Partie("Ordinateur", "Moi");

            // Créer un ordinateur qui privilégie les captures
            IStrategie strategie = new StrategieCapturePrioritaire();
            ControleurOrdinateur ordinateur = new ControleurOrdinateur(Couleur.Noir, strategie);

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

            // Faire jouer l'ordinateur
            bool reussi = ordinateur.JouerTour(partie);

            // Vérifier que la capture est effectuée
            Assert.IsTrue(reussi);
            Assert.IsTrue(partie.Plateau.EstLibre(depart));
            Assert.IsTrue(partie.Plateau.EstLibre(pionAdverse));
            Assert.AreEqual(Couleur.Noir, partie.Plateau.Occupant(arrivee));

            // Vérifier le retrait supplémentaire de la réserve blanche
            Assert.AreEqual(10, partie.JoueurBlanc.PionsEnReserve);

            // Vérifier que le tour passe au joueur blanc
            Assert.IsFalse(partie.RetraitJoueurAdverseEnAttente);
            Assert.AreEqual(Couleur.Blanc, partie.JoueurActif.Couleur);
        }
    }
}
