namespace CineManager.Services.Interface
{
    public interface IFileValidator
    {
        bool EstExtensionAutorisee(string fileName);
        bool EstTailleAutorisee(long taille);
        bool ContientSignatureImageValide(Stream flux);
    }
}