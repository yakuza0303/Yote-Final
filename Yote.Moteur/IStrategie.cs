using System;
using System.Collections.Generic;
using System.Text;

namespace Yote.Moteur
{
    public interface IStrategie
    {
        Coup? ChoisirCoup(Plateau plateau, Joueur joueur, ReglesYote regles);
    }
}
