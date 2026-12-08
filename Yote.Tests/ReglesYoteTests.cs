using System;
using System.Collections.Generic;
using System.Text;
using Yote.Moteur;

namespace Yote.Tests
{
    [TestClass]
    public class ReglesYoteTests
    {
        [TestMethod]
        public void DeplacementDiagonalEstInterdit()
        {
            Plateau plateau = new Plateau();
            Joueur joueur = new Joueur("Moi", Couleur.Noir);
            ReglesYote regles = new ReglesYote();

            Position depart = new Position(2, 2);
            Position arrivee = new Position(3, 3);

            plateau.PlacerPion(depart, Couleur.Noir);

            bool resultat = regles.EstDeplacementLegal(plateau, joueur, depart, arrivee);

            Assert.IsFalse(resultat);
        }



        [TestMethod]
        public void CapturePionAdverseEstAutorisee()
        {
            Plateau plateau = new Plateau();
            Joueur joueur = new Joueur("Ali", Couleur.Noir);
            ReglesYote regles = new ReglesYote();

            Position depart = new Position(2, 1);
            Position positionCapture = new Position(2, 2);
            Position arrivee = new Position(2, 3);

            plateau.PlacerPion(depart, Couleur.Noir);
            plateau.PlacerPion(positionCapture, Couleur.Blanc);

            bool resultat = regles.EstCaptureLegale(plateau, joueur, depart, arrivee);

            Assert.IsTrue(resultat);
        }


    }
}
