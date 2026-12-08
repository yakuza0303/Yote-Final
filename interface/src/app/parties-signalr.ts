
import { Injectable } from '@angular/core';

import {
  HubConnection,
  HubConnectionBuilder
} from '@microsoft/signalr';

@Injectable({
  providedIn: 'root'
})
export class PartiesSignalR {

  private connexion: HubConnection | null = null;
  private generation = 0;

  // Connecter Angular à une partie en ligne
  async connecter(
    id: string,
    actualiser: () => void
  ): Promise<void> {

    const generation = ++this.generation;

    // Fermer l'ancienne connexion
    const ancienne = this.connexion;
    this.connexion = null;

    if (ancienne !== null) {
      await ancienne.stop();
    }

    if (generation !== this.generation) {
      return;
    }

    // Créer une connexion avec notre Hub C#
    const connexion = new HubConnectionBuilder()
      .withUrl('/parties-hub')
      .withAutomaticReconnect()
      .build();

    this.connexion = connexion;

    // Réagir lorsqu'une partie change
    connexion.on('PartieModifiee', () => {

      if (this.connexion === connexion) {
        actualiser();
      }
    });

    // Rejoindre le groupe après une reconnexion
    connexion.onreconnected(async () => {

      if (this.connexion !== connexion) {
        return;
      }

      try {
        await connexion.invoke('Suivre', id);

        if (this.connexion === connexion) {
          actualiser();
        }
      }
      catch (erreur) {
        console.error(
          'Erreur de reconnexion SignalR',
          erreur
        );
      }
    });

    try {
      // Démarrer la connexion
      await connexion.start();

      if (this.connexion !== connexion) {
        await connexion.stop();
        return;
      }

      // Suivre la partie sur le serveur
      await connexion.invoke('Suivre', id);

      // Récupérer le plateau à jour
      if (this.connexion === connexion) {
        actualiser();
      }
    }
    catch (erreur) {
      console.error(
        'Connexion SignalR impossible',
        erreur
      );

      if (this.connexion === connexion) {
        this.connexion = null;
        await connexion.stop();
      }
    }
  }

  // Fermer la connexion SignalR
  async deconnecter(): Promise<void> {

    ++this.generation;

    const connexion = this.connexion;
    this.connexion = null;

    if (connexion !== null) {
      await connexion.stop();
    }
  }
}
