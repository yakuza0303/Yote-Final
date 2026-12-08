using System;
using System.Collections.Generic;
using System.Text;

namespace Yote.Moteur
{
    public class Plateau
    {

        private Couleur?[,] cases;

        public Plateau()
        {
            cases = new Couleur?[5, 6];
        }

        public bool EstDansPlateau(Position position)
        {
            return position.Ligne >= 0 && position.Ligne < 5
                && position.Colonne >= 0 && position.Colonne < 6;
        }

        public bool EstLibre(Position position)
        {
            return EstDansPlateau(position)
                && cases[position.Ligne, position.Colonne] == null;
        }

        public Couleur? Occupant(Position position)
        {
            if (!EstDansPlateau(position))
            {
                throw new ArgumentOutOfRangeException();
            }

            return cases[position.Ligne, position.Colonne];
        }

        internal bool PlacerPion(Position position, Couleur couleur)
        {
            if (!EstLibre(position))
            {
                return false;
            }

            cases[position.Ligne, position.Colonne] = couleur;

            return true;
        }

        internal bool DeplacerPion(Position depart, Position arrivee)
        {
            if (!EstDansPlateau(depart))
            {
                return false;
            }

            if (cases[depart.Ligne, depart.Colonne] == null)
            {
                return false;
            }

            if (!EstLibre(arrivee))
            {
                return false;
            }

            cases[arrivee.Ligne, arrivee.Colonne] =
                cases[depart.Ligne, depart.Colonne];

            cases[depart.Ligne, depart.Colonne] = null;

            return true;
        }


        internal bool RetirerPion(Position position)
        {
            if (!EstDansPlateau(position))
            {
                return false;
            }

            if (cases[position.Ligne, position.Colonne] == null)
            {
                return false;
            }

            cases[position.Ligne, position.Colonne] = null;

            return true;
        }


        public int CompterPions(Couleur couleur)
        {
            int nombrePions = 0;

            for (int ligne = 0; ligne < cases.GetLength(0); ligne++)
            {
                for (int colonne = 0; colonne < cases.GetLength(1); colonne++)
                {
                    if (cases[ligne, colonne] == couleur)
                    {
                        nombrePions++;
                    }
                }
            }

            return nombrePions;
        }


    }
}
