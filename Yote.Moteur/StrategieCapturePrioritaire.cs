using System;
using System.Collections.Generic;
using System.Text;

namespace Yote.Moteur
{
    public class StrategieCapturePrioritaire : IStrategie
    {

        private readonly Random random = new Random();
        public Coup? ChoisirCoup(Plateau plateau, Joueur joueur, ReglesYote regles)
        {
            // Récupérer les coups autorisés
            IReadOnlyList<Coup> coups = regles.ObtenirCoupsLegaux(plateau, joueur);


            List<Coup> coupsCapture = new List<Coup>();

            // Vérifier si le joueur peut jouer
            if (coups.Count == 0)
            {
                return null;
            }

            for (int i = 0; i < coups.Count; i++)
            {
                if (coups[i].Type == TypeCoup.Capture)
                {
                    coupsCapture.Add(coups[i]);
                }
            }

            if (coupsCapture.Count > 0)
            {
                return coupsCapture[random.Next(coupsCapture.Count)];
            }
            else
            {
                return coups[random.Next(coups.Count)];
            }

        }
    }
}
