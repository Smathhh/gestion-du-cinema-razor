using CineManager.Services.Interface;

namespace CineManager.Services.IMPL
{
    public class FileValidator : IFileValidator
    {
        private static readonly string[] ExtensionsAutorisees = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long TailleMaxOctets = 2 * 1024 * 1024; 

        public bool EstExtensionAutorisee(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return false;
            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            return ExtensionsAutorisees.Contains(ext);
        }

        public bool EstTailleAutorisee(long taille)
        {
            return taille > 0 && taille <= TailleMaxOctets;
        }

        public bool ContientSignatureImageValide(Stream flux)
        {
            if (flux == null || !flux.CanRead) return false;

            long positionInitiale = 0;
            if (flux.CanSeek)
            {
                if (flux.Length < 12) return false;
                positionInitiale = flux.Position;
                flux.Position = 0;
            }

            byte[] header = new byte[12];
            int lus = 0;
            while (lus < header.Length)
            {
                int n = flux.Read(header, lus, header.Length - lus);
                if (n == 0) break;
                lus += n;
            }

            if (flux.CanSeek)
            {
                flux.Position = positionInitiale;
            }

            if (lus < 12) return false;

           
            if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
                return true;
            if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
                return true;

            if (header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
                return true;

            return false;
        }
    }
}