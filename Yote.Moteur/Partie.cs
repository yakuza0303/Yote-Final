
using System;
using System.Collections.Generic;
using System.Text;
using Yote.Moteur;

namespace Yote.Moteur
{
    public class Partie
    {
        private readonly ReglesYote regles = new ReglesYote();
        private readonly GestionFinPartie gestionFinPartie = new GestionFinPartie();
        private readonly DateTime debutPartie = DateTime.UtcNow;

        private IEtatPartie etatActuel = new EtatTourNormal();

        private readonly GestionObservateurs gestionObservateurs = new GestionObservateurs();

        private int toursSansCapture = 0;

        public Plateau Plateau { get; }
        public Joueur JoueurNoir { get; }
        public Joueur JoueurBlanc { get; }
        public Joueur JoueurActif { get; private set; }
        public ResultatPartie? Resultat { get; private set; }

        internal ReglesYote Regles
        {
            get
            {
                return regles;
            }
        }

        public bool RetraitJoueurAdverseEnAttente
        {
            get
            {
                return etatActuel is EtatRetraitSupplementaire;
            }
        }

        public TimeSpan TempsRestant
        {
            get
            {
                return gestionFinPartie.CalculerTempsRestant(debutPartie);
            }
        }

        public Partie(string nomJoueurNoir, string nomJoueurBlanc)
        {
            Plateau = new Plateau();

            JoueurNoir = new Joueur(nomJoueurNoir, Couleur.Noir);
            JoueurBlanc = new Joueur(nomJoueurBlanc, Couleur.Blanc);

            JoueurActif = JoueurNoir;
        }


        public bool Jouer(Coup coup)
        {
            if (VerifierFinTemps())
            {
                return false;
            }

            return ExecuterEtNotifier(() => etatActuel.Jouer(this, coup));
        }


        public bool RetirerPionAdverseDuPlateau(Position position)
        {
            if (VerifierFinTemps())
            {
                return false;
            }

            return ExecuterEtNotifier(() => etatActuel.RetirerPionAdverseDuPlateau(this, position));
        }

        public bool RetirerPionAdverseDeLaReserve()
        {
            if (VerifierFinTemps())
            {
                return false;
            }

            return ExecuterEtNotifier(() => etatActuel.RetirerPionAdverseDeLaReserve(this));
        }

        public void Abandonner(Couleur couleur)
        {
            // Vérifier si la partie est déjà terminée
            if (VerifierFinTemps())
            {
                return;
            }

            // Déterminer le gagnant
            Couleur gagnant;

            if (couleur == Couleur.Noir)
            {
                gagnant = Couleur.Blanc;
            }
            else
            {
                gagnant = Couleur.Noir;
            }

            // Calculer la durée de la partie
            TimeSpan duree = DateTime.UtcNow - debutPartie;

            // Enregistrer le résultat
            Resultat = new ResultatPartie(
                gagnant,
                MotifDeFin.Abandon,
                duree
            );

            // Passer à l'état Partie terminée
            ChangerEtat(new EtatPartieTerminee());

            // Informer les observateurs
            gestionObservateurs.Notifier(this);
        }

        internal void ChangerEtat(IEtatPartie nouvelEtat)
        {
            etatActuel = nouvelEtat;
        }

        internal void EnregistrerCoup(TypeCoup type)
        {
            if (type == TypeCoup.Capture)
            {
                toursSansCapture = 0;
            }
            else
            {
                toursSansCapture++;
            }
        }

        internal bool EstAdversaireElimine()
        {
            return gestionFinPartie.EstElimine(Plateau, ObtenirAdversaire());
        }

        internal void TerminerRetraitSupplementaire()
        {
            ChangerEtat(new EtatTourNormal());

            TerminerTour();
        }

        public bool VerifierFinTemps()
        {
            if (Resultat != null)
            {
                return true;
            }

            TimeSpan duree = DateTime.UtcNow - debutPartie;

            Resultat = gestionFinPartie.DeterminerResultatFinTemps(Plateau, JoueurNoir, JoueurBlanc, duree);

            if (Resultat != null)
            {
                ChangerEtat(new EtatPartieTerminee());

                gestionObservateurs.Notifier(this);

                return true;
            }

            return false;
        }

        internal void TerminerTour()
        {
            if (VerifierFinTemps())
            {
                return;
            }

            TimeSpan duree = DateTime.UtcNow - debutPartie;

            Resultat = gestionFinPartie.DeterminerResultat(Plateau, JoueurActif, ObtenirAdversaire(), regles, toursSansCapture, duree);

            if (Resultat != null)
            {
                ChangerEtat(new EtatPartieTerminee());
            }
            else
            {
                ChangerJoueur();
            }
        }

        internal Joueur ObtenirAdversaire()
        {
            if (JoueurActif == JoueurNoir)
            {
                return JoueurBlanc;
            }
            else
            {
                return JoueurNoir;
            }
        }

        private void ChangerJoueur()
        {
            if (JoueurActif == JoueurNoir)
            {
                JoueurActif = JoueurBlanc;
            }
            else
            {
                JoueurActif = JoueurNoir;
            }
        }


        public void AbonnerObservateur(IObservateurPartie observateur)
        {
            gestionObservateurs.Abonner(observateur);
        }

        public void DesabonnerObservateur(IObservateurPartie observateur)
        {
            gestionObservateurs.Desabonner(observateur);
        }

        private bool ExecuterEtNotifier(Func<bool> action)
        {
            bool reussi = action();

            if (reussi && Resultat?.Motif != MotifDeFin.TempsEcoule)
            {
                gestionObservateurs.Notifier(this);
            }

            return reussi;
        }


    }
}
