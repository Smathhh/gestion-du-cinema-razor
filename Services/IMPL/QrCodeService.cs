using CineManager.Services.Interface;
using QRCoder;

namespace CineManager.Services.IMPL;

public class QrCodeService : IQrCodeService
{
    public byte[] GenererPng(string contenu)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(contenu, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(data);
        return qrCode.GetGraphic(pixelsPerModule: 8);
    }

    public string GenererDataUri(string contenu)
    {
        var bytes = GenererPng(contenu);
        return $"data:image/png;base64,{Convert.ToBase64String(bytes)}";
    }
}

