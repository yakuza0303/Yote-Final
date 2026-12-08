
using Yote.Moteur;
using Yote.Api;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

// Enregistrer le service de gestion des parties
builder.Services.AddSingleton<GestionParties>();

// Enregistrer le service de gestion de l'historique
builder.Services.AddSingleton<HistoriqueParties>();

// Enregistrer le contrôleur de l'ordinateur
builder.Services.AddSingleton(
    new ControleurOrdinateur(
        Couleur.Blanc,
        new StrategieCapturePrioritaire()
    )
);

// Ajouter SignalR pour le multijoueur en ligne
builder.Services.AddSignalR();

// Autoriser Angular à communiquer avec l'API
builder.Services.AddCors(options =>
{
    options.AddPolicy("Angular", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Configurer OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

// Configurer l'application
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors("Angular");

// Endpoint SignalR
app.MapHub<PartiesHub>("/parties-hub");


//Endpoint creer partie
app.MapPost("/api/parties", (DemandeCreationPartie demande, GestionParties gestionParties) =>
{
    // Vérifier le mode de jeu
    if (!Enum.TryParse<ModePartie>(demande.Mode ?? "Locale", true, out ModePartie mode)
        || !Enum.IsDefined(mode))
    {
        return Results.BadRequest("Mode de partie invalide.");
    }

    // Vérifier le nom du joueur noir
    if (!NomValide(demande.NomJoueurNoir))
    {
        return Results.BadRequest("Nom du joueur noir invalide.");
    }

    // Vérifier le nom du joueur blanc en mode local
    if (mode == ModePartie.Locale && !NomValide(demande.NomJoueurBlanc))
    {
        return Results.BadRequest("Nom du joueur blanc invalide.");
    }

    // Déterminer le nom du deuxième joueur
    string nomBlanc;

    if (mode == ModePartie.Ordinateur)
    {
        nomBlanc = "Ordinateur";
    }
    else
    {
        nomBlanc = demande.NomJoueurBlanc?.Trim() ?? "";
    }

    // Créer la session et récupérer son identifiant
    var resultat = gestionParties.CreerPartie(
        demande.NomJoueurNoir.Trim(),
        nomBlanc,
        mode
    );

    Guid id = resultat.Id;
    SessionPartie session = resultat.Session;

    // Retourner aussi le jeton pour une partie en ligne
    if (mode == ModePartie.EnLigne)
    {
        return Results.Created($"/api/parties/{id}", new
        {
            Id = id,
            Jeton = session.JetonNoir
        });
    }

    // Retourner l'identifiant de la nouvelle partie
    return Results.Created($"/api/parties/{id}", new
    {
        Id = id
    });
});


//Endpoint rejoindre une partie
app.MapPost("/api/parties/{id:guid}/rejoindre", async (
    Guid id,
    DemandeAcces demande,
    GestionParties gestionParties,
    IHubContext<PartiesHub> hub) =>
{
    // Rechercher la session
    SessionPartie? session = gestionParties.ObtenirSession(id);

    if (session == null)
    {
        return Results.NotFound("Partie introuvable.");
    }

    // Vérifier le nom du joueur
    if (!NomValide(demande.Nom))
    {
        return Results.BadRequest("Nom du joueur invalide.");
    }

    string jeton;

    // Protéger la session contre les accès simultanés
    lock (session.Verrou)
    {
        // Vérifier que la session peut accueillir un joueur
        if (session.Annulee ||
            session.Mode != ModePartie.EnLigne ||
            session.Partie != null)
        {
            return Results.Conflict("Cette partie ne peut plus être rejointe.");
        }

        // Ajouter le joueur blanc à la partie
        jeton = session.Rejoindre(demande.Nom.Trim());
    }

    // Informer les joueurs connectés
    await NotifierPartie(hub, id);

    // Retourner le jeton du deuxième joueur
    return Results.Ok(new
    {
        Id = id,
        Jeton = jeton
    });
});


// Endpoint pour récupérer une partie
app.MapGet("/api/parties/{id:guid}", (
    Guid id,
    GestionParties gestionParties,
    HistoriqueParties historique) =>
{
    // Rechercher la session
    SessionPartie? session = gestionParties.ObtenirSession(id);

    if (session == null)
    {
        return Results.NotFound("Partie introuvable.");
    }

    lock (session.Verrou)
    {
        // Vérifier si la session a été annulée
        if (session.Annulee)
        {
            return Results.NotFound("Invitation annulée.");
        }

        Partie? partie = session.Partie;

        if (partie != null)
        {
            // Vérifier si le temps est écoulé
            partie.VerifierFinTemps();

            // Enregistrer le résultat si nécessaire
            historique.Enregistrer(id, partie, session.Mode);
        }

        // Retourner les informations de la partie
        return Results.Ok(CreerVue(id, session));
    }
});


//Endpoint jouer un coup
app.MapPost("/api/parties/{id:guid}/coups", async (
    Guid id,
    DemandeCoup demande,
    HttpRequest requete,
    GestionParties gestionParties,
    ControleurOrdinateur ordinateur,
    HistoriqueParties historique,
    IHubContext<PartiesHub> hub) =>
{
    // Vérifier le type de coup
    if (!Enum.TryParse<TypeCoup>(demande.Type, true, out TypeCoup type)
        || !Enum.IsDefined(type))
    {
        return Results.BadRequest("Type de coup invalide.");
    }

    // Vérifier la position d'arrivée
    if (!PositionValide(demande.Arrivee))
    {
        return Results.BadRequest("Position d'arrivée invalide.");
    }

    // Vérifier la position de départ
    if (demande.Depart != null && !PositionValide(demande.Depart))
    {
        return Results.BadRequest("Position de départ invalide.");
    }

    // Créer la position d'arrivée
    Position arrivee = new Position(
        demande.Arrivee!.Ligne,
        demande.Arrivee.Colonne
    );

    // Créer la position de départ si elle existe
    Position? depart = null;

    if (demande.Depart != null)
    {
        depart = new Position(
            demande.Depart.Ligne,
            demande.Depart.Colonne
        );
    }

    // Construire le coup
    Coup coup = new Coup(type, depart, arrivee);

    // Demander au moteur d'exécuter le coup
    return await ExecuterAction(
        id,
        requete,
        gestionParties,
        ordinateur,
        historique,
        hub,
        "Coup",
        partie => partie.Jouer(coup)
    );
});


//Endpoint demande de retrait
app.MapPost("/api/parties/{id:guid}/retraits", async (
    Guid id,
    DemandeRetrait demande,
    HttpRequest requete,
    GestionParties gestionParties,
    ControleurOrdinateur ordinateur,
    HistoriqueParties historique,
    IHubContext<PartiesHub> hub) =>
{
    // Retirer un pion de la réserve adverse
    if (string.Equals(demande.Type, "Reserve", StringComparison.OrdinalIgnoreCase))
    {
        return await ExecuterAction(
            id,
            requete,
            gestionParties,
            ordinateur,
            historique,
            hub,
            "Retrait",
            partie => partie.RetirerPionAdverseDeLaReserve()
        );
    }

    // Vérifier le type de retrait
    if (!string.Equals(demande.Type, "Plateau", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest("Type de retrait invalide.");
    }

    // Vérifier la position du pion à retirer
    if (!PositionValide(demande.Position))
    {
        return Results.BadRequest("Position de retrait invalide.");
    }

    // Créer la position du pion
    Position position = new Position(
        demande.Position!.Ligne,
        demande.Position.Colonne
    );

    // Demander au moteur de retirer le pion adverse
    return await ExecuterAction(
        id,
        requete,
        gestionParties,
        ordinateur,
        historique,
        hub,
        "Retrait",
        partie => partie.RetirerPionAdverseDuPlateau(position)
    );
});


//Endpoint quitter une partie
app.MapPost("/api/parties/{id:guid}/quitter", async (
    Guid id,
    HttpRequest requete,
    GestionParties gestionParties,
    HistoriqueParties historique,
    IHubContext<PartiesHub> hub) =>
{
    // Rechercher la session
    SessionPartie? session = gestionParties.ObtenirSession(id);

    if (session == null)
    {
        return Results.NotFound("Partie introuvable.");
    }

    lock (session.Verrou)
    {
        // Vérifier si la session a déjà été annulée
        if (session.Annulee)
        {
            return Results.Conflict("Invitation déjà annulée.");
        }

        // Identifier le joueur qui souhaite quitter
        string autorisation = requete.Headers.Authorization.ToString();

        Couleur? couleur = session.Identifier(autorisation);

        if (couleur == null)
        {
            return Results.StatusCode(403);
        }

        // Si la partie existe, le départ est un abandon
        if (session.Partie != null)
        {
            // Vérifier si la partie est déjà terminée
            if (session.Partie.Resultat != null)
            {
                return Results.Conflict("La partie est déjà terminée.");
            }

            // Enregistrer l'abandon dans le moteur
            session.Partie.Abandonner(couleur.Value);

            // Enregistrer le résultat
            historique.Enregistrer(id, session.Partie, session.Mode);
        }
        else
        {
            // Annuler l'invitation en attente
            session.Annulee = true;
        }
    }

    // Informer les joueurs en ligne
    if (session.Mode == ModePartie.EnLigne)
    {
        await NotifierPartie(hub, id);
    }

    return Results.NoContent();
});


//Endpoint tableau d'honneur
app.MapGet("/api/bilan", (HistoriqueParties historique) =>
{
    // Retourner les résultats enregistrés
    return Results.Ok(historique.Bilan());
});


app.Run();


// Vérifier si un nom est valide
static bool NomValide(string? nom)
{
    if (string.IsNullOrWhiteSpace(nom))
    {
        return false;
    }

    return nom.Trim().Length <= 40;
}


// Vérifier si une position est valide
static bool PositionValide(DemandePosition? position)
{
    if (position == null)
    {
        return false;
    }

    if (position.Ligne < 0 || position.Ligne >= 5)
    {
        return false;
    }

    if (position.Colonne < 0 || position.Colonne >= 6)
    {
        return false;
    }

    return true;
}


// Construire les informations envoyées à Angular
static object CreerVue(Guid id, SessionPartie session)
{
    Partie? partie = session.Partie;

    // Construire le tableau du plateau
    string?[][] plateau = new string?[5][];

    for (int ligne = 0; ligne < 5; ligne++)
    {
        plateau[ligne] = new string?[6];

        for (int colonne = 0; colonne < 6; colonne++)
        {
            Position position = new Position(ligne, colonne);

            Couleur? couleur = partie?.Plateau.Occupant(position);

            plateau[ligne][colonne] = couleur?.ToString();
        }
    }

    // Retourner les informations de la session
    return new
    {
        Id = id,
        JoueurNoir = session.Noir,
        JoueurBlanc = partie?.JoueurBlanc.Nom ?? "",
        JoueurActif = partie?.JoueurActif.Nom ?? session.Noir,
        CouleurActive = (partie?.JoueurActif.Couleur ?? Couleur.Noir).ToString(),
        PionsReserveNoir = partie?.JoueurNoir.PionsEnReserve ?? 12,
        PionsReserveBlanc = partie?.JoueurBlanc.PionsEnReserve ?? 12,
        Plateau = plateau,
        RetraitEnAttente = partie?.RetraitJoueurAdverseEnAttente ?? false,
        TempsRestantSecondes = partie == null
            ? 600
            : (int)Math.Ceiling(partie.TempsRestant.TotalSeconds),
        PartieTerminee = partie?.Resultat != null,
        Gagnant = partie?.Resultat?.Gagnant?.ToString(),
        MotifFin = partie?.Resultat?.Motif.ToString(),
        Mode = session.Mode.ToString(),
        EnAttente = partie == null
    };
}


// Informer les navigateurs qu'une partie a changé
static Task NotifierPartie(IHubContext<PartiesHub> hub, Guid id)
{
    return hub.Clients
        .Group(id.ToString())
        .SendAsync("PartieModifiee");
}


// Exécuter une action demandée par un joueur
static async Task<IResult> ExecuterAction(
    Guid id,
    HttpRequest requete,
    GestionParties gestionParties,
    ControleurOrdinateur ordinateur,
    HistoriqueParties historique,
    IHubContext<PartiesHub> hub,
    string action,
    Func<Partie, bool> executer)
{
    // Rechercher la session
    SessionPartie? session = gestionParties.ObtenirSession(id);

    if (session == null)
    {
        return Results.NotFound("Partie introuvable.");
    }

    IResult resultat;

    // Protéger la partie contre les modifications simultanées
    lock (session.Verrou)
    {
        // Vérifier si la session a été annulée
        if (session.Annulee)
        {
            return Results.NotFound("Invitation annulée.");
        }

        Partie? partie = session.Partie;

        // Vérifier si le deuxième joueur a rejoint
        if (partie == null)
        {
            return Results.Conflict("Le deuxième joueur doit rejoindre la partie.");
        }

        // Vérifier si le temps de la partie est écoulé
        partie.VerifierFinTemps();

        // Vérifier si la partie est déjà terminée
        if (partie.Resultat != null)
        {
            historique.Enregistrer(id, partie, session.Mode);

            return Results.Conflict("La partie est terminée.");
        }

        // Vérifier si le joueur peut effectuer l'action
        string autorisation = requete.Headers.Authorization.ToString();

        if (!session.Autorise(autorisation))
        {
            return Results.StatusCode(403);
        }

        // Demander au moteur d'exécuter l'action
        bool reussi = executer(partie);

        if (!reussi)
        {
            return Results.Conflict($"{action} refusé par le moteur.");
        }

        // Conserver les différentes étapes du tour de l'ordinateur
        List<object> etapes = new List<object>();

        // Faire jouer l'ordinateur si nécessaire
        if (session.Mode == ModePartie.Ordinateur &&
            partie.Resultat == null &&
            partie.JoueurActif.Couleur == Couleur.Blanc)
        {
            // Enregistrer l'état avant que l'ordinateur joue
            etapes.Add(CreerVue(id, session));

            // Abonner un observateur pour suivre les actions
            SuiviOrdinateur observateur = new SuiviOrdinateur(
                () => etapes.Add(CreerVue(id, session))
            );

            partie.AbonnerObservateur(observateur);

            try
            {
                // L'ordinateur joue son tour
                ordinateur.JouerTour(partie);
            }
            finally
            {
                // Retirer l'observateur après le tour
                partie.DesabonnerObservateur(observateur);
            }
        }

        // Enregistrer le résultat si la partie est terminée
        historique.Enregistrer(id, partie, session.Mode);

        // Préparer la réponse
        resultat = Results.Ok(new
        {
            Message = $"{action} effectué avec succès.",
            Etapes = etapes,
            JoueurActif = partie.JoueurActif.Nom,
            RetraitEnAttente = partie.RetraitJoueurAdverseEnAttente,
            PartieTerminee = partie.Resultat != null
        });
    }

    // Informer les autres navigateurs en mode multijoueur
    if (session.Mode == ModePartie.EnLigne)
    {
        await NotifierPartie(hub, id);
    }

    return resultat;
}


// Données envoyées pour rejoindre une partie
record DemandeAcces(string Nom);


