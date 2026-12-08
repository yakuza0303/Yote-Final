using System;
using System.Collections.Generic;
using System.Text;

namespace Yote.Moteur
{
    public class Joueur
    {

        public string Nom { get; }
        public Couleur Couleur { get; }
        public int PionsEnReserve { get; private set; }

        public Joueur(string nom, Couleur couleur)
        {
            Nom = nom;
            Couleur = couleur;
            PionsEnReserve = 12;
        }

        internal bool RetirerPionReserve()
        {
            if (PionsEnReserve <= 0)
            {
                return false;
            }

            PionsEnReserve--;
            return true;
        }

    }
}
