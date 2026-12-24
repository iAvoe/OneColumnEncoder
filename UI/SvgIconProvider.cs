namespace OneColumnEncoder.UI;

internal static class SvgIconProvider
{
    public static ImageSource GlobeWarning { get; }
    public static ImageSource GlobeError { get; }
    public static ImageSource GlobeSuccess { get; }
    public static ImageSource Troubleshoot { get; }
    public static ImageSource AzureConsortium { get; }
    public static ImageSource AzureSearch { get; }
    public static ImageSource GameImport { get; }
    public static ImageSource GameSave { get; }
    public static ImageSource GameSetting { get; }
    public static ImageSource GameWaiting { get; }
    public static ImageSource GameWarning { get; }
    public static ImageSource GameXMark { get; }
    public static ImageSource GameCorrectMark { get; }
    public static ImageSource GameReplace { get; }
    public static ImageSource GameDelete { get; }
    public static ImageSource GameInfo { get; }
    public static ImageSource GamePaste { get; }
    public static ImageSource GameLocation { get; }
    public static ImageSource GamePhone { get; }
    public static ImageSource GamePlay { get; }
    public static ImageSource GamePause { get; }
    public static ImageSource GameFork { get; }
    public static ImageSource GameRefresh { get; }
    public static ImageSource GameFilter { get; }
    public static ImageSource GameScan { get; }
    public static ImageSource GameDoc { get; }
    public static ImageSource GameCopy { get; }
    public static ImageSource GamePlus { get; }
    public static ImageSource GameLightning { get; }
    public static ImageSource GameUndo { get; }
    public static ImageSource GameRedo { get; }
    public static ImageSource GameSort { get; }
    public static ImageSource GameMenu { get; }
    public static ImageSource GameGavel { get; }
    public static ImageSource GameFolder { get; }
    public static ImageSource GameClip { get; }
    public static ImageSource GameSelect { get; }
    public static ImageSource GameCode { get; }
    public static ImageSource TePlay { get; }
    public static ImageSource GameAlignHCenter { get; }
    public static ImageSource GameAlignHLeft { get; }
    public static ImageSource GameAlignHRight { get; }
    public static ImageSource GameAlignVBottom { get; }
    public static ImageSource GameAlignVCenter { get; }
    public static ImageSource GameAlignVTop { get; }
    public static ImageSource GameRestore { get; }
    public static ImageSource GameEyedropper { get; }
    public static ImageSource GamePrevFrame { get; }
    public static ImageSource GameNextFrame { get; }
    public static ImageSource GameHistogram { get; }

    private static SolidColorBrush Brush(string hex) =>
        new((Color)ColorConverter.ConvertFromString(hex)!);

    private static Color Color(string hex) =>
        (Color)ColorConverter.ConvertFromString(hex)!;

    private static void Add(DrawingGroup g, string path, Brush brush) =>
        g.Children.Add(new GeometryDrawing(brush, null, Geometry.Parse(path)));

    private static void Add(DrawingGroup g, Geometry geometry, Brush brush) =>
        g.Children.Add(new GeometryDrawing(brush, null, geometry));

    private static void Add(DrawingGroup g, Geometry geometry, Pen pen) =>
        g.Children.Add(new GeometryDrawing(null, pen, geometry));

    private static StreamGeometry Polygon(string points)
    {
        StreamGeometry geometry = new();
        using StreamGeometryContext ctx = geometry.Open();
        string[] items = points.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < items.Length; i += 2)
        {
            Point point = new(
                double.Parse(items[i], CultureInfo.InvariantCulture),
                double.Parse(items[i + 1], CultureInfo.InvariantCulture));
            if (i == 0) ctx.BeginFigure(point, true, true);
            else ctx.LineTo(point, true, false);
        }

        geometry.Freeze();
        return geometry;
    }

    private static RectangleGeometry Rect(double x, double y, double width, double height, double rx = 0, Transform? transform = null)
    {
        RectangleGeometry geometry = new(new Rect(x, y, width, height), rx, rx, transform);
        geometry.Freeze();
        return geometry;
    }

    private static RectangleGeometry CreateBounds(double size)
    {
        RectangleGeometry g = new(new Rect(0, 0, size, size));
        g.Freeze();
        return g;
    }

    private static readonly RectangleGeometry SharedBounds10 = CreateBounds(10);

    private static LinearGradientBrush MakeLinearGradient(
        Point start, Point end, (string color, double offset)[] stops)
    {
        LinearGradientBrush brush = new()
        {
            MappingMode = BrushMappingMode.Absolute,
            StartPoint = start,
            EndPoint = end
        };
        foreach (var (color, offset) in stops)
            brush.GradientStops.Add(new GradientStop(Color(color), offset));
        brush.Freeze();
        return brush;
    }

    private static void AddGlobeBase(DrawingGroup g, Brush stroke, Brush fill)
    {
        Add(g, "M9.3,14.752c0-.154-.613-.154-.613,0a1.656,1.656,0,0,1-1.636,1.8h3.882A1.655,1.655,0,0,1,9.3,14.752Z", stroke);
        Add(g, "M13.335,1.1a.571.571,0,0,1,.807,0l.026.028A8.32,8.32,0,0,1,2.432,12.858a.57.57,0,0,1-.049-.8l.025-.026h0A.571.571,0,0,1,3.19,12,7.178,7.178,0,0,0,13.312,1.882.573.573,0,0,1,13.335,1.1Z", fill);
        Add(g, "M11.946,17.5h-5.9a.476.476,0,0,1-.476-.476h0a.476.476,0,0,1,.476-.476h5.9a.476.476,0,0,1,.475.476h0A.476.476,0,0,1,11.946,17.5Z", fill);
    }

    static SvgIconProvider()
    {
        // These colors are within SVG
        Brush gray999 = Brush("#999");
        Brush graya3 = Brush("#a3a3a3");
        Brush orange = Brush("#F68819");
        Brush white = Brush("#f2f2f2");
        // Brush red = Brush("#95000E");
        Brush blue1 = Brush("#198ab3");
        Brush blue2 = Brush("#32d4f5");
        Brush purple1 = Brush("#773adc");
        Brush purple2 = Brush("#552f99");
        Brush purple3 = Brush("#b796f9");
        Brush purple4 = Brush("#a67af4");
        Brush green1 = Brush("#5e9624");
        Brush green2 = Brush("#76bc2d");
        Brush teal1 = Brush("#258277");
        Brush teal2 = Brush("#37c2b1");
        Brush teal3 = Brush("#32bedd");
        Brush teal4 = Brush("#207067");
        Brush orange2 = Brush("#d15900");
        Brush orange3 = Brush("#f78d1e");
        Brush orange4 = Brush("#ffb34d");
        Brush mint = Brush("#42e8ca");
        Brush lime = Brush("#b4ec36");

        DrawingGroup azureConsortium = new();
        Add(azureConsortium, Polygon("12.1 2.05 12.1 5.85 8.9 7.75 8.9 3.95 12.1 2.05"), purple1);
        Add(azureConsortium, "M10.7,4.062c.439-.263.7-.088.7.439a1.776,1.776,0,0,1-.7,1.228c-.351.263-.7.088-.7-.439A1.776,1.776,0,0,1,10.7,4.062Z", purple2);
        Add(azureConsortium, Polygon("12.1 2.05 8.9 3.95 5.6 2.05 8.9 0.15 12.1 2.05"), purple3);
        Add(azureConsortium, Polygon("8.9 3.95 8.9 7.75 5.6 5.85 5.6 2.05 8.9 3.95"), purple4);
        Add(azureConsortium, "M7.116,4.05c-.4-.2-.8,0-.8.4a1.441,1.441,0,0,0,.8,1.3c.4.2.8,0,.8-.4A1.653,1.653,0,0,0,7.116,4.05Z", purple1);
        Add(azureConsortium, Polygon("17.8 7.05 17.8 10.85 14.6 12.75 14.6 8.95 17.8 7.05"), green1);
        Add(azureConsortium, Polygon("14.6 8.95 14.6 12.75 11.4 10.85 11.4 7.05 14.6 8.95"), green2);
        Add(azureConsortium, "M13.1,9.25c-.4-.2-.8,0-.8.4a1.441,1.441,0,0,0,.8,1.3c.4.2.8,0,.8-.4A1.653,1.653,0,0,0,13.1,9.25Z", green1);
        Add(azureConsortium, "M13.137,6.073A5.151,5.151,0,0,0,11.2,4.65a.517.517,0,0,0-.7.3.446.446,0,0,0,.3.6,4.256,4.256,0,0,1,1.459,1.017Z", teal3);
        Add(azureConsortium, "M13.134,8.079c.018.059.051.111.066.171l.12-.06Z", teal3);
        Add(azureConsortium, Polygon("6.7 7.25 6.7 10.95 3.4 12.85 3.4 9.15 6.7 7.25"), teal1);
        Add(azureConsortium, Polygon("3.4 9.15 3.4 12.85 0.2 10.95 0.2 7.25 3.4 9.15"), teal2);
        Add(azureConsortium, "M7.4,4.95a.67.67,0,0,0-.8-.3A6.6,6.6,0,0,0,4.742,6.123L5.8,6.729A4.646,4.646,0,0,1,7.1,5.75.67.67,0,0,0,7.4,4.95Z", teal3);
        Add(azureConsortium, Polygon("12.4 12.15 12.4 15.95 9.2 17.85 9.2 14.05 12.4 12.15"), orange2);
        Add(azureConsortium, Polygon("9.2 14.05 9.2 17.85 6 15.95 6 12.15 9.2 14.05"), orange3);
        Add(azureConsortium, "M13.2,10.05a.521.521,0,0,0-.8.1,5.26,5.26,0,0,1-1.339,1.205l.966.573A5.972,5.972,0,0,0,13.3,10.85.521.521,0,0,0,13.2,10.05Z", teal3);
        Add(azureConsortium, "M5.212,9.188c.456-.249.788-.041.788.456a1.809,1.809,0,0,1-.788,1.368c-.455.249-.787.041-.787-.456A1.7,1.7,0,0,1,5.212,9.188Z", teal4);
        Add(azureConsortium, "M7.423,11.305A4.264,4.264,0,0,1,5.8,10.05a.529.529,0,0,0-.8-.1.529.529,0,0,0-.1.8,5.524,5.524,0,0,0,1.379,1.235Z", teal3);
        Add(azureConsortium, Polygon("12.4 12.15 9.2 14.05 6 12.15 9.2 10.25 12.4 12.15"), orange4);
        Add(azureConsortium, Polygon("6.7 7.25 3.4 9.15 0.2 7.25 3.4 5.35 6.7 7.25"), mint);
        Add(azureConsortium, Polygon("17.8 7.05 14.6 8.95 11.4 7.05 14.6 5.25 17.8 7.05"), lime);
        AzureConsortium = new DrawingImage(azureConsortium);

        DrawingGroup azureSearch = new();
        Add(azureSearch, Rect(-0.375, 12.598, 9.73, 2.216, 1.036, new RotateTransform(-45, 4.49, 13.706)), blue1);
        RadialGradientBrush searchGradient = new()
        {
            Center = new Point(10.629, 7.175),
            GradientOrigin = new Point(10.629, 7.175),
            RadiusX = 6.675,
            RadiusY = 6.675
        };
        searchGradient.GradientStops.Add(new GradientStop(Color("#32d4f5"), 0.225));
        searchGradient.GradientStops.Add(new GradientStop(Color("#32d2f2"), 0.59));
        searchGradient.GradientStops.Add(new GradientStop(Color("#32caea"), 0.825));
        searchGradient.GradientStops.Add(new GradientStop(Color("#32bedd"), 1));
        searchGradient.Freeze();
        Add(azureSearch, new EllipseGeometry(new Point(10.629, 7.175), 6.675, 6.675), searchGradient);
        Add(azureSearch, new EllipseGeometry(new Point(10.615, 7.056), 5.243, 5.243), white);
        Add(azureSearch, "M5.535,8.353S6.97,1.171,13.676,2.8a5.14,5.14,0,0,0-6.186.047A5.121,5.121,0,0,0,5.535,8.353Z", Brush("#c3f1ff"));
        AzureSearch = new DrawingImage(azureSearch);

        EllipseGeometry globeEllipse = new(new Point(7.871, 6.563), 6.063, 6.063);

        DrawingGroup azureGlobeWarning = new();
        AddGlobeBase(azureGlobeWarning, gray999, graya3);
        Add(azureGlobeWarning, globeEllipse, MakeLinearGradient(
            new Point(4.491, 4.492), new Point(13.066, 13.067),
            [("#d15900", 0), ("#f68819", 0.82)]));
        Add(azureGlobeWarning, "M4.15,9.515h7.562a.293.293,0,0,0,.251-.443L8.183,2.717a.293.293,0,0,0-.5,0L3.9,9.072A.293.293,0,0,0,4.15,9.515Z", white);
        Add(azureGlobeWarning, "M8.254,7.571H7.608a.146.146,0,0,1-.152-.134L7.387,4.491a.144.144,0,0,1,.151-.14h.786a.144.144,0,0,1,.151.14L8.406,7.437A.146.146,0,0,1,8.254,7.571Z", orange);
        Add(azureGlobeWarning, new EllipseGeometry(new Point(7.931, 8.451), 0.516, 0.516), orange);
        GlobeWarning = new DrawingImage(azureGlobeWarning);

        DrawingGroup azureGlobeError = new();
        AddGlobeBase(azureGlobeError, gray999, graya3);
        Add(azureGlobeError, globeEllipse, MakeLinearGradient(
            new Point(4.491, 4.492), new Point(13.066, 13.067),
            [("#7f000d", 0), ("#c10015", 0.82)]));
        Add(azureGlobeError, "M8.391,8.105H7.256a.255.255,0,0,1-.265-.236L6.869,2.705a.254.254,0,0,1,.266-.246H8.512a.254.254,0,0,1,.266.246L8.656,7.869A.255.255,0,0,1,8.391,8.105Z", white);
        Add(azureGlobeError, new EllipseGeometry(new Point(7.823, 9.647), 0.905, 0.905), white);
        GlobeError = new DrawingImage(azureGlobeError);

        DrawingGroup azureGlobeSuccess = new();
        AddGlobeBase(azureGlobeSuccess, gray999, graya3);
        Add(azureGlobeSuccess, globeEllipse, MakeLinearGradient(
            new Point(4.491, 4.492), new Point(13.066, 13.067),
            [("#5e9624", 0), ("#76bc2d", 0.82)]));
        Geometry successBar1 = Geometry.Parse("M5.093,5.875h.788a.243.243,0,0,1,.243.243V9.247a.243.243,0,0,1-.243.243H5.336a.243.243,0,0,1-.243-.243V5.875A0,0,0,0,1,5.093,5.875Z").Clone();
        successBar1.Transform = new TransformGroup
        {
            Children =
            [
                new RotateTransform(135),
                new TranslateTransform(15.006, 9.149)
            ]
        };
        Add(azureGlobeSuccess, successBar1, white);
        Geometry successBar2 = Geometry.Parse("M8.525,2.615h.788a0,0,0,0,1,0,0v7.2a.243.243,0,0,1-.243.243H8.525a.243.243,0,0,1-.243-.243V2.857a.243.243,0,0,1,.243-.243Z").Clone();
        successBar2.Transform = new TransformGroup
        {
            Children =
            [
                new RotateTransform(-135),
                new TranslateTransform(10.54, 17.034)
            ]
        };
        Add(azureGlobeSuccess, successBar2, white);
        GlobeSuccess = new DrawingImage(azureGlobeSuccess);

        DrawingGroup azureTroubleshoot = new();
        Add(azureTroubleshoot, "M14.37,4.17l.08.07a.14.14,0,0,0,.19,0l.74-.62,1.34-2.21a.14.14,0,0,0,0-.17L16.49,1a.14.14,0,0,0-.17,0L14.21,2.43l-.6.77a.14.14,0,0,0,0,.18l.08.08L9.33,8,8.43,7l-1,1A1.81,1.81,0,0,1,7,9.51a1.57,1.57,0,0,1-1.37.5L1.34,14.36a.27.27,0,0,0,0,.39l2.08,2.16a.27.27,0,0,0,.4,0L8,12.55a1.72,1.72,0,0,1,.5-1.44,1.6,1.6,0,0,1,1.37-.5l1-1L10,8.64Z", blue1);
        Add(azureTroubleshoot, "M16.1,14.07l-1-1.07L8.42,6.15h0l-.33-.36a3.72,3.72,0,0,0-.87-3.64,3.43,3.43,0,0,0-3.09-1,.15.15,0,0,0-.08.24L5.79,3.16a.15.15,0,0,1,0,.14L5.37,5.11a.14.14,0,0,1-.1.1L3.49,5.7a.14.14,0,0,1-.14,0L1.66,3.91A.14.14,0,0,0,1.42,4a3.63,3.63,0,0,0,1,3.18,3.37,3.37,0,0,0,3.37.9l.06.07.38.39h0l7.61,8a1.58,1.58,0,0,0,2.22.08l.08-.08a1.68,1.68,0,0,0,.47-1.2A1.85,1.85,0,0,0,16.1,14.07Z", blue2);
        Troubleshoot = new DrawingImage(azureTroubleshoot);

        DrawingGroup gameImport = new();
        Add(gameImport, "M2.99951 6.46533C2.99951 6.6987 2.99951 6.81539 3.04671 6.90373C3.08401 6.97355 3.1412 7.03073 3.21102 7.06804C3.29936 7.11523 3.41604 7.11523 3.64941 7.11523H6.34961C6.58298 7.11523 6.69967 7.11523 6.788 7.06804C6.85783 7.03073 6.91501 6.97355 6.95232 6.90373C6.99951 6.81539 6.99951 6.6987 6.99951 6.46533V6.41553C6.99951 6.22906 6.99951 6.13582 7.02999 6.06229C7.07059 5.96433 7.14841 5.8865 7.24637 5.84591C7.31991 5.81543 7.41314 5.81543 7.59961 5.81543C7.78608 5.81543 7.87931 5.81543 7.95285 5.84591C8.05081 5.8865 8.12863 5.96433 8.16923 6.06229C8.19971 6.13582 8.19971 6.22906 8.19971 6.41553V7.51562C8.1996 7.95732 7.84161 8.31536 7.3999 8.31543H2.6001C2.15833 8.31543 1.8004 7.95736 1.80029 7.51562V6.41504C1.80029 6.22903 1.80029 6.13602 1.83062 6.06264C1.87123 5.9644 1.94926 5.88636 2.0475 5.84576C2.12089 5.81543 2.21389 5.81543 2.3999 5.81543C2.58591 5.81543 2.67892 5.81543 2.7523 5.84576C2.85054 5.88636 2.92858 5.9644 2.96918 6.06264C2.99951 6.13602 2.99951 6.22903 2.99951 6.41504V6.46533ZM5.19678 1.68457C5.528 1.68457 5.79713 1.95301 5.79736 2.28418V2.34509C5.79736 2.66245 5.79736 2.82113 5.88045 2.92902C5.89322 2.94561 5.90422 2.95792 5.91927 2.97248C6.01715 3.06715 6.19681 3.08745 6.55612 3.12804C6.74502 3.14938 6.87136 3.19005 6.95361 3.26758C7.06737 3.37487 7.13446 3.52248 7.14111 3.67871C7.15122 3.91679 6.90964 4.19576 6.42627 4.75391L5.85889 5.40918C5.48053 5.84607 5.29102 6.06509 5.04834 6.08594C5.01432 6.08883 4.97982 6.08886 4.9458 6.08594C4.70319 6.06497 4.5136 5.84605 4.13525 5.40918L3.56885 4.75391C3.0854 4.19567 2.84292 3.91681 2.85303 3.67871C2.85967 3.52247 2.92774 3.37487 3.0415 3.26758C3.12366 3.19024 3.2497 3.14958 3.43805 3.12819C3.79745 3.08738 3.97715 3.06698 4.07496 2.97232C4.09001 2.95776 4.10098 2.94546 4.11376 2.92886C4.19678 2.821 4.19678 2.66237 4.19678 2.3451V2.28418C4.19701 1.95301 4.46614 1.68457 4.79736 1.68457H5.19678Z", white);
        SetBounds(gameImport);
        GameImport = new DrawingImage(gameImport);

        DrawingGroup gameSave = new();
        Add(gameSave, "M5.47461 2.34763C5.85809 2.34763 6.0502 2.34727 6.22363 2.41403C6.24904 2.42382 6.2743 2.43443 6.29883 2.44626C6.46613 2.52693 6.59714 2.66705 6.85938 2.94626L7.28516 3.39938C7.52568 3.65548 7.64584 3.78376 7.71484 3.9404C7.72497 3.9634 7.7348 3.98701 7.74316 4.01071C7.8001 4.17217 7.79978 4.34858 7.7998 4.70016V6.13181C7.79985 6.80929 7.80033 7.1485 7.6084 7.37302C7.58116 7.40487 7.55142 7.43468 7.51953 7.46188C7.29483 7.65355 6.95571 7.65306 6.27832 7.65231L3.71875 7.64938C3.04272 7.64864 2.7046 7.64765 2.48047 7.45602C2.44864 7.42881 2.41878 7.39902 2.3916 7.36716C2.20034 7.14281 2.2002 6.80477 2.2002 6.12888V3.86716C2.2002 3.19065 2.19998 2.85229 2.3916 2.6279C2.41882 2.59603 2.4486 2.56625 2.48047 2.53903C2.70486 2.34744 3.04323 2.34763 3.71973 2.34763H5.47461ZM5 5.15036C4.50302 5.15036 4.09974 5.55283 4.09961 6.04977C4.09961 6.54683 4.50294 6.95016 5 6.95016C5.49705 6.95016 5.90039 6.54683 5.90039 6.04977C5.90026 5.55283 5.49698 5.15036 5 5.15036ZM3.59961 3.04977C3.2132 3.04999 2.90041 3.36352 2.90039 3.74997C2.90039 4.13644 3.21319 4.44995 3.59961 4.45016H5.2002C5.58671 4.45006 5.90039 4.1365 5.90039 3.74997C5.90037 3.36345 5.58669 3.04988 5.2002 3.04977H3.59961Z", white);
        SetBounds(gameSave);
        GameSave = new DrawingImage(gameSave);

        DrawingGroup gameSetting = new();
        Add(gameSetting, "M3.40039 2C3.78681 2.00021 4.10059 2.31373 4.10059 2.7002V5.01611C4.10059 5.13817 4.10059 5.1992 4.13315 5.24018C4.13804 5.24633 4.14258 5.25125 4.14833 5.2566C4.18662 5.29228 4.2528 5.2975 4.38516 5.30793C4.51011 5.31777 4.59418 5.34112 4.65918 5.39648C4.67511 5.41009 4.69049 5.42547 4.7041 5.44141C4.79966 5.55359 4.7998 5.72263 4.7998 6.06055V6.14062C4.7998 6.47855 4.79966 6.64758 4.7041 6.75977C4.69049 6.7757 4.67511 6.79108 4.65918 6.80469C4.59418 6.86005 4.51011 6.88303 4.38517 6.89259C4.25297 6.9027 4.18687 6.90776 4.14847 6.94345C4.14271 6.9488 4.13814 6.95374 4.13325 6.95988C4.10059 7.0009 4.10059 7.06196 4.10059 7.18409V7.2998C4.10049 7.68619 3.78675 7.99979 3.40039 8C3.01385 8 2.70029 7.68632 2.7002 7.2998V7.1841C2.7002 7.06193 2.7002 7.00084 2.66751 6.95982C2.66261 6.95368 2.65803 6.94873 2.65227 6.94339C2.61384 6.90769 2.54776 6.90268 2.4156 6.89266C2.29013 6.88315 2.20579 6.86019 2.14062 6.80469C2.12469 6.79108 2.10931 6.7757 2.0957 6.75977C2.00014 6.64758 2 6.47855 2 6.14062V6.06055C2 5.72263 2.00014 5.55359 2.0957 5.44141C2.10931 5.42547 2.12469 5.41009 2.14062 5.39648C2.20579 5.34098 2.29013 5.31765 2.41561 5.30785C2.54793 5.29752 2.61408 5.29235 2.65241 5.25667C2.65816 5.25132 2.66271 5.24639 2.6676 5.24024C2.7002 5.19925 2.7002 5.1382 2.7002 5.0161V2.7002C2.7002 2.3136 3.01379 2 3.40039 2ZM6.60059 2C6.98692 2.00032 7.30078 2.31379 7.30078 2.7002V2.81591C7.30078 2.93798 7.30078 2.99901 7.33335 3.03999C7.33823 3.04613 7.34278 3.05105 7.34852 3.05641C7.38682 3.09209 7.453 3.0973 7.58535 3.10773C7.7103 3.11757 7.79438 3.14092 7.85938 3.19629C7.87531 3.2099 7.89069 3.22528 7.9043 3.24121C7.99986 3.3534 8 3.52243 8 3.86035V3.94043C8 4.27835 7.99986 4.44738 7.9043 4.55957C7.89069 4.5755 7.87531 4.59088 7.85938 4.60449C7.79438 4.65985 7.71031 4.68283 7.58536 4.69239C7.45316 4.70251 7.38706 4.70757 7.34866 4.74326C7.34291 4.7486 7.33833 4.75354 7.33344 4.75969C7.30078 4.8007 7.30078 4.86176 7.30078 4.98389V7.2998C7.30068 7.68612 6.98686 7.99968 6.60059 8C6.21405 8 5.90049 7.68632 5.90039 7.2998V4.9839C5.90039 4.86173 5.90039 4.80065 5.8677 4.75963C5.86281 4.75348 5.85822 4.74854 5.85247 4.74319C5.81404 4.7075 5.74796 4.70249 5.6158 4.69247C5.49032 4.68295 5.40598 4.66 5.34082 4.60449C5.32489 4.59088 5.30951 4.5755 5.2959 4.55957C5.20034 4.44738 5.2002 4.27835 5.2002 3.94043V3.86035C5.2002 3.52243 5.20034 3.3534 5.2959 3.24121C5.30951 3.22528 5.32489 3.2099 5.34082 3.19629C5.40599 3.14078 5.49033 3.11746 5.61581 3.10766C5.74812 3.09732 5.81428 3.09216 5.85261 3.05647C5.85835 3.05112 5.86291 3.04619 5.8678 3.04005C5.90039 2.99906 5.90039 2.93801 5.90039 2.8159V2.7002C5.90039 2.3136 6.21399 2 6.60059 2Z", white);
        SetBounds(gameSetting);
        GameSetting = new DrawingImage(gameSetting);

        DrawingGroup gameWaiting = new();
        Add(gameWaiting, "M7.11353 3.74072C7.33971 3.5825 7.65147 3.63669 7.80981 3.86279C7.96791 4.08887 7.91259 4.40069 7.68677 4.55908C7.60719 4.61479 7.58096 4.71933 7.62451 4.80616L7.85767 5.271C7.95628 5.46851 7.8764 5.70931 7.67896 5.80811C7.48143 5.90687 7.24071 5.82586 7.14185 5.62842L7.00952 5.36331C6.94201 5.22806 6.90825 5.16044 6.85292 5.13037C6.8421 5.12449 6.83303 5.12053 6.82136 5.1166C6.76169 5.09647 6.69136 5.11705 6.5507 5.15822C6.35758 5.21474 6.26101 5.243 6.22078 5.29992C6.21299 5.31094 6.20752 5.32048 6.20195 5.33277C6.17316 5.39625 6.19371 5.47846 6.23482 5.64289L6.28735 5.85303C6.34081 6.06728 6.21059 6.28482 5.99634 6.33838C5.7823 6.39163 5.56471 6.26128 5.51099 6.04736L5.4102 5.64309C5.37663 5.50846 5.35985 5.44114 5.31376 5.40008C5.30694 5.39401 5.30033 5.38886 5.29277 5.38375C5.24164 5.34917 5.16953 5.34946 5.02531 5.35005C5.01698 5.35008 5.00863 5.3501 5.00024 5.3501C4.99122 5.3501 4.98223 5.35008 4.97327 5.35004C4.82904 5.34943 4.75693 5.34913 4.70579 5.38371C4.69822 5.38882 4.69161 5.39397 4.68479 5.40004C4.63869 5.4411 4.6219 5.50845 4.58833 5.64314L4.48755 6.04736C4.43377 6.26111 4.21708 6.39148 4.00317 6.33838C3.7889 6.28481 3.65867 6.0673 3.71216 5.85303L3.76439 5.64271C3.80525 5.47819 3.82569 5.39593 3.79674 5.33245C3.79121 5.32034 3.78581 5.31093 3.77813 5.30005C3.73788 5.24306 3.64129 5.21481 3.44811 5.1583C3.30717 5.11707 3.2367 5.09646 3.17695 5.11669C3.16542 5.12059 3.15647 5.1245 3.14577 5.1303C3.09032 5.16037 3.0565 5.22811 2.98887 5.36361L2.85669 5.62842C2.75786 5.8257 2.518 5.90661 2.32056 5.80811C2.12324 5.70928 2.0433 5.46845 2.14185 5.271L2.37415 4.80492C2.41709 4.71875 2.3916 4.61431 2.31274 4.55908C2.08691 4.40063 2.03243 4.08886 2.19067 3.86279C2.34913 3.63695 2.66089 3.58247 2.88696 3.74072C3.08805 3.88155 3.22277 4.00638 3.51294 4.12451C3.7984 4.24065 4.24933 4.3501 5.00024 4.3501C5.75101 4.35004 6.2012 4.24065 6.48657 4.12451C6.7771 4.00624 6.91205 3.88175 7.11353 3.74072Z", white);
        SetBounds(gameWaiting);
        GameWaiting = new DrawingImage(gameWaiting);

        DrawingGroup gameWarning = new();
        Add(gameWarning, new EllipseGeometry(new Point(3.39998, 7.45), 0.8, 0.8), white);
        Add(gameWarning, "M2.39996 2.65C2.39996 2.20817 2.75814 1.75 3.39996 1.75C4.04179 1.75 4.39996 2.20817 4.39996 2.65C4.39996 3.09183 4.19996 4.70817 4.09996 5.15C3.99996 5.59183 3.84179 5.95 3.39996 5.95C2.95814 5.95 2.79996 5.59183 2.69996 5.15C2.59996 4.70817 2.39996 3.09183 2.39996 2.65Z", white);
        Add(gameWarning, new EllipseGeometry(new Point(6.60005, 7.45), 0.8, 0.8), white);
        Add(gameWarning, "M5.60004 2.65C5.60004 2.20817 5.95821 1.75 6.60004 1.75C7.24186 1.75 7.60004 2.20817 7.60004 2.65C7.60004 3.09183 7.40004 4.70817 7.30004 5.15C7.20004 5.59183 7.04186 5.95 6.60004 5.95C6.15821 5.95 6.00004 5.59183 5.90004 5.15C5.80004 4.70817 5.60004 3.09183 5.60004 2.65Z", white);
        SetBounds(gameWarning);
        GameWarning = new DrawingImage(gameWarning);

        DrawingGroup gameXMark = new();
        Add(gameXMark, "M6.3435 2.66698C6.61678 2.39384 7.06039 2.39296 7.33373 2.666C7.6068 2.93926 7.60668 3.3829 7.33373 3.65623L6.79608 4.19388C6.43718 4.55279 6.25773 4.73224 6.24036 4.95291C6.23789 4.98424 6.23789 5.01572 6.24036 5.04706C6.25773 5.26773 6.43718 5.44718 6.79608 5.80609L7.33373 6.34373C7.60672 6.61705 7.60676 7.06068 7.33373 7.33397C7.06039 7.60701 6.61678 7.60613 6.3435 7.33299L5.80585 6.79534C5.44694 6.43644 5.26749 6.25699 5.04682 6.23962C5.01549 6.23715 4.98401 6.23715 4.95267 6.23962C4.732 6.25699 4.55255 6.43644 4.19365 6.79534L3.656 7.33299C3.38263 7.60636 2.93913 7.60636 2.66576 7.33299C2.39298 7.05958 2.39357 6.61691 2.66674 6.34373L3.20439 5.80609C3.56329 5.44718 3.74274 5.26773 3.76011 5.04706C3.76258 5.01572 3.76258 4.98424 3.76011 4.95291C3.74274 4.73224 3.56329 4.55279 3.20439 4.19388L2.66674 3.65623C2.39355 3.38304 2.39292 2.94039 2.66576 2.66698C2.93913 2.39361 3.38263 2.39361 3.656 2.66698L4.19365 3.20462C4.55255 3.56353 4.732 3.74298 4.95267 3.76035C4.98401 3.76282 5.01549 3.76282 5.04682 3.76035C5.26749 3.74298 5.44694 3.56353 5.80585 3.20463L6.3435 2.66698Z", white);
        SetBounds(gameXMark);
        GameXMark = new DrawingImage(gameXMark);

        DrawingGroup gameCorrectMark = new();
        Add(gameCorrectMark, "M6.95573 2.96759C7.22902 2.69458 7.67169 2.6946 7.94499 2.96759C8.21814 3.24095 8.21823 3.68452 7.94499 3.95782L4.95769 6.94513C4.56723 7.33559 3.93416 7.33546 3.54362 6.94513L2.05534 5.45782C1.78198 5.18446 1.78198 4.74096 2.05534 4.46759C2.32872 4.19429 2.77223 4.19424 3.04558 4.46759L3.89619 5.31889C4.0914 5.51426 4.40805 5.51436 4.60338 5.3191L6.95573 2.96759Z", white);
        SetBounds(gameCorrectMark);
        GameCorrectMark = new DrawingImage(gameCorrectMark);

        Geometry replaceRefreshGeo = Geometry.Parse("M7.63031 2.46509C7.87127 2.56405 7.95006 2.91503 8.10747 3.61621L8.1786 3.93316C8.3178 4.55326 8.38761 4.86344 8.23384 5.05183C8.21261 5.07783 8.18872 5.10172 8.16271 5.12295C7.97433 5.27675 7.66417 5.20692 7.04405 5.06771L6.72709 4.99658C6.02591 4.83917 5.67493 4.76039 5.57597 4.51943C5.56248 4.48652 5.55181 4.45224 5.54559 4.41723C5.52864 4.32162 5.55348 4.2264 5.61758 4.11826C5.76502 3.86948 5.83874 3.74509 5.81516 3.63127C5.81198 3.61593 5.8069 3.59866 5.80125 3.58404C5.75937 3.47561 5.67968 3.43584 5.52031 3.3563C5.37559 3.28407 5.22114 3.23101 5.06084 3.19912C4.7071 3.12876 4.34031 3.16473 4.00708 3.3027C3.67379 3.44076 3.38853 3.67533 3.18811 3.97528C2.98786 4.27515 2.88082 4.62771 2.88082 4.9883C2.88084 5.3489 2.98782 5.70144 3.18811 6.00131C3.38853 6.30127 3.67379 6.53584 4.00708 6.67389C4.34028 6.81184 4.70713 6.84782 5.06084 6.77747C5.22089 6.74563 5.37489 6.69212 5.51935 6.62003C5.8099 6.47498 6.1812 6.46429 6.41083 6.69392C6.64011 6.92348 6.64237 7.30129 6.37285 7.48182C6.04664 7.69994 5.6787 7.85336 5.29009 7.93066C4.70819 8.04638 4.10499 7.98646 3.55685 7.75941C3.00876 7.53234 2.53992 7.14785 2.21031 6.65456C1.88084 6.16131 1.70555 5.58147 1.70553 4.9883C1.70553 4.39495 1.88136 3.8147 2.211 3.32135C2.54058 2.82823 3.0089 2.44421 3.55685 2.21718C4.105 1.99014 4.70818 1.9302 5.29009 2.04593C5.68265 2.12402 6.05377 2.27934 6.38252 2.50096C6.58342 2.63638 6.68387 2.70409 6.7601 2.71123C6.7755 2.71267 6.77792 2.71276 6.79338 2.71249C6.86993 2.71113 6.99342 2.64084 7.2404 2.50025C7.34365 2.44148 7.43536 2.41916 7.52742 2.43539C7.5625 2.44161 7.59735 2.45157 7.63031 2.46509Z");
        replaceRefreshGeo.Freeze();
        DrawingGroup gameReplace = new();
        Add(gameReplace, replaceRefreshGeo, white);
        SetBounds(gameReplace);
        GameReplace = new DrawingImage(gameReplace);

        DrawingGroup gameDelete = new();
        Add(gameDelete, "M5.5 2.05029C5.76257 2.05029 5.98515 2.21883 6.06641 2.45361C6.10253 2.558 6.18935 2.6499 6.2998 2.6499H7.2002C7.53136 2.64999 7.79959 2.91838 7.7998 3.24951C7.79981 3.5153 7.62704 3.74086 7.3877 3.81982C7.28641 3.85317 7.19565 3.93402 7.19043 4.04053L7.08789 6.14209C7.04847 6.95025 7.02876 7.35484 6.79004 7.61963C6.75621 7.65712 6.71976 7.69216 6.68066 7.72412C6.40456 7.94965 5.99955 7.94971 5.19043 7.94971H4.80957C4.00065 7.94971 3.59641 7.94952 3.32031 7.72412C3.28106 7.69206 3.2439 7.65726 3.20996 7.61963C2.97124 7.35484 2.95153 6.95025 2.91211 6.14209L2.80957 4.04053C2.80435 3.93403 2.71358 3.85317 2.6123 3.81982C2.37297 3.74084 2.2002 3.51528 2.2002 3.24951C2.20041 2.91839 2.46867 2.65002 2.7998 2.6499H3.7002C3.81065 2.6499 3.89747 2.558 3.93359 2.45361C4.01485 2.21883 4.23745 2.05031 4.5 2.05029H5.5ZM4.11328 4.15088C3.86639 4.1587 3.67198 4.36387 3.67773 4.61084L3.72266 6.51025C3.72866 6.7599 3.9369 6.95648 4.18652 6.94873C4.4336 6.94103 4.62793 6.7359 4.62207 6.48877L4.57715 4.58936C4.57104 4.3398 4.36284 4.14313 4.11328 4.15088ZM5.88672 4.15088C5.63716 4.14313 5.42896 4.3398 5.42285 4.58936L5.37793 6.48877C5.37208 6.73587 5.56644 6.94099 5.81348 6.94873C6.06309 6.95648 6.27133 6.7599 6.27734 6.51025L6.32227 4.61084C6.32802 4.36384 6.13365 4.15866 5.88672 4.15088Z", white);
        SetBounds(gameDelete);
        GameDelete = new DrawingImage(gameDelete);

        DrawingGroup gameInfo = new();
        EllipseGeometry infoCircle = new(new Point(5, 5), 3, 3);
        EllipseGeometry infoDot = new(new Point(5, 3.8), 0.45, 0.45);
        RectangleGeometry infoStem = new(new Rect(4.55, 4.5, 0.9, 2.2), 0.45, 0.45);
        CombinedGeometry infoCombined = new(GeometryCombineMode.Exclude, infoCircle, infoDot);
        infoCombined = new CombinedGeometry(GeometryCombineMode.Exclude, infoCombined, infoStem);
        infoCombined.Freeze();
        Add(gameInfo, infoCombined, white);
        SetBounds(gameInfo);
        GameInfo = new DrawingImage(gameInfo);

        Pen pasteStroke = new(white, 0.8)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        pasteStroke.Freeze();

        DrawingGroup gamePaste = new();
        Add(gamePaste, new RectangleGeometry(new Rect(3.8, 1.2, 2.4, 1.4), 0.4, 0.4), pasteStroke);
        Add(gamePaste, Geometry.Parse("M3.8,1.9 H2.6 C2.15,1.9 1.8,2.25 1.8,2.7 V8.2 C1.8,8.65 2.15,9 2.6,9 H7.4 C7.85,9 8.2,8.65 8.2,8.2 V2.7 C8.2,2.25 7.85,1.9 7.4,1.9 H6.2"), pasteStroke);
        Add(gamePaste, Geometry.Parse("M3.5,4.5 H6.5"), pasteStroke);
        Add(gamePaste, Geometry.Parse("M3.5,6.5 H5.2"), pasteStroke);
        SetBounds(gamePaste);
        GamePaste = new DrawingImage(gamePaste);

        DrawingGroup gameLocationGroup = new();
        Add(gameLocationGroup, "M5 1.93552C6.4 1.93552 7.2002 2.73571 7.2002 4.13571C7.20003 4.68552 6.86078 5.54357 6.44876 6.38304C5.92033 7.45966 5.65612 7.99797 5.11122 8.05895C5.04515 8.06635 4.95485 8.06635 4.88878 8.05895C4.34388 7.99797 4.07967 7.45966 3.55124 6.38304C3.13922 5.54357 2.79997 4.68552 2.7998 4.13571C2.7998 2.73571 3.6 1.93552 5 1.93552ZM5 3.03513C4.44778 3.03513 4.00011 3.48293 4 4.03513C4 4.58741 4.44772 5.03513 5 5.03513C5.55228 5.03513 6 4.58741 6 4.03513C5.99989 3.48293 5.55222 3.03513 5 3.03513Z", white);
        SetBounds(gameLocationGroup);
        GameLocation = new DrawingImage(gameLocationGroup);

        DrawingGroup gamePhoneGroup = new();
        Geometry gamePhoneGeometry = Geometry.Parse("M7.07172 2.07465L7.19379 2.1059C7.33034 2.14979 7.50382 2.23654 7.64398 2.41156C7.87098 2.69537 8.05554 3.18324 7.87445 3.86566C7.70551 4.50204 7.22832 5.27734 6.25336 6.25238C5.27809 7.22765 4.50214 7.7055 3.86566 7.87445C3.18341 8.05545 2.69635 7.87092 2.41254 7.64398C2.17874 7.45698 2.10235 7.21021 2.07465 7.07172L2.05414 6.91644C2.03512 6.60585 2.14403 6.30048 2.35394 6.07074L2.46625 5.96234L3.01801 5.50238C3.02753 5.49444 3.06497 5.46305 3.10297 5.43597C3.13748 5.41139 3.19242 5.37556 3.26605 5.34515L3.34613 5.31683L3.43207 5.2973C3.48994 5.2872 3.54916 5.28289 3.60785 5.28558L3.69476 5.29437L3.77777 5.31195C3.85462 5.33271 3.91326 5.36229 3.95062 5.38226C3.9912 5.40398 4.03134 5.42988 4.04242 5.43695L4.17461 5.52107C4.39051 5.65846 4.49846 5.72716 4.62153 5.7234C4.63838 5.72288 4.6577 5.72101 4.67433 5.71827C4.79583 5.69825 4.8833 5.61503 5.05825 5.44859C5.1224 5.38756 5.18841 5.32318 5.25629 5.25531C5.32373 5.18786 5.38767 5.12227 5.4483 5.05854C5.61447 4.88383 5.69756 4.79648 5.71763 4.67519C5.72038 4.65859 5.72227 4.6393 5.7228 4.62248C5.72667 4.4996 5.65828 4.39169 5.52151 4.17585L5.43695 4.04242C5.4299 4.03136 5.40397 3.99119 5.38226 3.95062C5.35563 3.90081 5.31279 3.81254 5.29437 3.69476L5.28656 3.60687C5.28257 3.51897 5.29219 3.43003 5.31683 3.34515L5.34515 3.26605C5.37552 3.19247 5.41137 3.13753 5.43597 3.10297C5.46301 3.06503 5.49439 3.02759 5.50238 3.01801L5.96332 2.46625C6.19953 2.18305 6.55446 2.03202 6.91644 2.05414L7.07172 2.07465Z").Clone();
        gamePhoneGeometry.Transform = new ScaleTransform(-1, 1, 5, 5);
        gamePhoneGeometry.Freeze();
        Add(gamePhoneGroup, gamePhoneGeometry, white);
        SetBounds(gamePhoneGroup);
        GamePhone = new DrawingImage(gamePhoneGroup);

        DrawingGroup gamePlayGroup = new();
        Add(gamePlayGroup, "M6.25925 3.6287C7.05468 4.22127 7.4524 4.51756 7.48962 4.91637C7.49481 4.972 7.49481 5.028 7.48962 5.08363C7.4524 5.48244 7.05468 5.77873 6.25925 6.3713L5.77501 6.73205C5.01262 7.3 4.63143 7.58398 4.31216 7.57055C4.05461 7.55971 3.81407 7.43895 3.65151 7.23889C3.45001 6.99089 3.45001 6.51554 3.45001 5.56486V5V4.43514C3.45001 3.48446 3.45001 3.00911 3.65151 2.76111C3.81407 2.56105 4.05461 2.44029 4.31216 2.42945C4.63143 2.41602 5.01262 2.7 5.77501 3.26795L6.25925 3.6287Z", white);
        SetBounds(gamePlayGroup);
        GamePlay = new DrawingImage(gamePlayGroup);

        DrawingGroup gamePauseGroup = new();
        Add(gamePauseGroup, "M3.6 2.3a.7.7 0 0 1 .7.7v4a.7.7 0 0 1-1.4 0V3a.7.7 0 0 1 .7-.7m2.8 0a.7.7 0 0 1 .7.7v4a.7.7 0 1 1-1.4 0V3a.7.7 0 0 1 .7-.7", white);
        SetBounds(gamePauseGroup);
        GamePause = new DrawingImage(gamePauseGroup);

        DrawingGroup gameForkGroup = new();
        Add(gameForkGroup, "M5 1.498c.6 0 .3 2.599.8 2.6.8 0 .1-2.4.8-2.4.314 0 .43 1.225.474 2.135.02.425.03.638-.07.83a1 1 0 0 1-.049.08c-.123.18-.325.275-.728.465l-.32.15-.02.01a.32.32 0 0 0-.188.286v2.148a.7.7 0 1 1-1.4 0V5.654a.32.32 0 0 0-.206-.296l-.32-.15c-.403-.19-.605-.285-.728-.464a1 1 0 0 1-.049-.08c-.1-.193-.09-.406-.07-.831.043-.91.16-2.135.474-2.135.7 0 0 2.4.8 2.4.5-.002.2-2.6.8-2.6", white);
        SetBounds(gameForkGroup);
        GameFork = new DrawingImage(gameForkGroup);

        DrawingGroup gameRefreshGroup = new();
        Add(gameRefreshGroup, replaceRefreshGeo, white);
        SetBounds(gameRefreshGroup);
        GameRefresh = new DrawingImage(gameRefreshGroup);

        Pen filterStroke = new(white, 0.6)
        {
            LineJoin = PenLineJoin.Round,
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        filterStroke.Freeze();

        DrawingGroup gameFilter = new();
        Add(gameFilter, new EllipseGeometry(new Point(5, 3.625), 1.15, 1.15), filterStroke);
        Add(gameFilter, new EllipseGeometry(new Point(3.45, 6.375), 1.15, 1.15), filterStroke);
        Add(gameFilter, new EllipseGeometry(new Point(6.55, 6.375), 1.15, 1.15), filterStroke);
        SetBounds(gameFilter);
        GameFilter = new DrawingImage(gameFilter);

        DrawingGroup gameScan = new();
        Add(gameScan, "M2.35 6.1a.45.45 0 0 1 .45.45c0 .233 0 .35.047.438a.4.4 0 0 0 .165.165c.088.047.205.047.438.047a.45.45 0 0 1 0 .9h-.46c-.46 0-.69 0-.85-.12a.6.6 0 0 1-.12-.12c-.12-.16-.12-.39-.12-.85v-.46a.45.45 0 0 1 .45-.45m5.3 0a.45.45 0 0 1 .45.45v.46c0 .46 0 .69-.12.85a.6.6 0 0 1-.12.12c-.16.12-.39.12-.85.12h-.46a.45.45 0 0 1 0-.9c.234 0 .35 0 .439-.047a.4.4 0 0 0 .164-.165C7.2 6.9 7.2 6.783 7.2 6.55a.45.45 0 0 1 .45-.45m.05-1.45a.35.35 0 0 1 0 .7H2.3a.35.35 0 1 1 0-.7zM3.45 1.9a.45.45 0 0 1 0 .9c-.233 0-.35 0-.438.047a.4.4 0 0 0-.165.165C2.8 3.1 2.8 3.217 2.8 3.45a.45.45 0 0 1-.9 0v-.46c0-.46 0-.69.12-.85a.6.6 0 0 1 .12-.12c.16-.12.39-.12.85-.12zm3.56 0c.46 0 .69 0 .85.12a.6.6 0 0 1 .12.12c.12.16.12.39.12.85v.46a.45.45 0 1 1-.9 0c0-.233 0-.35-.047-.438a.4.4 0 0 0-.164-.165C6.9 2.8 6.784 2.8 6.55 2.8a.45.45 0 0 1 0-.9z", white);
        SetBounds(gameScan);
        GameScan = new DrawingImage(gameScan);

        DrawingGroup gameDoc = new();
        Add(gameDoc, "M5.3 1.948c.349 0 .524 0 .685.056q.034.013.07.028c.155.068.283.188.54.426l.35.326c.282.263.423.395.505.563l.032.075c.067.174.068.367.068.753v2.357c0 .678 0 1.017-.192 1.241a1 1 0 0 1-.089.088c-.225.192-.564.192-1.241.19l-2.06-.001c-.676-.001-1.014-.002-1.238-.194a1 1 0 0 1-.089-.087c-.191-.225-.191-.564-.191-1.24V3.468c0-.677 0-1.015.192-1.24a1 1 0 0 1 .089-.088c.224-.192.563-.192 1.24-.192zM3.75 6.4a.401.401 0 0 0 0 .801h1.5a.4.4 0 0 0 0-.8zM3.75 5a.4.4 0 0 0 0 .8h2a.4.4 0 0 0 0-.8zm1.658-2.432a.4.4 0 0 0-.21.086c-.148.12-.148.428-.148 1.043 0 .283 0 .425.069.527a.4.4 0 0 0 .107.107c.102.069.244.07.527.07.615 0 .922-.001 1.042-.15a.4.4 0 0 0 .087-.208c.02-.19-.197-.408-.632-.843-.434-.435-.652-.652-.842-.632", white);
        SetBounds(gameDoc);
        GameDoc = new DrawingImage(gameDoc);

        DrawingGroup gameCopy = new();
        Add(gameCopy, "M4.543 3.95c.676 0 1.015 0 1.239.191a1 1 0 0 1 .089.089c.191.224.191.563.191 1.24v.96c0 .676 0 1.015-.191 1.24a1 1 0 0 1-.089.087c-.224.192-.563.193-1.24.193h-.96c-.676 0-1.015-.001-1.24-.193a1 1 0 0 1-.088-.088c-.192-.224-.192-.563-.192-1.24v-.96c0-.676 0-1.015.192-1.239a1 1 0 0 1 .089-.089c.224-.192.563-.191 1.24-.191zm1.875-1.9c.676 0 1.015 0 1.239.192a1 1 0 0 1 .089.089c.191.224.192.562.192 1.239v.96c0 .676 0 1.015-.192 1.239a.687.687 0 0 1-.395.233c-.136.03-.203.046-.282.02a.34.34 0 0 1-.165-.132c-.042-.07-.042-.158-.042-.334V4.9c0-.191.002-.407-.02-.59a1.34 1.34 0 0 0-.221-.614l-.07-.091-.07-.074-.074-.07-.09-.07a1.34 1.34 0 0 0-.615-.22c-.183-.023-.399-.021-.59-.021h-.681c-.176 0-.263 0-.333-.041a.33.33 0 0 1-.132-.161c-.027-.077-.013-.147.015-.285a.7.7 0 0 1 .237-.421c.225-.192.563-.192 1.24-.192z", white);
        SetBounds(gameCopy);
        GameCopy = new DrawingImage(gameCopy);

        DrawingGroup gamePlus = new();
        Add(gamePlus, "M5 2.3a.7.7 0 0 1 .7.7v.345c0 .428 0 .641.123.783a1 1 0 0 0 .05.05c.14.122.354.122.782.122H7a.7.7 0 0 1 0 1.4h-.345c-.428 0-.642 0-.783.123a1 1 0 0 0-.05.05c-.122.14-.122.354-.122.782V7a.7.7 0 0 1-1.4 0v-.345c0-.428 0-.642-.123-.783a1 1 0 0 0-.05-.05c-.14-.122-.354-.122-.782-.122H3a.7.7 0 0 1 0-1.4h.345c.428 0 .641 0 .783-.123a1 1 0 0 0 .05-.05c.122-.14.122-.354.122-.782V3a.7.7 0 0 1 .7-.7", white);
        SetBounds(gamePlus);
        GamePlus = new DrawingImage(gamePlus);

        DrawingGroup gameLightning = new();
        Add(gameLightning, "m6.332 4.042-.061-.003c-.204-.01-.306-.016-.384-.047a.5.5 0 0 1-.303-.37c-.016-.083-.001-.184.028-.385.086-.585.13-.878.082-.993a.45.45 0 0 0-.6-.238c-.114.05-.283.293-.622.777L3.19 4.614c-.194.277-.29.415-.302.532a.45.45 0 0 0 .208.426c.1.063.269.071.606.088.239.012.358.018.448.061a.5.5 0 0 1 .268.32c.026.096.01.217-.02.458-.11.847-.163 1.271-.067 1.412a.45.45 0 0 0 .495.18c.164-.047.39-.4.839-1.107l1.207-1.897c.186-.292.28-.439.283-.562a.45.45 0 0 0-.201-.39c-.103-.067-.276-.076-.622-.093", white);
        SetBounds(gameLightning);
        GameLightning = new DrawingImage(gameLightning);

        DrawingGroup gameUndo = new();
        Add(gameUndo, "M2.72 3.865c-.24.1-.32.45-.477 1.151l-.07.317c-.14.62-.21.93-.056 1.12q.032.038.071.07c.188.154.499.084 1.119-.055l.317-.071c.7-.158 1.052-.236 1.15-.477a.5.5 0 0 0 .03-.103.43.43 0 0 0-.071-.298c-.147-.25-.22-.374-.197-.488l.014-.047c.042-.108.121-.148.28-.227a1.83 1.83 0 0 1 1.592-.02 1.83 1.83 0 0 1 1 1.24c.074.316.302.608.625.638s.616-.209.583-.532a3 3 0 0 0-4.662-2.182c-.2.136-.301.204-.378.21l-.033.002c-.077-.001-.2-.072-.446-.213a.42.42 0 0 0-.288-.065.5.5 0 0 0-.103.03", white);
        SetBounds(gameUndo);
        GameUndo = new DrawingImage(gameUndo);

        DrawingGroup gameRedo = new();
        Add(gameRedo, "M7.612 3.865c.241.1.32.45.477 1.151l.071.317c.14.62.21.93.056 1.12a.5.5 0 0 1-.072.07c-.188.154-.498.084-1.118-.055l-.317-.071c-.701-.158-1.052-.236-1.151-.477a.5.5 0 0 1-.03-.103.43.43 0 0 1 .072-.298c.147-.25.22-.374.197-.488l-.014-.047c-.042-.108-.122-.148-.281-.227a1.83 1.83 0 0 0-1.592-.02 1.83 1.83 0 0 0-1 1.24c-.073.316-.302.608-.625.638s-.616-.209-.583-.532a3 3 0 0 1 4.662-2.182c.201.136.302.204.378.21l.034.002c.076-.001.2-.072.446-.213a.42.42 0 0 1 .288-.065q.053.01.102.03", white);
        SetBounds(gameRedo);
        GameRedo = new DrawingImage(gameRedo);

        DrawingGroup gameSort = new();
        Add(gameSort, "M6.2 2a.6.6 0 0 1 .6.6v2.252c0 .126 0 .19.013.243a.5.5 0 0 0 .289.349c.05.022.113.033.236.057.222.041.333.062.4.101a.45.45 0 0 1 .187.568c-.03.072-.107.155-.262.32l-.583.624c-.59.631-.885.948-1.144.88a.5.5 0 0 1-.1-.04C5.6 7.828 5.6 7.395 5.6 6.532V2.6c0-.332.269-.601.6-.601m-3.26.86c.586-.585.879-.878 1.132-.807q.051.015.098.04c.23.13.23.544.23 1.371V7.4a.6.6 0 1 1-1.2 0V5.033c0-.112 0-.168-.01-.216a.5.5 0 0 0-.304-.366c-.046-.019-.1-.029-.21-.05-.204-.037-.307-.057-.368-.09a.45.45 0 0 1-.187-.603c.032-.062.106-.136.253-.283z", white);
        SetBounds(gameSort);
        GameSort = new DrawingImage(gameSort);

        DrawingGroup gameMenu = new();
        Geometry gameMenuGeometry = Geometry.Parse("M5.199 6.541a.6.6 0 1 1 0 1.2h-2.6a.6.6 0 0 1 0-1.2zm1.2-2.106a.6.6 0 1 1 0 1.199h-2.6a.6.6 0 0 1 0-1.2zm1-2.175a.6.6 0 1 1 0 1.199H4.8a.6.6 0 1 1 0-1.2z").Clone();
        gameMenuGeometry.Transform = new TransformGroup
        {
            Children =
            [
                new TranslateTransform(-2.00, -1.99),
                new ScaleTransform(10.0 / 6.02, 10.0 / 6.02)
            ]
        };
        gameMenuGeometry.Freeze();
        Add(gameMenu, gameMenuGeometry, white);
        SetBounds(gameMenu);
        GameMenu = new DrawingImage(gameMenu);

        DrawingGroup gameGavel = new();
        RectangleGeometry gavelHead = new(
            new Rect(2.6, 2.0, 4.3, 3.0), 0.4, 0.4,
            new RotateTransform(45, 5, 5));
        gavelHead.Freeze();
        Add(gameGavel, gavelHead, white);
        Pen gavelHandlePen = new(white, 1.1)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        gavelHandlePen.Freeze();
        Pen gavelStrikePen = new(white, 0.8)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        gavelStrikePen.Freeze();
        Add(gameGavel, Geometry.Parse("M4.823 4.823L1.287 8.359"), gavelHandlePen);
        Add(gameGavel, Geometry.Parse("M7.092 6.668L8.789 4.971"), gavelStrikePen);
        Add(gameGavel, Geometry.Parse("M2.979 2.554L4.676 0.857"), gavelStrikePen);
        SetBounds(gameGavel);
        GameGavel = new DrawingImage(gameGavel);

        DrawingGroup gameFolder = new();
        Add(gameFolder, "M1.5 2.5H4L4.6 3.2H8.5V7.2H1.5Z", white);
        SetBounds(gameFolder);
        GameFolder = new DrawingImage(gameFolder);

        DrawingGroup gameClip = new();
        CombinedGeometry clipFrame = new(
            GeometryCombineMode.Exclude,
            new RectangleGeometry(new Rect(1.2, 3, 7.7, 6.5), 1.2, 1.2),
            new RectangleGeometry(new Rect(3.4, 3.9, 3.3, 4.7), 0.4, 0.4));
        clipFrame.Freeze();
        Add(gameClip, clipFrame, white);
        SetBounds(gameClip);
        GameClip = new DrawingImage(gameClip);

        DrawingGroup gameSelect = new();
        Add(gameSelect, "M6.3 1.95a.55.55 0 1 1 0 1.1c-.329 0-.493 0-.604.09a.4.4 0 0 0-.055.056c-.091.11-.091.275-.091.604v2.4c0 .329 0 .493.09.604a.4.4 0 0 0 .056.055c.11.091.275.091.604.091a.55.55 0 1 1 0 1.1H3.7a.55.55 0 1 1 0-1.1c.329 0 .493 0 .604-.09a.4.4 0 0 0 .055-.056c.091-.11.091-.275.091-.604V3.8c0-.329 0-.493-.09-.604a.4.4 0 0 0-.056-.055c-.11-.091-.275-.091-.604-.091a.55.55 0 1 1 0-1.1z", white);
        SetBounds(gameSelect);
        GameSelect = new DrawingImage(gameSelect);

        // GameCode.svg: viewBox="1.02 1.02 7.96 7.96", so the glyph already sits inside a
        // ~10x10 space but off-centre (bbox centre ≈ 4.55, 4.5). Shift it onto the shared centre.
        Geometry gameCodeGeometry = Geometry.Parse(
            "M5.491 2.652a.5.5 0 0 1 .385.593l-.79 3.717a.5.5 0 0 1-.978-.207l.79-3.718a.5.5 0 0 1 .593-.385" +
            "M2.814 3.442a.5.5 0 0 1 .574.818l-.324.225c-.289.203-.433.304-.445.444a.3.3 0 0 0 0 .052" +
            "c.012.139.156.24.445.443l.28.196a.5.5 0 0 1-.575.819L1.235 5.363a.5.5 0 0 1 .032-.837l.012-.01" +
            "M6.49 3.564a.5.5 0 0 1 .695-.123l1.536 1.075.011.01a.496.496 0 0 1 .033.837L7.23 6.44" +
            "a.5.5 0 0 1-.573-.819l.28-.196c.288-.203.433-.304.445-.443a.3.3 0 0 0 0-.052" +
            "c-.013-.14-.158-.241-.447-.444l-.322-.225a.5.5 0 0 1-.123-.696").Clone();
        gameCodeGeometry.Transform = new TranslateTransform(0.45, 0.5);
        gameCodeGeometry.Freeze();
        DrawingGroup gameCodeGroup = new();
        Add(gameCodeGroup, gameCodeGeometry, white);
        SetBounds(gameCodeGroup);
        GameCode = new DrawingImage(gameCodeGroup);

        // TEPlay.svg: 30x30 viewBox, outlined play wedge. Scale to the shared 10x10
        // bounds and centre it, so the glyph lines up with the GamePlay icon.
        // Geometry.Parse already uses the EvenOdd fill rule the SVG declares.
        Geometry tePlayGeometry = Geometry.Parse(
            "M8 5.431 L9.221 4.746 L25.017 14.399 L25.017 15.601 L9.221 25.254 L8 24.569 Z " +
            "M10.6 9.464 L11.307 9.068 L20.441 14.653 L20.441 15.347 L11.307 20.932 L10.6 20.536 Z").Clone();
        tePlayGeometry.Transform = new TransformGroup
        {
            Children =
            [
                new ScaleTransform(10.0 / 30.0, 10.0 / 30.0),
                // Content spans x 8..25.017 and y 4.746..25.254 in the source viewBox.
                // The ScaleTransform's implicit center (0,0) means the second
                // TranslateTransform is applied in scaled space.
                new TranslateTransform(5.0 - 16.5085 * (10.0 / 30.0), 5.0 - 15.0 * (10.0 / 30.0))
            ]
        };
        tePlayGeometry.Freeze();
        DrawingGroup tePlayGroup = new();
        Add(tePlayGroup, tePlayGeometry, white);
        SetBounds(tePlayGroup);
        TePlay = new DrawingImage(tePlayGroup);

        // New SVG batch: each carries a single path in a ~6x6 viewBox. Map the
        // viewBox onto the shared 10x10 bounds via ViewBoxIcon.
        GameAlignHCenter = ViewBoxIcon("M4.999 2.05a.45.45 0 0 1 .45.45v.23c0 .254 0 .38.072.465l.033.033c.085.072.211.072.465.072h.88a.6.6 0 1 1 0 1.199h-.95c-.187 0-.28 0-.35.04a.3.3 0 0 0-.11.11c-.04.07-.04.163-.04.35v.05c0 .14 0 .21.023.266a.3.3 0 0 0 .162.162c.055.023.125.023.265.023a.6.6 0 1 1 0 1.2c-.14 0-.21 0-.265.022a.3.3 0 0 0-.162.162c-.023.055-.023.125-.023.265V7.5a.45.45 0 0 1-.9 0v-.352c0-.139 0-.208-.023-.263a.3.3 0 0 0-.163-.163c-.055-.023-.124-.023-.263-.023a.6.6 0 0 1 0-1.199c.139 0 .208 0 .263-.023a.3.3 0 0 0 .163-.163c.023-.055.023-.124.023-.263V5c0-.188 0-.282-.04-.351a.3.3 0 0 0-.11-.11c-.07-.04-.163-.04-.35-.04h-.95a.6.6 0 0 1 0-1.2h.88c.254 0 .38 0 .465-.071l.033-.033c.072-.085.072-.211.072-.465V2.5a.45.45 0 0 1 .45-.45", 2.06, 2.05, 5.90, white);
        GameAlignHLeft = ViewBoxIcon("M3.025 2.05a.45.45 0 0 1 .45.45v.23c0 .254 0 .38.072.465l.034.033c.084.072.21.072.465.072h2.78a.6.6 0 0 1 0 1.199h-2.85c-.187 0-.281 0-.35.04a.3.3 0 0 0-.11.11c-.04.07-.04.163-.04.35 0 .188 0 .282.04.351a.3.3 0 0 0 .11.11c.069.04.163.04.35.04h.85a.6.6 0 0 1 0 1.2h-.78c-.254 0-.381 0-.465.071l-.034.033c-.071.085-.071.211-.071.465V7.5a.45.45 0 0 1-.9 0v-5a.45.45 0 0 1 .45-.45", 2.04, 2.05, 5.90, white);
        GameAlignHRight = ViewBoxIcon("M6.975 2.05a.45.45 0 0 0-.45.45v.23c0 .254 0 .38-.072.465l-.034.033c-.084.072-.21.072-.465.072h-2.78a.6.6 0 0 0 0 1.199h2.85c.187 0 .281 0 .35.04a.3.3 0 0 1 .11.11c.04.07.04.163.04.35 0 .188 0 .282-.04.351a.3.3 0 0 1-.11.11c-.069.04-.163.04-.35.04h-.85a.6.6 0 0 0 0 1.2h.78c.254 0 .381 0 .465.071l.034.033c.071.085.071.211.071.465V7.5a.45.45 0 0 0 .9 0v-5a.45.45 0 0 0-.45-.45", 2.06, 2.05, 5.90, white);
        GameAlignVBottom = ViewBoxIcon("M7.5 7.425a.45.45 0 0 0 0-.9h-.23c-.254 0-.38 0-.465-.072l-.033-.034C6.7 6.335 6.7 6.21 6.7 5.954v-.78a.6.6 0 0 0-1.199 0v.85c0 .187 0 .281-.04.35a.3.3 0 0 1-.11.11c-.07.04-.163.04-.35.04-.188 0-.282 0-.351-.04a.3.3 0 0 1-.11-.11c-.04-.069-.04-.163-.04-.35v-2.85a.6.6 0 0 0-1.2 0v2.78c0 .254 0 .381-.071.465l-.033.034c-.085.071-.211.071-.465.071H2.5a.451.451 0 0 0 0 .9z", 2.08, 2.06, 5.87, white);
        GameAlignVCenter = ViewBoxIcon("M3.9 2.5a.6.6 0 0 1 .6.6v.95c0 .187 0 .28.04.35a.3.3 0 0 0 .11.11c.07.04.163.04.35.04h.05c.14 0 .21 0 .266-.023a.3.3 0 0 0 .162-.162c.023-.055.023-.125.023-.265a.6.6 0 0 1 1.2 0c0 .14 0 .21.022.265a.3.3 0 0 0 .162.162c.055.023.125.023.265.023h.35a.45.45 0 0 1 0 .9h-.35c-.14 0-.21 0-.264.023a.3.3 0 0 0-.163.163c-.023.055-.023.124-.023.263a.6.6 0 1 1-1.199 0c0-.139 0-.208-.023-.263a.3.3 0 0 0-.163-.163c-.055-.023-.124-.023-.263-.023H5c-.187 0-.28 0-.35.04a.3.3 0 0 0-.11.11c-.04.07-.04.163-.04.35v.95a.6.6 0 1 1-1.2 0v-.88c0-.254 0-.38-.071-.465l-.033-.033c-.085-.072-.211-.072-.465-.072H2.5a.45.45 0 0 1 0-.9h.23c.255 0 .381 0 .466-.072l.033-.033c.072-.085.072-.211.072-.465V3.1a.6.6 0 0 1 .6-.6", 2.05, 2.05, 5.90, white);
        GameAlignVTop = ViewBoxIcon("M7.5 2.575a.45.45 0 0 1 0 .9h-.23c-.254 0-.38 0-.465.072l-.033.034c-.072.084-.072.21-.072.465v.78a.6.6 0 0 1-1.199 0v-.85c0-.187 0-.281-.04-.35a.3.3 0 0 0-.11-.11c-.07-.04-.163-.04-.35-.04-.188 0-.282 0-.351.04a.3.3 0 0 0-.11.11c-.04.069-.04.163-.04.35v2.85a.6.6 0 0 1-1.2 0v-2.78c0-.254 0-.381-.071-.465l-.033-.034c-.085-.071-.211-.071-.465-.071H2.5a.451.451 0 0 1 0-.9z", 2.08, 2.07, 5.87, white);
        GameRestore = ViewBoxIcon("M3.63 5.2c.111 0 .25-.001.368.013a.9.9 0 0 1 .586.303.9.9 0 0 1 .203.486c.014.118.013.257.013.368V7.4a.6.6 0 0 1-1.2 0v-.2c0-.186 0-.279-.02-.355a.6.6 0 0 0-.425-.424c-.076-.02-.17-.02-.355-.02h-.2a.6.6 0 0 1 0-1.2zM5.8 2a.6.6 0 0 1 .6.6v.2c0 .186 0 .279.02.355a.6.6 0 0 0 .425.424c.076.02.17.02.355.02h.2a.6.6 0 0 1 0 1.2H6.37c-.111 0-.25.002-.368-.012a.9.9 0 0 1-.586-.303.9.9 0 0 1-.203-.486C5.199 3.88 5.2 3.741 5.2 3.63V2.6a.6.6 0 0 1 .6-.6", 2.00, 2.00, 6.00, white);

        // GameEyedropper.svg: viewBox="2.36 2.21 5.42 5.42", a single eyedropper path.
        GameEyedropper = ViewBoxIcon("M7.536 2.445a.814.814 0 0 1 0 1.15l-.65.65a.267.267 0 0 0 0 .378.533.533 0 0 1 0 .754l-.012.011a.55.55 0 0 1-.778 0l-.035-.035a.3.3 0 0 0-.425 0L4.078 6.913l-.051.05a1.4 1.4 0 0 1-.43.28l-.819.364a.291.291 0 0 1-.384-.384l.364-.82.03-.066a1.4 1.4 0 0 1 .25-.363l.05-.052 1.558-1.557a.3.3 0 0 0 0-.425l-.034-.035a.55.55 0 0 1 0-.778l.024-.024a.515.515 0 0 1 .728 0c.1.1.264.1.365 0l.657-.657a.814.814 0 0 1 1.15 0", 2.36, 2.21, 5.42, white);

        // GamePrevFrame.svg / GameNextFrame.svg: single paths in ~5.51x5.51 viewBoxes.
        GamePrevFrame = ViewBoxIcon("M7.156 2.6a.6.6 0 0 0-.6.6v3.6a.6.6 0 0 0 1.2 0V3.2a.6.6 0 0 0-.6-.6m-2.183.049c-.26.01-.571.257-1.193.749l-.518.41c-.655.519-.983.778-1.014 1.12a1 1 0 0 0 0 .144c.03.342.359.601 1.014 1.12l.518.41c.622.492.933.739 1.193.75a.8.8 0 0 0 .679-.33c.153-.21.153-.607.153-1.4V4.378c0-.792 0-1.188-.153-1.399a.8.8 0 0 0-.679-.33", 2.25, 2.24, 5.51, white);
        GameNextFrame = ViewBoxIcon("M2.844 2.6a.6.6 0 0 1 .6.6v3.6a.6.6 0 0 1-1.2 0V3.2a.6.6 0 0 1 .6-.6m2.183.049c.26.01.571.257 1.193.749l.518.41c.655.519.983.778 1.014 1.12a1 1 0 0 1 0 .144c-.03.342-.359.601-1.014 1.12l-.518.41c-.622.492-.933.739-1.193.75a.8.8 0 0 1-.679-.33c-.153-.21-.153-.607-.153-1.4V4.378c0-.792 0-1.188.153-1.399a.8.8 0 0 1 .679-.33", 2.24, 2.24, 5.51, white);

        // GameHistogram.svg: viewBox="1.37 1.33 7.23 7.23", three vertical bars.
        GameHistogram = ViewBoxIcon("M2.8 6.2c.248 0 .45.202.45.45v.8a.45.45 0 0 1-.9 0v-.8c0-.248.202-.45.45-.45m1.7-4c.248 0 .45.202.45.45v4.8a.45.45 0 0 1-.9 0v-4.8c0-.248.202-.45.45-.45m1.7 2c.248 0 .45.202.45.45v2.8a.45.45 0 0 1-.9 0v-2.8c0-.248.202-.45.45-.45", 1.37, 1.33, 7.23, white);

    }

    /// <summary>
    /// Builds a white Game icon from raw SVG path data whose viewBox is
    /// (x, y, size x size), mapped onto the shared 10x10 bounds.
    /// </summary>
    private static ImageSource ViewBoxIcon(string pathData, double x, double y, double size, Brush fill)
    {
        Geometry geometry = Geometry.Parse(pathData);
        double scale = 10.0 / size;
        // Clone if the geometry is already frozen to avoid InvalidOperationException
        if (geometry.IsFrozen)
            geometry = geometry.Clone();
        geometry.Transform = new TransformGroup
        {
            Children =
            [
                new ScaleTransform(scale, scale),
                new TranslateTransform(-x * scale, -y * scale)
            ]
        };
        geometry.Freeze();
        DrawingGroup g = new();
        Add(g, geometry, fill);
        SetBounds(g);
        return new DrawingImage(g);
    }

    private static void SetBounds(DrawingGroup g, double size = 10.0)
    {
        if (size == 10.0)
            g.ClipGeometry = SharedBounds10;
        else
        {
            RectangleGeometry geo = new(new Rect(0, 0, size, size));
            geo.Freeze();
            g.ClipGeometry = geo;
        }
    }
}
