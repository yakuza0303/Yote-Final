
using Yote.Api;
using Yote.Moteur;

namespace Yote.Tests
{
    [TestClass]
    public class SessionPartieTests
    {
        [TestMethod]
        public void PartieEnLigneAttendDeuxiemeJoueur()
        {
            SessionPartie session = new SessionPartie(
                "Ali", "", ModePartie.EnLigne
            );

            Assert.IsNull(session.Partie);
            Assert.IsFalse(
                string.IsNullOrWhiteSpace(session.JetonNoir)
            );
        }

        [TestMethod]
        public void RejoindreCreeLaPartie()
        {
            SessionPartie session = new SessionPartie(
                "Ali", "", ModePartie.EnLigne
            );

            string jeton = session.Rejoindre("Moussa");

            Assert.IsNotNull(session.Partie);
            Assert.AreEqual("Ali", session.Partie.JoueurNoir.Nom);
            Assert.AreEqual("Moussa", session.Partie.JoueurBlanc.Nom);
            Assert.IsFalse(string.IsNullOrWhiteSpace(jeton));
        }

        [TestMethod]
        public void JetonInvalideEstRefuse()
        {
            SessionPartie session = new SessionPartie(
                "Ali", "", ModePartie.EnLigne
            );

            session.Rejoindre("Moussa");

            bool autorise = session.Autorise(
                "ABC"
            );

            Assert.IsFalse(autorise);
        }

        [TestMethod]
        public void SeulLeJoueurActifEstAutorise()
        {
            SessionPartie session = new SessionPartie(
                "Ali", "", ModePartie.EnLigne
            );

            string jetonNoir = session.JetonNoir!;
            string jetonBlanc = session.Rejoindre("Moussa");

            // Au départ, c'est le tour du joueur noir
            Assert.IsTrue(
                session.Autorise("Bearer " + jetonNoir)
            );

            Assert.IsFalse(
                session.Autorise("Bearer " + jetonBlanc)
            );

            // Le joueur noir place un pion
            bool reussi = session.Partie!.Jouer(
                new Coup(
                    TypeCoup.Placement,
                    null,
                    new Position(0, 0)
                )
            );

            Assert.IsTrue(reussi);

            // Le tour passe au joueur blanc
            Assert.IsFalse(
                session.Autorise("Bearer " + jetonNoir)
            );

            Assert.IsTrue(
                session.Autorise("Bearer " + jetonBlanc)
            );
        }
    }
}
