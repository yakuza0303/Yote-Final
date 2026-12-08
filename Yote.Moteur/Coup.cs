using System;
using System.Collections.Generic;
using System.Text;

namespace Yote.Moteur
{
    public class Coup
    {
        public TypeCoup Type { get; }
        public Position? Depart { get; }
        public Position Arrivee { get; }

        public Coup(TypeCoup type, Position? depart, Position arrivee)
        {
            Type = type;
            Depart = depart;
            Arrivee = arrivee;
        }

    }
}
