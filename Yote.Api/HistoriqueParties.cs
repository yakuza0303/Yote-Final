
using System.Text.Json;
using Yote.Moteur;

namespace Yote.Api
{
    // Représente un résultat enregistré dans l'historique
    public record EntreeHistorique(
        Guid Id,
        string JoueurNoir,
        string JoueurBlanc,
        string? Gagnant,
        string Motif,
        string Mode,
        DateTimeOffset TermineeLe,
        Couleur? CouleurGagnante,
        int? DureeSecondes = null
    );

    // Gérer l'enregistrement et le classement des parties
    public sealed class HistoriqueParties
    {
        private readonly object verrou = new object();
        private readonly string chemin;
        private List<EntreeHistorique>? entrees;

        // Déterminer l'emplacement du fichier JSON
        public HistoriqueParties(IWebHostEnvironment environnement)
        {
            chemin = Path.Combine(
                environnement.ContentRootPath,
                "App_Data",
                "historique.json"
            );
        }

        // Enregistrer le résultat d'une partie terminée
        public void Enregistrer(Guid id, Partie partie, ModePartie mode)
        {
            // Récupérer le résultat de la partie
            ResultatPartie? resultat = partie.Resultat;

            // Ignorer les parties sans gagnant et les abandons
            if (resultat == null ||
                resultat.Gagnant == null ||
                resultat.Motif == MotifDeFin.Abandon)
            {
                return;
            }

            // Protéger l'accès au fichier JSON
            lock (verrou)
            {
                // Récupérer les résultats déjà enregistrés
                List<EntreeHistorique> historique = Lire();

                // Éviter d'enregistrer deux fois la même partie
                if (historique.Any(entree => entree.Id == id))
                {
                    return;
                }

                // Déterminer le nom du gagnant
                string? gagnant = null;

                if (resultat.Gagnant == Couleur.Noir)
                {
                    gagnant = partie.JoueurNoir.Nom;
                }
                else if (resultat.Gagnant == Couleur.Blanc)
                {
                    gagnant = partie.JoueurBlanc.Nom;
                }

                // Calculer la durée en secondes
                int duree = (int)Math.Min(
                    600,
                    resultat.Duree.TotalSeconds
                );

                // Construire le résultat à enregistrer
                EntreeHistorique nouvelleEntree = new EntreeHistorique(
                    id,
                    partie.JoueurNoir.Nom,
                    partie.JoueurBlanc.Nom,
                    gagnant,
                    resultat.Motif.ToString(),
                    mode.ToString(),
                    DateTimeOffset.UtcNow,
                    resultat.Gagnant,
                    duree
                );

                // Ajouter le résultat aux résultats existants
                List<EntreeHistorique> nouvellesEntrees =
                    new List<EntreeHistorique>(historique);

                nouvellesEntrees.Add(nouvelleEntree);

                // Conserver les trois meilleures performances
                List<EntreeHistorique> top = Trier(nouvellesEntrees);

                // Sauvegarder uniquement si le classement change
                if (!historique.SequenceEqual(top))
                {
                    Sauver(top);
                }
            }
        }

        // Retourner le tableau d'honneur à Angular
        public object Bilan()
        {
            lock (verrou)
            {
                return new
                {
                    Top = Lire()
                };
            }
        }

        // Classer les trois victoires les plus rapides
        private static List<EntreeHistorique> Trier(
            IEnumerable<EntreeHistorique> parties)
        {
            return parties
                .Where(p => p.DureeSecondes >= 0 &&
                            p.Gagnant != null &&
                            p.Motif != nameof(MotifDeFin.Abandon))
                .OrderBy(p => p.DureeSecondes)
                .ThenBy(p => p.TermineeLe)
                .ThenBy(p => p.Id)
                .Take(3)
                .ToList();
        }

        // Lire les résultats depuis le fichier JSON
        private List<EntreeHistorique> Lire()
        {
            // Retourner les données déjà chargées
            if (entrees != null)
            {
                return entrees;
            }

            List<EntreeHistorique> anciennes;

            // Vérifier si le fichier JSON existe
            if (File.Exists(chemin))
            {
                string json = File.ReadAllText(chemin);

                anciennes =
                    JsonSerializer.Deserialize<List<EntreeHistorique>>(json)
                    ?? new List<EntreeHistorique>();
            }
            else
            {
                anciennes = new List<EntreeHistorique>();
            }

            // Récupérer les trois meilleures performances
            List<EntreeHistorique> top = Trier(anciennes);

            // Mettre à jour le fichier si nécessaire
            if (!anciennes.SequenceEqual(top))
            {
                Sauver(top);
            }

            entrees = top;

            return entrees;
        }

        // Sauvegarder les résultats dans le fichier JSON
        private void Sauver(List<EntreeHistorique> top)
        {
            // Créer le dossier de sauvegarde si nécessaire
            Directory.CreateDirectory(
                Path.GetDirectoryName(chemin)!
            );

            // Écrire d'abord dans un fichier temporaire
            string temporaire = chemin + ".tmp";

            string json = JsonSerializer.Serialize(top);

            File.WriteAllText(temporaire, json);

            // Remplacer le fichier précédent
            File.Move(temporaire, chemin, overwrite: true);

            // Mettre à jour les données en mémoire
            entrees = top;
        }
    }
}
