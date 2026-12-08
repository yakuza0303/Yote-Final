using System;
using System.Collections.Generic;
using System.Text;

namespace Yote.Moteur
{
    public class StrategieAleatoire : IStrategie
    {
        private readonly Random random = new Random();

        public Coup? ChoisirCoup(Plateau plateau, Joueur joueur, ReglesYote regles)
        {
            // Récupérer les coups autorisés
            IReadOnlyList<Coup> coups = regles.ObtenirCoupsLegaux(plateau, joueur);

            // Vérifier si le joueur peut jouer
            if (coups.Count == 0)
            {
                return null;
            }

            // Choisir un coup au hasard
            int index = random.Next(coups.Count);

            return coups[index];
        }
    }
}
