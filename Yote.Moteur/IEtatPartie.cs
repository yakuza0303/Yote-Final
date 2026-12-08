using System;
using System.Collections.Generic;
using System.Text;


namespace Yote.Moteur
{
    public interface IEtatPartie
    {
        bool Jouer(Partie partie, Coup coup);

        bool RetirerPionAdverseDuPlateau(Partie partie, Position position);

        bool RetirerPionAdverseDeLaReserve(Partie partie);
    }
}

