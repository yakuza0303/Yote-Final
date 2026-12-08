using System;
using System.Collections.Generic;
using System.Text;
using Yote.Moteur;

namespace Yote.Tests
{
    [TestClass]
    public class ObservateurTest : IObservateurPartie
    {
        public int NombreNotifications { get; set; }

        public void Actualiser(Partie partie)
        {
            NombreNotifications++;
        }
    }
}
