namespace Yote.Api
{
    public class DemandeCreationPartie
    {
        public string NomJoueurNoir { get; set; } = "";
        public string NomJoueurBlanc { get; set; } = "";
        //Permettre a angular de choisir le mode 
        public string? Mode { get; set;}

    } 
}
