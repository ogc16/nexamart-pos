using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using QRCoder;
using ZXing;
using ZXing.Common;

namespace NexaMartPOS;

public static class QrService
{
    public const string ItemPrefix = "NEXAMART:ITEM:";
    public const string ReceiptPrefix = "NEXAMART:RECEIPT:";

    public static string ItemPayload(Product product) => ItemPrefix + product.Sku;

    public static string ReceiptPayload(DataRow sale)
    {
        string invoice = sale["InvoiceNo"].ToString();
        string date = Convert.ToDateTime(sale["SaleDate"]).ToString("yyyy-MM-dd HH:mm:ss");
        string total = Convert.ToDecimal(sale["Total"]).ToString("F2", CultureInfo.InvariantCulture);
        string signature = Fingerprint(invoice + "|" + date + "|" + total);
        return ReceiptPrefix + invoice + "|" + date + "|" + total + "|" + signature;
    }

    public static Bitmap Encode(string payload, int modulePixels = 7)
    {
        QRCodeGenerator generator = new QRCodeGenerator();
        QRCodeData data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
        QRCode code = new QRCode(data);
        return code.GetGraphic(modulePixels, Theme.Primary, Color.White, true);
    }

    public static string Decode(Bitmap image)
    {
        using Bitmap normalized = new Bitmap(image.Width, image.Height, PixelFormat.Format24bppRgb);
        using (Graphics graphics = Graphics.FromImage(normalized))
            graphics.DrawImage(image, new Rectangle(0, 0, image.Width, image.Height));

        BitmapData data = normalized.LockBits(
            new Rectangle(0, 0, normalized.Width, normalized.Height),
            ImageLockMode.ReadOnly,
            PixelFormat.Format24bppRgb);
        byte[] pixels = new byte[normalized.Width * normalized.Height * 3];
        try
        {
            for (int row = 0; row < normalized.Height; row++)
            {
                IntPtr sourceRow = IntPtr.Add(data.Scan0, row * data.Stride);
                Marshal.Copy(sourceRow, pixels, row * normalized.Width * 3, normalized.Width * 3);
            }
        }
        finally { normalized.UnlockBits(data); }

        BarcodeReaderGeneric reader = new BarcodeReaderGeneric
        {
            Options = new DecodingOptions
            {
                PossibleFormats = new List<BarcodeFormat> { BarcodeFormat.QR_CODE },
                TryHarder = true,
                TryInverted = true
            }
        };
        RGBLuminanceSource.BitmapFormat[] formats =
        {
            RGBLuminanceSource.BitmapFormat.BGR24,
            RGBLuminanceSource.BitmapFormat.RGB24
        };
        foreach (RGBLuminanceSource.BitmapFormat format in formats)
        {
            RGBLuminanceSource source = new RGBLuminanceSource(
                pixels, normalized.Width, normalized.Height, format);
            Result result = reader.Decode(source);
            if (result != null) return result.Text;
        }
        return null;
    }

    public static string SkuFromPayload(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload)) return string.Empty;
        string value = payload.Trim();
        return value.StartsWith(ItemPrefix, StringComparison.OrdinalIgnoreCase)
            ? value.Substring(ItemPrefix.Length).Trim()
            : value;
    }

    public static Bitmap ReceiptImage(string receiptText, string invoice, Bitmap qr) =>
        ReceiptImage(receiptText, invoice, qr, 560);

    /// <summary>
    /// Renders the receipt text as a thermal receipt image. 58mm thermal paper
    /// is roughly 220 pixels wide at 96 DPI, which keeps the printout narrow
    /// enough for the small thermal roll used at the counter.
    /// </summary>
    public static Bitmap ThermalReceiptImage(string receiptText, string invoice, Bitmap qr)
    {
        const int width = 220;
        const int lineHeight = 11;
        const int headerHeight = 150;
        string[] lines = receiptText.Split('\n');
        Bitmap bitmap = new Bitmap(width, headerHeight + lines.Length * lineHeight + 12);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.White);
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush band = new SolidBrush(Theme.Primary))
                graphics.FillRectangle(band, 0, 0, width, 46);
            using (Font titleFont = Theme.Sans(13F, FontStyle.Bold))
            using (SolidBrush titleBrush = new SolidBrush(Color.White))
                graphics.DrawString(LocaleService.ShopName.ToUpperInvariant() + " POS", titleFont, titleBrush,
                    new RectangleF(8, 13, width - 16, 18), new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
            using (Font small = Theme.Sans(7.5F, FontStyle.Bold))
            using (SolidBrush smallBrush = new SolidBrush(Color.White))
                graphics.DrawString("Scan to verify this receipt", small, smallBrush,
                    new RectangleF(8, 58, width - 16, 11), new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });

            int qrSize = 84;
            graphics.DrawImage(qr, new Rectangle(8, 72, qrSize, qrSize));

            using (Font mono = Theme.Sans(7.5F))
            using (SolidBrush textBrush = new SolidBrush(Theme.Text))
            {
                float y = 158;
                foreach (string line in lines)
                {
                    graphics.DrawString(line, mono, textBrush, new PointF(6, y));
                    y += lineHeight;
                }
            }
        }
        return bitmap;
    }

    private static Bitmap ReceiptImage(string receiptText, string invoice, Bitmap qr, int width)
    {
        int lineHeight = 13;
        int lines = receiptText.Split('\n').Length;
        int height = 200 + lines * lineHeight + 40;

        Bitmap bitmap = new Bitmap(width, height);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.White);
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush band = new SolidBrush(Theme.Primary))
                graphics.FillRectangle(band, 0, 0, width, 54);
            using (Font titleFont = Theme.Sans(17F, FontStyle.Bold))
                graphics.DrawString(LocaleService.ShopName + " POS", titleFont, Brushes.White, new PointF(16, 12));

            graphics.DrawImage(qr, new Rectangle(24, 72, 150, 150));
            using (Font noteFont = Theme.Sans(9F, FontStyle.Bold))
            using (SolidBrush noteBrush = new SolidBrush(Theme.Primary))
                graphics.DrawString("Scan to verify this receipt", noteFont, noteBrush, new PointF(24, 228));

            using (Font detailFont = Theme.Sans(9F))
            using (SolidBrush detailBrush = new SolidBrush(Theme.Text))
            {
                graphics.DrawString("Invoice: " + invoice, detailFont, detailBrush, new PointF(190, 78));
                graphics.DrawString("Verified by QR signature", detailFont, detailBrush, new PointF(190, 100));
                graphics.DrawString("Issued by " + LocaleService.ShopName, detailFont, detailBrush, new PointF(190, 122));
            }

            using Font mono = Theme.Sans(9F);
            using SolidBrush textBrush = new SolidBrush(Theme.Text);
            float y = 250;
            foreach (string line in receiptText.Split('\n'))
            {
                graphics.DrawString(line, mono, textBrush, new PointF(24, y));
                y += lineHeight;
            }
        }
        return bitmap;
    }

    public static Bitmap ItemLabel(Product product, Bitmap qr)
    {
        Bitmap bitmap = new Bitmap(320, 360);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.White);
            using SolidBrush band = new SolidBrush(Theme.Primary);
            graphics.FillRectangle(band, 0, 0, 320, 46);
            using Font title = Theme.Sans(13F, FontStyle.Bold);
            graphics.DrawString("NEXAMART", title, Brushes.White, new PointF(14, 11));

            graphics.DrawImage(qr, new Rectangle(60, 62, 200, 200));
            using Font nameFont = Theme.Sans(10F, FontStyle.Bold);
            using Font small = Theme.Sans(9F);
            using SolidBrush brush = new SolidBrush(Theme.Text);
            StringFormat centre = new StringFormat { Alignment = StringAlignment.Center };
            graphics.DrawString(product.Name, nameFont, brush, new RectangleF(8, 272, 304, 20), centre);
            graphics.DrawString(product.Sku + "   -   " + Theme.Money(product.Price), small, brush,
                new RectangleF(8, 298, 304, 18), centre);
            graphics.DrawString("Scan at the POS to add to cart", small, new SolidBrush(Theme.Muted),
                new RectangleF(8, 322, 304, 18), centre);
        }
        return bitmap;
    }

    private static string Fingerprint(string basis)
    {
        using SHA256 sha = SHA256.Create();
        byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(basis));
        StringBuilder builder = new StringBuilder();
        for (int i = 0; i < 6; i++) builder.Append(hash[i].ToString("X2", CultureInfo.InvariantCulture));
        return builder.ToString();
    }
}
