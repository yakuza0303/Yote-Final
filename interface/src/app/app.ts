
import { Component, inject, OnInit, OnDestroy, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';

import { Plateau } from './plateau/plateau';
import { PartiesSignalR } from './parties-signalr';

import {
  Parties,
  Partie,
  Position,
  Acces,
  Couleur,
  Mode,
  Bilan
} from './parties';

// Représenter une partie mémorisée
interface PlaceMemorisee {
  acces: Acces;
  couleur: Couleur | null;
  libelle: string;
}

// Les différents écrans de l'application
type Ecran = 'accueil' | 'jeu' | 'regles' | 'historique';

const prefixe = 'yote.place.';

// Construire la clé d'une partie sauvegardée
function cle(place: PlaceMemorisee): string {
  return prefixe + place.acces.id + '.' +
    (place.couleur ?? 'local');
}

// Récupérer les parties sauvegardées
function placesLocales(): PlaceMemorisee[] {

  const places: PlaceMemorisee[] = [];

  try {
    for (const nom of Object.keys(localStorage)) {

      if (!nom.startsWith(prefixe)) {
        continue;
      }

      try {
        const place = JSON.parse(
          localStorage.getItem(nom) ?? 'null'
        );

        if (
          place?.acces?.id &&
          typeof place.libelle === 'string'
        ) {
          places.push(place);
        }
      }
      catch {
        // Ignorer une sauvegarde invalide
      }
    }
  }
  catch {
    // Ignorer les erreurs du stockage
  }

  return places;
}

@Component({
  selector: 'app-root',
  imports: [Plateau],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnInit, OnDestroy {

  // Service permettant de communiquer avec l'API
  private readonly service = inject(Parties);

  // Service SignalR pour le multijoueur en temps réel
  private readonly signalR = inject(PartiesSignalR);

  // Écran actuellement affiché
  readonly ecran = signal<Ecran>('accueil');

  // Mémoriser l'écran avant l'ouverture des règles
  private ecranAvantRegles: 'accueil' | 'jeu' = 'accueil';

  // Mode sélectionné sur l'accueil
  readonly modeAccueil = signal<
    'local' | 'ordinateur' | 'enligne' | 'rejoindre' | null
  >(null);

  // Informations de la partie actuelle
  readonly partie = signal<Partie | null>(null);
  readonly acces = signal<Acces | null>(null);
  readonly couleur = signal<Couleur | null>(null);

  // Parties disponibles pour la reprise
  readonly places = signal<PlaceMemorisee[]>(
    placesLocales()
  );

  // Pion sélectionné sur le plateau
  readonly selection = signal<Position | null>(null);

  // Tableau d'honneur
  readonly bilan = signal<Bilan | null>(null);

  // Informations de l'interface
  readonly erreur = signal('');
  readonly occupe = signal(false);
  readonly partage = signal(false);
  readonly confirmeSortie = signal(false);

  // Temps affiché par le chronomètre
  readonly tempsAffiche = signal(0);

  // Heure estimée de fin de partie
  private finEstimee = 0;

  // Code récupéré depuis un lien d'invitation
  readonly codeInitial =
    new URLSearchParams(location.search).get('partie') ?? '';

  // Intervalles d'actualisation
  private intervalle?: ReturnType<typeof setInterval>;
  private intervalleAccueil?: ReturnType<typeof setInterval>;
  private intervalleChrono?: ReturnType<typeof setInterval>;

  // Empêcher les actualisations simultanées
  private actualisationEnCours = false;
  private verificationEnCours = false;

  // Démarrer les actualisations
  ngOnInit(): void {

    // Ouvrir directement le formulaire si le lien contient un code
    if (this.codeInitial) {

      this.modeAccueil.set('rejoindre');

      // Placer le curseur dans le champ du nom
      setTimeout(() => {
        document.getElementById('nomInvite')?.focus();
      }, 100);
    }

    // Synchroniser avec l'API toutes les 2 secondes
    // Cet intervalle sert aussi de secours à SignalR
    this.intervalle = setInterval(() => {
      void this.actualiser();
    }, 2000);

    // Actualiser localement le chronomètre
    this.intervalleChrono = setInterval(() => {
      this.actualiserChrono();
    }, 250);

    // Vérifier les parties sauvegardées
    void this.verifierReprises();

    // Actualiser les parties disponibles sur l'accueil
    this.intervalleAccueil = setInterval(() => {

      if (this.partie() === null) {
        void this.verifierReprises();
      }

    }, 5000);
  }


  // Arrêter les actualisations
  ngOnDestroy(): void {

    if (this.intervalle != null) {
      clearInterval(this.intervalle);
    }

    if (this.intervalleAccueil != null) {
      clearInterval(this.intervalleAccueil);
    }

    if (this.intervalleChrono != null) {
      clearInterval(this.intervalleChrono);
    }

    // Fermer également la connexion SignalR
    void this.signalR.deconnecter();
  }

  // Synchroniser le chronomètre avec le serveur
  private synchroniserChrono(
    partie: Partie,
    nouvellePartie: boolean
  ): void {

    const secondes = Math.max(
      0,
      partie.tempsRestantSecondes
    );

    // Ne pas décompter si la partie est terminée
    // ou attend encore un adversaire
    if (partie.partieTerminee || partie.enAttente) {

      this.finEstimee = 0;
      this.tempsAffiche.set(secondes);

      return;
    }

    // Calculer l'heure estimée de fin
    const nouvelleFin = Date.now() + secondes * 1000;

    // Corriger les grands écarts avec le serveur
    if (
      nouvellePartie ||
      this.finEstimee === 0 ||
      Math.abs(nouvelleFin - this.finEstimee) > 1500
    ) {
      this.finEstimee = nouvelleFin;
    }

    this.actualiserChrono();
  }

  // Actualiser le chronomètre sans appeler l'API
  private actualiserChrono(): void {

    const partie = this.partie();

    if (
      partie == null ||
      partie.partieTerminee ||
      partie.enAttente ||
      this.finEstimee === 0
    ) {
      return;
    }

    const secondes = Math.max(
      0,
      Math.ceil(
        (this.finEstimee - Date.now()) / 1000
      )
    );

    this.tempsAffiche.set(secondes);
  }

  // Attendre avant d'afficher le coup de l'ordinateur
  private attendre(ms: number): Promise<void> {

    return new Promise(resolve => {
      setTimeout(resolve, ms);
    });
  }

  // Récupérer les étapes éventuelles d'une réponse API
  private etapesDuResultat(
    resultat: unknown
  ): Partie[] | undefined {

    if (
      resultat !== null &&
      typeof resultat === 'object' &&
      'etapes' in resultat &&
      Array.isArray(resultat.etapes)
    ) {
      return resultat.etapes as Partie[];
    }

    return undefined;
  }

  // Ralentir l'affichage des coups de l'ordinateur
  private async afficherTourOrdinateur(
    etapes?: Partie[]
  ): Promise<void> {

    if (this.partie()?.mode !== 'Ordinateur') {
      return;
    }

    // Afficher le coup humain si disponible
    if (etapes && etapes.length > 1) {
      this.afficherPartie(etapes[0]);
    }

    // Pause de 1,2 seconde
    await this.attendre(1200);
  }

  // Ouvrir l'écran des règles
  afficherRegles(): void {

    if (this.ecran() === 'jeu') {
      this.ecranAvantRegles = 'jeu';
    }
    else {
      this.ecranAvantRegles = 'accueil';
    }

    this.erreur.set('');
    this.ecran.set('regles');
  }

  // Fermer l'écran des règles
  fermerRegles(): void {

    if (
      this.ecranAvantRegles === 'jeu' &&
      this.partie() !== null
    ) {
      this.ecran.set('jeu');
    }
    else {
      this.ecran.set('accueil');
    }
  }

  // Afficher le tableau d'honneur
  async ouvrirHistorique(): Promise<void> {

    if (this.occupe()) {
      return;
    }

    this.ecran.set('historique');
    this.erreur.set('');
    this.occupe.set(true);

    try {
      const resultat = await this.service.bilan();
      this.bilan.set(resultat);
    }
    catch (error) {
      this.erreur.set(this.messageErreur(error));
    }
    finally {
      this.occupe.set(false);
    }
  }

  // Créer une nouvelle partie
  private async creerPartie(
    noir: string,
    blanc: string,
    mode: Mode,
    couleur: Couleur | null
  ): Promise<void> {

    // Vérifier les noms
    if (
      !noir.trim() ||
      (mode === 'Locale' && !blanc.trim())
    ) {
      this.erreur.set(
        'Les noms des joueurs sont obligatoires.'
      );

      return;
    }

    if (this.occupe()) {
      return;
    }

    this.erreur.set('');
    this.occupe.set(true);

    try {
      // Créer la partie sur le serveur
      const acces = await this.service.creer(
        noir.trim(),
        blanc.trim(),
        mode
      );

      // Ouvrir le plateau
      await this.ouvrirPartie(acces, couleur);
    }
    catch (error) {
      this.erreur.set(this.messageErreur(error));
    }
    finally {
      this.occupe.set(false);
    }
  }

  // Créer une partie locale
  async creer(
    nomNoir: string,
    nomBlanc: string
  ): Promise<void> {

    await this.creerPartie(
      nomNoir,
      nomBlanc,
      'Locale',
      null
    );
  }

  // Créer une partie contre l'ordinateur
  async creerContreOrdinateur(nom: string): Promise<void> {

    await this.creerPartie(
      nom,
      'Ordinateur',
      'Ordinateur',
      'Noir'
    );
  }

  // Créer une partie en ligne
  async creerEnLigne(nom: string): Promise<void> {

    await this.creerPartie(
      nom,
      '',
      'EnLigne',
      'Noir'
    );
  }

  // Rejoindre une partie en ligne
  async rejoindreEnLigne(
    id: string,
    nom: string
  ): Promise<void> {

    if (!id.trim() || !nom.trim()) {

      this.erreur.set(
        'Le code et le nom sont obligatoires.'
      );

      return;
    }

    if (this.occupe()) {
      return;
    }

    this.erreur.set('');
    this.occupe.set(true);

    try {
      const acces = await this.service.rejoindre(
        id.trim(),
        nom.trim()
      );

      // Le deuxième joueur utilise les pions blancs
      await this.ouvrirPartie(acces, 'Blanc');
    }
    catch (error) {

      if (
        error instanceof HttpErrorResponse &&
        error.status === 404
      ) {
        this.erreur.set(
          'Cette partie est introuvable.'
        );
      }
      else if (
        error instanceof HttpErrorResponse &&
        error.status === 409
      ) {
        this.erreur.set(
          'Cette partie est déjà complète ou annulée.'
        );
      }
      else {
        this.erreur.set(this.messageErreur(error));
      }
    }
    finally {
      this.occupe.set(false);
    }
  }

  // Ouvrir une partie existante
  private async ouvrirPartie(
    acces: Acces,
    couleur: Couleur | null
  ): Promise<void> {

    // Récupérer la partie sur le serveur
    const partie = await this.service.lire(acces.id);

    // Réinitialiser les informations
    this.acces.set(acces);
    this.couleur.set(couleur);
    this.selection.set(null);
    this.partage.set(false);
    this.confirmeSortie.set(false);

    // Réinitialiser le chronomètre
    this.finEstimee = 0;
    this.tempsAffiche.set(0);

    // Afficher le plateau
    this.afficherPartie(partie);
    this.ecran.set('jeu');

    // NOUVEAU : connecter SignalR en mode multijoueur
    if (
      partie.mode === 'EnLigne' &&
      !partie.partieTerminee
    ) {

      void this.signalR.connecter(
        partie.id,
        () => {

          // Actualiser dès qu'un joueur effectue une action
          void this.actualiser();

        }
      );
    }
    else {

      // Aucun SignalR pour le mode local ou ordinateur
      void this.signalR.deconnecter();
    }

    // Conserver la partie pour pouvoir la reprendre
    if (!partie.partieTerminee) {
      this.memoriserPartie(
        acces,
        partie,
        couleur
      );
    }
  }

  // Sauvegarder une partie dans le navigateur
  private memoriserPartie(
    acces: Acces,
    partie: Partie,
    couleur: Couleur | null
  ): void {

    let libelle =
      partie.joueurNoir + ' · ' +
      (partie.joueurBlanc || 'En attente');

    if (couleur !== null) {
      libelle += ' (' + couleur + ')';
    }

    const place: PlaceMemorisee = {
      acces,
      couleur,
      libelle
    };

    try {
      localStorage.setItem(
        cle(place),
        JSON.stringify(place)
      );

      this.places.set(placesLocales());
    }
    catch {
      this.erreur.set(
        'Impossible de mémoriser cette partie.'
      );
    }
  }

  // Supprimer une partie sauvegardée
  private oublierPartie(id: string): void {

    try {
      for (const place of placesLocales()) {

        if (place.acces.id === id) {
          localStorage.removeItem(cle(place));
        }
      }

      this.places.set(placesLocales());
    }
    catch {
      // Ignorer les erreurs du stockage
    }
  }

  // Afficher les nouvelles informations d'une partie
  private afficherPartie(partie: Partie): void {

    const anciennePartie = this.partie();

    // Vérifier si une nouvelle partie est ouverte
    const nouvellePartie =
      anciennePartie === null ||
      anciennePartie.id !== partie.id;

    // Réinitialiser la sélection si le tour change
    if (
      anciennePartie !== null &&
      (
        anciennePartie.id !== partie.id ||
        anciennePartie.couleurActive !== partie.couleurActive
      )
    ) {
      this.selection.set(null);
    }

    // Mettre à jour le plateau
    this.partie.set(partie);

    // Synchroniser le chronomètre
    this.synchroniserChrono(
      partie,
      nouvellePartie
    );

    // Retirer les parties terminées des sauvegardes
    if (partie.partieTerminee) {

      this.oublierPartie(partie.id);
      this.confirmeSortie.set(false);
      void this.signalR.deconnecter()
    }
  }

  // Reprendre une partie sauvegardée
  async reprendre(place: PlaceMemorisee): Promise<void> {

    if (this.occupe()) {
      return;
    }

    this.occupe.set(true);
    this.erreur.set('');

    try {
      await this.ouvrirPartie(
        place.acces,
        place.couleur
      );
    }
    catch (error) {

      if (
        error instanceof HttpErrorResponse &&
        error.status === 404
      ) {
        this.oublierPartie(place.acces.id);

        this.erreur.set(
          'Cette partie n’existe plus.'
        );
      }
      else {
        this.erreur.set(this.messageErreur(error));
      }
    }
    finally {
      this.occupe.set(false);
    }
  }

  // Vérifier les parties disponibles sur l'accueil
  private async verifierReprises(): Promise<void> {

    if (this.verificationEnCours) {
      return;
    }

    this.verificationEnCours = true;

    try {
      const places = placesLocales();

      // Éviter de vérifier deux fois le même identifiant
      const ids = [
        ...new Set(
          places.map(place => place.acces.id)
        )
      ];

      await Promise.all(
        ids.map(async id => {

          try {
            const partie = await this.service.lire(id);

            if (partie.partieTerminee) {
              this.oublierPartie(id);
            }
          }
          catch (error) {

            if (
              error instanceof HttpErrorResponse &&
              error.status === 404
            ) {
              this.oublierPartie(id);
            }
          }
        })
      );

      this.places.set(placesLocales());
    }
    finally {
      this.verificationEnCours = false;
    }
  }

  // Copier le lien d'invitation
  async copier(id: string): Promise<void> {

    try {
      const lien = new URL(
        location.pathname,
        location.origin
      );

      lien.searchParams.set('partie', id);

      await navigator.clipboard.writeText(
        lien.toString()
      );

      this.partage.set(true);
    }
    catch {
      this.erreur.set(
        'Impossible de copier le lien.'
      );
    }
  }

  // Synchroniser la partie depuis le serveur
  async actualiser(): Promise<void> {

    const partie = this.partie();

    if (
      partie === null ||
      partie.partieTerminee ||
      this.occupe() ||
      this.actualisationEnCours
    ) {
      return;
    }

    this.actualisationEnCours = true;

    try {
      // Récupérer l'état actuel depuis l'API
      const nouvellePartie = await this.service.lire(
        partie.id
      );

      // Vérifier que le joueur est toujours sur cette partie
      if (
        this.partie()?.id === partie.id &&
        !this.occupe()
      ) {
        this.afficherPartie(nouvellePartie);
      }
    }
    catch (error) {

      if (this.partie()?.id === partie.id) {

        if (
          error instanceof HttpErrorResponse &&
          error.status === 404
        ) {
          this.oublierPartie(partie.id);
          this.retourAccueil();

          this.erreur.set(
            'Cette partie n’existe plus sur le serveur.'
          );
        }
        else {
          this.erreur.set(
            'Impossible de communiquer avec l’API.'
          );
        }
      }
    }
    finally {
      this.actualisationEnCours = false;
    }
  }

  // Vérifier si le joueur peut interagir avec le plateau
  bloquee(partie: Partie): boolean {

    return (
      this.occupe() ||
      this.confirmeSortie() ||
      partie.partieTerminee ||
      partie.enAttente ||
      (
        this.couleur() !== null &&
        partie.couleurActive !== this.couleur()
      )
    );
  }

  // Gérer la sélection d'une case
  async choisir(position: Position): Promise<void> {

    const partie = this.partie();

    if (
      partie === null ||
      this.bloquee(partie)
    ) {
      return;
    }

    this.erreur.set('');

    // Récupérer le pion présent sur la case
    const occupant =
      partie.plateau[position.ligne][position.colonne];

    // Retrait supplémentaire après une capture
    if (partie.retraitEnAttente) {

      if (
        occupant !== null &&
        occupant !== partie.couleurActive
      ) {
        await this.retirer(position);
      }
      else {
        this.erreur.set(
          'Choisis un pion adverse à retirer.'
        );
      }

      return;
    }

    // Récupérer la case de départ
    const depart = this.selection();

    if (depart !== null) {

      // Annuler la sélection du même pion
      if (
        depart.ligne === position.ligne &&
        depart.colonne === position.colonne
      ) {
        this.selection.set(null);
        return;
      }

      // Sélectionner un autre pion du joueur
      if (occupant === partie.couleurActive) {

        this.selection.set(position);
        return;
      }

      // Vérifier si la case de destination est vide
      if (occupant !== null) {

        this.erreur.set(
          'La case est déjà occupée.'
        );

        return;
      }

      // Calculer la distance entre les cases
      const differenceLigne = Math.abs(
        position.ligne - depart.ligne
      );

      const differenceColonne = Math.abs(
        position.colonne - depart.colonne
      );

      let type: string;

      // Déplacement vers une case voisine
      if (
        differenceLigne + differenceColonne === 1
      ) {
        type = 'Deplacement';
      }

      // Capture par saut
      else if (
        (
          differenceLigne === 2 &&
          differenceColonne === 0
        ) ||
        (
          differenceLigne === 0 &&
          differenceColonne === 2
        )
      ) {
        type = 'Capture';
      }

      // Refuser les déplacements non autorisés
      else {
        this.erreur.set(
          'Déplacement non autorisé.'
        );

        return;
      }

      // Jouer le déplacement ou la capture
      await this.jouer(
        type,
        position,
        depart
      );

      return;
    }

    // Sélectionner un pion du joueur actif
    if (occupant === partie.couleurActive) {

      this.selection.set(position);
      return;
    }

    // Placer un pion sur une case vide
    if (occupant === null) {

      await this.jouer(
        'Placement',
        position,
        null
      );
    }
    else {
      this.erreur.set(
        'Ce pion appartient à l’adversaire.'
      );
    }
  }

  // Envoyer un coup au serveur
  async jouer(
    type: string,
    arrivee: Position,
    depart: Position | null
  ): Promise<void> {

    const acces = this.acces();

    if (
      acces === null ||
      this.occupe()
    ) {
      return;
    }

    this.occupe.set(true);
    this.erreur.set('');

    try {
      // Exécuter le coup du joueur
      const resultat = await this.service.jouer(
        acces,
        type,
        arrivee,
        depart
      );

      // Annuler la sélection
      this.selection.set(null);

      // Pause contre l'ordinateur
      // Après une capture, le retrait doit être fait d'abord
      if (type !== 'Capture') {

        await this.afficherTourOrdinateur(
          this.etapesDuResultat(resultat)
        );
      }

      // Récupérer le plateau après le coup
      const partie = await this.service.lire(
        acces.id
      );

      // Afficher le nouvel état
      if (this.acces()?.id === acces.id) {
        this.afficherPartie(partie);
      }
    }
    catch (error) {
      this.erreur.set(
        this.messageErreur(error)
      );
    }
    finally {
      this.occupe.set(false);
    }
  }

  // Retirer un pion adverse après une capture
  async retirer(position?: Position): Promise<void> {

    const acces = this.acces();
    const partieActuelle = this.partie();

    if (
      acces === null ||
      partieActuelle === null ||
      this.bloquee(partieActuelle)
    ) {
      return;
    }

    this.occupe.set(true);
    this.erreur.set('');

    try {
      // Effectuer le retrait
      const resultat = await this.service.retirer(
        acces,
        position
      );

      // Pause contre l'ordinateur
      await this.afficherTourOrdinateur(
        this.etapesDuResultat(resultat)
      );

      // Récupérer le plateau à jour
      const partie = await this.service.lire(
        acces.id
      );

      if (this.acces()?.id === acces.id) {

        this.afficherPartie(partie);
        this.selection.set(null);
      }
    }
    catch (error) {
      this.erreur.set(
        this.messageErreur(error)
      );
    }
    finally {
      this.occupe.set(false);
    }
  }

  // Demander confirmation avant d'abandonner
  demanderSortie(): void {

    if (!this.occupe()) {
      this.confirmeSortie.set(true);
    }
  }

  // Annuler l'abandon
  annulerSortie(): void {

    this.confirmeSortie.set(false);
  }

  // Abandonner une partie
  async quitter(): Promise<void> {

    const acces = this.acces();

    if (
      acces === null ||
      this.occupe()
    ) {
      return;
    }

    this.occupe.set(true);
    this.erreur.set('');

    try {
      // Informer le serveur
      await this.service.quitter(acces);

      // Retirer la partie des sauvegardes
      this.oublierPartie(acces.id);

      // Revenir à l'accueil
      this.fermerPartie();
    }
    catch (error) {
      this.erreur.set(
        this.messageErreur(error)
      );
    }
    finally {
      this.occupe.set(false);
    }
  }

  // Fermer l'affichage de la partie
  private fermerPartie(): void {

    // NOUVEAU : fermer SignalR lorsqu'on quitte le plateau
    void this.signalR.deconnecter();

    this.partie.set(null);
    this.acces.set(null);
    this.couleur.set(null);
    this.selection.set(null);
    this.partage.set(false);
    this.confirmeSortie.set(false);

    // Réinitialiser le chronomètre
    this.finEstimee = 0;
    this.tempsAffiche.set(0);

    // Réinitialiser l'accueil
    this.modeAccueil.set(null);
    this.ecran.set('accueil');
    this.places.set(placesLocales());

    // Vérifier les parties à reprendre
    void this.verifierReprises();
  }

  // Revenir à l'accueil sans abandonner
  retourAccueil(): void {

    if (this.occupe()) {
      return;
    }

    this.fermerPartie();
    this.erreur.set('');
  }

  // Convertir des secondes en minutes:secondes
  afficherTemps(secondes: number): string {

    const temps = Math.max(
      0,
      Math.floor(secondes)
    );

    const minutes = Math.floor(temps / 60);
    const reste = temps % 60;

    return (
      minutes.toString() +
      ':' +
      reste.toString().padStart(2, '0')
    );
  }

  // Afficher les erreurs provenant de l'API
  private messageErreur(error: unknown): string {

    if (error instanceof HttpErrorResponse) {

      if (
        typeof error.error === 'string' &&
        error.error.length > 0
      ) {
        return error.error;
      }

      if (error.status === 0) {
        return 'Impossible de joindre le serveur.';
      }
    }

    return 'Une erreur est survenue. Réessaie.';
  }
}
