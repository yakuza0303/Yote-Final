using System;
using System.Collections.Generic;
using System.Text;

namespace Yote.Moteur
{
    public class EtatPartieTerminee : IEtatPartie
    {
        public bool Jouer(Partie partie, Coup coup)
        {
            return false;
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
