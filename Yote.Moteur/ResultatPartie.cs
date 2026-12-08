using System;
using System.Collections.Generic;
using System.Text;

namespace Yote.Moteur
{
    public class ResultatPartie
    {
        public Couleur? Gagnant { get; }
        public MotifDeFin Motif { get; }
        public TimeSpan Duree { get; }
        
        public ResultatPartie(Couleur? gagnant, MotifDeFin motif, TimeSpan duree)
        {
            Gagnant = gagnant;
            Motif = motif;
            Duree = duree;
        }

    }
}
