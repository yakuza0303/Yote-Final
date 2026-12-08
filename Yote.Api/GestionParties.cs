
using System;
using System.Collections.Concurrent;
using Yote.Moteur;

namespace Yote.Api
{
    // Creer et conserver les sessions de jeu
    public class GestionParties
    {
        private readonly ConcurrentDictionary<Guid, SessionPartie> parties =
            new ConcurrentDictionary<Guid, SessionPartie>();

        // Creer une partie locale par défaut
        public Guid CreerPartie(string nomJoueurNoir, string nomJoueurBlanc)
        {
            var resultat = CreerPartie(
                nomJoueurNoir,
                nomJoueurBlanc,
                ModePartie.Locale
            );

            return resultat.Id;
        }

        // Creer une session selon le mode choisi
        public (Guid Id, SessionPartie Session) CreerPartie(string noir, string blanc, ModePartie mode)
        {
            Guid id = Guid.NewGuid();

            SessionPartie session = new SessionPartie(noir, blanc, mode);

            // Enregistrer la session dans le dictionnaire
            parties[id] = session;

            return (id, session);
        }

        // Recuperer directement une partie
        public Partie? ObtenirPartie(Guid id)
        {
            SessionPartie? session = ObtenirSession(id);

            if (session != null)
            {
                return session.Partie;
            }

            return null;
        }

        // Recuperer la session complète
        public SessionPartie? ObtenirSession(Guid id)
        {
            if (parties.TryGetValue(id, out SessionPartie? session))
            {
                return session;
            }

            return null;
        }
    }
}
