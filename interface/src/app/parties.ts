
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';

// Définir les couleurs et les modes de jeu
export type Couleur = 'Noir' | 'Blanc';
export type Mode = 'Locale' | 'Ordinateur' | 'EnLigne';

// Représenter une position sur le plateau
export interface Position {
  ligne: number;
  colonne: number;
}

// Représenter les informations d'une partie
export interface Partie {
  id: string;
  joueurNoir: string;
  joueurBlanc: string;
  joueurActif: string;
  couleurActive: Couleur;
  pionsReserveNoir: number;
  pionsReserveBlanc: number;
  plateau: (Couleur | null)[][];
  retraitEnAttente: boolean;
  tempsRestantSecondes: number;
  partieTerminee: boolean;
  gagnant: Couleur | null;
  motifFin: string | null;
  mode: Mode;
  enAttente: boolean;
}

// Représenter les informations d'accès à une partie
export interface Acces {
  id: string;
  jeton?: string;
}

// Représenter le tableau d'honneur
export interface Bilan {
  top: {
    id: string;
    joueurNoir: string;
    joueurBlanc: string;
    gagnant: string;
    dureeSecondes: number;
  }[];
}

@Injectable({
  providedIn: 'root'
})
export class Parties {

  // Récupérer le service HTTP d'Angular
  private readonly http = inject(HttpClient);

  // Créer une nouvelle partie
  creer(nomJoueurNoir: string, nomJoueurBlanc: string, mode: Mode) {
    return firstValueFrom(
      this.http.post<Acces>('/api/parties', {
        nomJoueurNoir,
        nomJoueurBlanc,
        mode
      })
    );
  }

  // Rejoindre une partie en ligne
  rejoindre(id: string, nom: string) {
    return firstValueFrom(
      this.http.post<Acces>(`/api/parties/${id}/rejoindre`, {
        nom
      })
    );
  }

  // Récupérer les informations d'une partie
  lire(id: string) {
    return firstValueFrom(
      this.http.get<Partie>(`/api/parties/${id}`)
    );
  }

  // Envoyer un coup au moteur
  jouer(acces: Acces, type: string, arrivee: Position, depart: Position | null) {
    return this.action(acces, 'coups', {
      type,
      arrivee,
      depart
    });
  }

  // Retirer un pion adverse après une capture
  retirer(acces: Acces, position?: Position) {
    let type: string;

    // Déterminer le type de retrait
    if (position != null) {
      type = 'Plateau';
    }
    else {
      type = 'Reserve';
    }

    return this.action(acces, 'retraits', {
      type,
      position
    });
  }

  // Quitter ou abandonner une partie
  quitter(acces: Acces) {
    return this.action(acces, 'quitter', {});
  }

  // Récupérer les trois meilleures parties
  bilan() {
    return firstValueFrom(
      this.http.get<Bilan>('/api/bilan')
    );
  }

  // Envoyer une action à l'API
  private action(acces: Acces, chemin: string, corps: object) {

    // Préparer le jeton du joueur si nécessaire
    let headers;

    if (acces.jeton) {
      headers = {
        Authorization: `Bearer ${acces.jeton}`
      };
    }

    // Envoyer la requête HTTP
    return firstValueFrom(
      this.http.post<{ etapes?: Partie[] }>(
        `/api/parties/${acces.id}/${chemin}`,
        corps,
        { headers }
      )
    );
  }
}
