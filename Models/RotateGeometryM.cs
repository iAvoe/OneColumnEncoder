namespace OneColumnEncoder.Models;

/// <summary>
/// Geometry calculations for free (arbitrary-angle) rotation, shared by filters
/// that need the padded output size of a rotated frame.
/// </summary>
public static class RotateGeometryM
{
    // Rotated bounding box in radians; the result is rounded up to the next even dimension so
    // chroma-subsampled formats stay valid. Padding per side is (wPrime - w) >> 1 and
    // (hPrime - h) >> 1, which rotate's ow/oh handles by centering the rotated frame.
    public static (int Width, int Height) ComputeFreeRotatePaddedSize(
        int width, int height, int angleHundredths)
    {
        double theta = Math.Abs(angleHundredths) * Math.PI / (100.0 * 180.0);
        double cos = Math.Abs(Math.Cos(theta));
        double sin = Math.Abs(Math.Sin(theta));
        // The epsilon keeps exact right-angle rotations (notably 90° and 180°) from being
        // pushed over an integer boundary by double rounding residue and padded by 2 pixels.
        const double CeilingEpsilon = 1e-9;
        int paddedWidth = (int)Math.Ceiling(width * cos + height * sin - CeilingEpsilon);
        int paddedHeight = (int)Math.Ceiling(width * sin + height * cos - CeilingEpsilon);
        if ((paddedWidth & 1) != 0) paddedWidth++;
        if ((paddedHeight & 1) != 0) paddedHeight++;
        return (paddedWidth, paddedHeight);
    }
}
