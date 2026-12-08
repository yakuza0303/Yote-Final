using Microsoft.AspNetCore.SignalR;

namespace Yote.Api
{
    // Gérer les connexions des joueurs aux parties en ligne
    public class PartiesHub : Hub
    {
        private readonly GestionParties gestionParties;

        // Récupérer le service de gestion des parties
        public PartiesHub(GestionParties gestionParties)
        {
            this.gestionParties = gestionParties;
        }

        // Permettre à un navigateur de suivre une partie
        public async Task Suivre(Guid id)
        {
            // Vérifier si la session existe
            SessionPartie? session = gestionParties.ObtenirSession(id);

            if (session == null)
            {
                throw new HubException("Partie introuvable.");
            }

            // Ajouter la connexion au groupe de la partie
            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                id.ToString()
            );
        }
    }
}
