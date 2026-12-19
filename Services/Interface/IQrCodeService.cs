namespace CineManager.Services.Interface;

public interface IQrCodeService
{
    byte[] GenererPng(string contenu);
    string GenererDataUri(string contenu);
}
