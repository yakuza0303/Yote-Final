
using Yote.Api;

namespace Yote.Tests
{
    [TestClass]
    public class GestionPartiesTests
    {
        [TestMethod]
        public void CreerPartieLocale()
        {
            GestionParties gestion = new GestionParties();

            var resultat = gestion.CreerPartie(
                "Ali",
                "Moussa",
                ModePartie.Locale
            );

            Assert.AreNotEqual(Guid.Empty, resultat.Id);
            Assert.IsNotNull(resultat.Session.Partie);
            Assert.AreEqual(ModePartie.Locale, resultat.Session.Mode);
        }

        [TestMethod]
        public void RetrouverPartieAvecId()
        {
            GestionParties gestion = new GestionParties();

            var resultat = gestion.CreerPartie(
                "Ali",
                "Moussa",
                ModePartie.Locale
            );

            SessionPartie? session =
                gestion.ObtenirSession(resultat.Id);

            Assert.IsNotNull(session);
            Assert.AreSame(resultat.Session, session);
        }

        [TestMethod]
        public void PartieInexistante()
        {
            GestionParties gestion = new GestionParties();

            SessionPartie? session =
                gestion.ObtenirSession(Guid.NewGuid());

            Assert.IsNull(session);
        }

        [TestMethod]
        public void DeuxPartiesOntDesIdentifiantsDifferents()
        {
            GestionParties gestion = new GestionParties();

            var premiere = gestion.CreerPartie(
                "Moi", "Toi", ModePartie.Locale
            );

            var deuxieme = gestion.CreerPartie(
                "Toi", "Moi", ModePartie.Locale
            );

            Assert.AreNotEqual(premiere.Id, deuxieme.Id);
        }
    }
}
