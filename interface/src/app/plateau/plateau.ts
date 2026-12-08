
import { Component, input, output } from '@angular/core';
import { Couleur, Position } from '../parties';

@Component({
  selector: 'app-plateau',
  templateUrl: './plateau.html',
  styleUrl: './plateau.css'
})
export class Plateau {

  // Recevoir les informations du plateau
  readonly cases = input.required<(Couleur | null)[][]>();

  // Recevoir la couleur du joueur actif
  readonly active = input.required<Couleur>();

  // Recevoir la position du pion sélectionné
  readonly selection = input<Position | null>(null);

  // Indiquer si un retrait supplémentaire est nécessaire
  readonly retrait = input(false);

  // Empêcher les clics lorsque le jeu est bloqué
  readonly verrouille = input(false);

  // Recevoir les cases à mettre en évidence
  readonly marques = input<Position[]>([]);

  // Envoyer la position choisie au composant principal
  readonly choisie = output<Position>();

  // Vérifier si une case doit être mise en évidence
  estMarquee(ligne: number, colonne: number): boolean {
    return this.marques().some(position =>
      position.ligne === ligne &&
      position.colonne === colonne
    );
  }

  // Déterminer l'indication à afficher sur une case
  indication(ligne: number, colonne: number): string | null {

    // Ne rien afficher si le plateau est bloqué
    if (this.verrouille()) {
      return null;
    }

    const plateau = this.cases();
    const occupant = plateau[ligne][colonne];

    // Indiquer les pions adverses pouvant être retirés
    if (this.retrait()) {
      if (occupant != null && occupant !== this.active()) {
        return 'Retrait';
      }

      return null;
    }

    // Récupérer le pion sélectionné
    const depart = this.selection();

    if (depart == null || occupant != null) {
      return null;
    }

    // Vérifier que le pion sélectionné appartient au joueur actif
    if (plateau[depart.ligne][depart.colonne] !== this.active()) {
      return null;
    }

    // Calculer la différence entre les deux positions
    const differenceLigne = ligne - depart.ligne;
    const differenceColonne = colonne - depart.colonne;

    // Les déplacements en diagonale sont interdits
    if (differenceLigne !== 0 && differenceColonne !== 0) {
      return null;
    }

    const distance =
      Math.abs(differenceLigne) + Math.abs(differenceColonne);

    // Déplacement simple
    if (distance === 1) {
      return 'Déplacement';
    }

    // Une capture nécessite un saut de deux cases
    if (distance !== 2) {
      return null;
    }

    // Récupérer le pion situé entre le départ et l'arrivée
    const milieu = plateau[
      depart.ligne + differenceLigne / 2
    ][
      depart.colonne + differenceColonne / 2
    ];

    // Vérifier la présence d'un pion adverse
    if (milieu != null && milieu !== this.active()) {
      return 'Capture';
    }

    return null;
  }
}
