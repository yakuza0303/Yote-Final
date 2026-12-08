using System.Security.Cryptography;
using Yote.Moteur;

namespace Yote.Api
{
    // Contient les informations nécessaires à une session de jeu
    public sealed class SessionPartie
    {
        // Empêche plusieurs requêtes de modifier la partie simultanément
        public object Verrou { get; } = new object();

        public ModePartie Mode { get; }

        public string Noir { get; }

        public string? JetonNoir { get; }

        private string? JetonBlanc { get; set; }

        public Partie? Partie { get; private set; }

        public bool Annulee { get; set; }

        // Initialiser une nouvelle session selon le mode choisi
        public SessionPartie(string noir, string blanc, ModePartie mode)
        {
            Mode = mode;
            Noir = noir;

            if (mode == ModePartie.EnLigne)
            {
                // Le deuxième joueur rejoindra la partie plus tard
                JetonNoir = NouveauJeton();
            }
            else
            {
                // Les deux participants sont déjà connus
                Partie = new Partie(noir, blanc);
            }
        }

        // Identifier un joueur à partir de son jeton
        public Couleur? Identifier(string autorisation)
        {
            if (Mode == ModePartie.Locale)
            {
                return Partie?.JoueurActif.Couleur;
            }

            if (Mode == ModePartie.Ordinateur)
            {
                return Couleur.Noir;
            }

            if (JetonNoir != null &&
                autorisation == $"Bearer {JetonNoir}")
            {
                return Couleur.Noir;
            }

            if (JetonBlanc != null &&
                autorisation == $"Bearer {JetonBlanc}")
            {
                return Couleur.Blanc;
            }

            return null;
        }

        // Permettre au deuxième joueur de rejoindre une partie en ligne
        public string Rejoindre(string blanc)
        {
            Partie = new Partie(Noir, blanc);

            JetonBlanc = NouveauJeton();

            return JetonBlanc;
        }

        // Vérifier si le joueur peut effectuer une action
        public bool Autorise(string autorisation)
        {
            if (Mode == ModePartie.Locale)
            {
                return true;
            }

            if (Partie == null)
            {
                return false;
            }

            if (Mode == ModePartie.Ordinateur)
            {
                return Partie.JoueurActif.Couleur == Couleur.Noir;
            }

            string? jeton;

            if (Partie.JoueurActif.Couleur == Couleur.Noir)
            {
                jeton = JetonNoir;
            }
            else
            {
                jeton = JetonBlanc;
            }

            if (jeton != null &&
                autorisation == $"Bearer {jeton}")
            {
                return true;
            }

            return false;
        }

        // Générer un jeton aléatoire pour identifier un joueur
        private static string NouveauJeton()
        {
            byte[] octets = RandomNumberGenerator.GetBytes(32);

            return Convert.ToHexString(octets);
        }
    }
}
