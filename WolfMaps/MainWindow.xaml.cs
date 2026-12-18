using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using static VSwapLoader;
using System.IO;
using Microsoft.Win32;
using System.IO.Compression;
using System.Security.Cryptography;

namespace WolfMaps
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private List<System.Media.SoundPlayer> vswapSounds;
        int actIndex = 170;
        
        //To mini map
        int[,] map;
        //Pushwalls
        private bool[,] isPushWall;

        private byte[][] spriteTextures;
        private List<SpriteInstance> sprites = new List<SpriteInstance>();
        private double[] zBuffer = new double[ScreenWidth]; private ushort[,] rawFloorCode;
        private Random aiRandom = new Random();

        // Player position
        private double playerX = 3.5;
        private double playerY = 3.5;
        private WriteableBitmap bitmap;
        private byte[] pixels;
        public const int ScreenWidth = 400;
        public const int ScreenHeight = 400;



        string[] soundDescr = 
            { "00 Uh Gard",
              "01 Uh",
              "02 Dog",
              "03 Door",
              "04 Gun",
              "05 Door",
              "06 Gun",
              "07 Gun silent",
              "08 Door",
              "09 Door",
              "10 Gun silent",
              "11 Door",
              "12 Gun",
              "13 Gun",
              "14 Hufawo",
              "15 Silent sound",
              "16 Gutentag",
              "17 Arrg",
              "18 Looti",
              "19 He",
              "20 Mashingun",
              "21 Gun",
              "22 Silet",
              "23 GunMashingun",
              "24 Silent sound",
              "25 Ahhg",
              "26 Aaaiii",
              "27 Auunnu",
              "28 Door",
              "29 Door",
              "30 Door",
              "31 Door",
              "32 Door",
              "33 Door",
              "34 No sound",
              "35 My naevy",
              "36 Enn",
              "37 Gun",
              "38 Gun silent",
              "39 Silent sound",
              "40 Surpling sound",
              "41 Surpling sound",
              "42 Silent gluup",
              "43 Yeeahh",
              "44 Ahhh",
              "45 Click"
            };

        string[] playLevel =
        {
            "Level 1",
            "Level 2",
            "Level 3",
            "Level 4",
            "Level 5",
            "Level 6",
            "Level 7",
            "Level 8",
            "Level 9",
            "Level 10",
        };

        static string dataFolder = System.IO.Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Wolf3DData");

        string vswapFile = System.IO.Path.Combine(dataFolder, "VSWAP.WL1");
        string mapHeadFile = System.IO.Path.Combine(dataFolder, "MAPHEAD.WL1");
        string mapTempFile = System.IO.Path.Combine(dataFolder, "MAPTEMP.WL1");

        //Things to pic
        private class SpriteInstance
        {
            public double X;
            public double Y;
            public int SpriteIndex;
            public int BaseSpriteIndex;
            public int ObjectId;
            public double DistanceSq;

            // AI-tillstånd för fiender
            public bool IsAlert = false;
            public int AttackCooldown = 60;
            public int ShootAnimTimer = 0;
            public int DeathAnimTimer = 0;

            public int WalkAnimTimer = 0;   // Count steps
            public double MoveDirX = 0;     // Actual stepdirection X
            public double MoveDirY = 0;     // Actual stepdirection Y
            public int MoveStepsLeft = 0;   // How man frames is left in this direction
                                            
        }

        List<WolfMap> maps = new List<WolfMap>();
        private int currentLevelIndex = 0;


        public MainWindow()
        {
            InitializeComponent();

            bool dataFilesExist =
                File.Exists(vswapFile) &&
                File.Exists(mapHeadFile) &&
                File.Exists(mapTempFile);

            if (!dataFilesExist)
            {
                MessageBox.Show(
                    "Wolfenstein 3D data files are missing.\n\n" +
                    "Click Download to obtain the shareware files.\n" +
                    "Then click Install ZIP to install them.",
                    "WolfMap",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            //string str = CheckWolf3DData(@"C:\slask\Wolf3DDataCni").ToString();

            vswapSounds = VSwapLoader.LoadSounds(vswapFile);

            for(int i=0;i<vswapSounds.Count;i++)
            {
                ComBoSnd.Items.Add(soundDescr[i]);
            }
            for (int i = 0; i < playLevel.Length; i++)
            {
                ComBoPlayLevel.Items.Add(playLevel[i]);
            }

            


            maps = WolfMapLoader.LoadAllMaps(mapHeadFile, mapTempFile);
            WolfMap level = maps[0]; // First level i episode 1
            map = new int[level.Width, level.Height];
            isPushWall = new bool[level.Width, level.Height];
            sprites.Clear();
            rawFloorCode = new ushort[level.Width, level.Height];

            List<int[]> rawSprites = VSwapLoader.LoadSprites(vswapFile);
            spriteTextures = new byte[rawSprites.Count][];

            for (int i = 0; i < rawSprites.Count; i++)
            {
                byte[] tex = new byte[TextureSize * TextureSize * 4];
                int[] src = rawSprites[i];

                for (int p = 0; p < TextureSize * TextureSize; p++)
                {
                    int argb = src[p];
                    int dstIndex = p * 4;

                    tex[dstIndex] = (byte)(argb & 0xFF);             // B
                    tex[dstIndex + 1] = (byte)((argb >> 8) & 0xFF);  // G
                    tex[dstIndex + 2] = (byte)((argb >> 16) & 0xFF); // R
                    tex[dstIndex + 3] = (byte)((argb >> 24) & 0xFF); // A (0 = transperant, 255 = solid)
                }

                spriteTextures[i] = tex;
            }


            for (int y = 0; y < level.Height; y++)
            {
                for (int x = 0; x < level.Width; x++)
                {
                    ushort wallId = level.Walls[x, y];
                    ushort objId = level.Objects[x, y];

                    rawFloorCode[x, y] = wallId; // <-- Save original value for every sqare

                    // Save wall-ID (1..63) Or door (90..101); Flore (>= 106) blir 0 (tomt)
                    if ((wallId >= 1 && wallId <= 63) || (wallId >= 90 && wallId <= 101))
                        map[x, y] = wallId;
                    else
                        map[x, y] = 0;

                    // Pushwall-markering
                    if (objId == 98 && wallId >= 1 && wallId <= 63)
                    {
                        isPushWall[x, y] = true;
                    }

                    // Find start position of gamer (19 = North, 20 = East, 21 = South, 22 = Vest)
                    if (objId >= 19 && objId <= 22)
                    {
                        playerX = x + 0.5;
                        playerY = y + 0.5;

                    }
                    
                    if (objId >= 23 && objId <= 70)
                    {
                        int spriteIdx = objId - 23;
                        if (spriteIdx >= 0 && spriteIdx < spriteTextures.Length)
                        {
                            sprites.Add(new SpriteInstance
                            {
                                X = x + 0.5,
                                Y = y + 0.5,
                                SpriteIndex = spriteIdx,
                                ObjectId = objId
                            });
                        }
                    }
                    
                    // 2. All enemy on play ground (ID >= 108 i MAPTEMP.WL1)
                    else if (objId >= 108)
                    {
                        int enemySprite = 49; // Default: Brown gard (index 49..56)

                        // Dogs (ID 134..141, 170..177, 206..213 -> index 95..102)
                        if ((objId >= 134 && objId <= 141) ||
                            (objId >= 170 && objId <= 177) ||
                            (objId >= 206 && objId <= 213))
                        {
                            enemySprite = 98;
                        }
                        // Blue SS-soldiers (ID 126..133, 162..169, 198..205 -> index 137..144)
                        else if ((objId >= 126 && objId <= 133) ||
                                 (objId >= 162 && objId <= 169) ||
                                 (objId >= 198 && objId <= 205))
                        {
                            enemySprite = 137;
                        }
                        // Hans Grosse (Boss on E1M9, ID 214 -> index 175)
                        else if (objId == 214)
                        {
                            enemySprite = 175;
                        }
                        
                        if (enemySprite < spriteTextures.Length)
                        {
                            sprites.Add(new SpriteInstance
                            {
                                X = x + 0.5,
                                Y = y + 0.5,
                                SpriteIndex = enemySprite,
                                BaseSpriteIndex = enemySprite,
                                ObjectId = objId,
                                AttackCooldown = aiRandom.Next(30, 80)
                            });
                        }
                        
                    }
                }
            }


            AtlasImage.Source = VSwapAtlasBuilder.CreateTextureGridBitmap(vswapFile, columns: 12, padding: 2);

            VSwapLoader.DrawWeapon(actIndex);
            TxtIndex.Text = actIndex.ToString();

            ImgLower.Source = VSwapLoader.Bitmap;

            bitmap = new WriteableBitmap(
                ScreenWidth,
                ScreenHeight,
                96,
                96,
                PixelFormats.Bgr32,
                null);

            ImgLowerRight.Source = bitmap;

            pixels = new byte[ScreenWidth * ScreenHeight * 4];
            int stride = ScreenWidth * 4;
            DrawMinimap();
            // Update bitmap
            bitmap.WritePixels(
                new Int32Rect(
                    0, 0,
                    ScreenWidth,
                    ScreenHeight),
                pixels,
                stride,
                0);

            ComBoPlayLevel.SelectedIndex = 0;
        }

        private void BtnPlay_Click(object sender, RoutedEventArgs e)
        {
            System.Media.SoundPlayer sndToPlay;

            if(ComBoSnd.SelectedIndex!=-1)
            {
                sndToPlay = vswapSounds[ComBoSnd.SelectedIndex];
                sndToPlay.Play();
            }

        }

        private void TxtIndex_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                int newIndex;

                if (int.TryParse(TxtIndex.Text, out newIndex))
                {
                    if (newIndex >= 0)
                    {
                        ShowWeaponIndex(newIndex);
                    }
                    else
                    {
                        actIndex = 0;
                        TxtIndex.Text = actIndex.ToString("000");
                        ShowWeaponIndex(newIndex);
                    }
                }
                else
                {
                    TxtIndex.Text = actIndex.ToString("000");
                }

                e.Handled = true;
            }
        }
        private void BtnDecr_Click(object sender, RoutedEventArgs e)
        {
            if (actIndex > 0)
                ShowWeaponIndex(actIndex - 1);
        }

        private void BtnIncr_Click(object sender, RoutedEventArgs e)
        {
            ShowWeaponIndex(actIndex + 1);
        }

        private void ShowWeaponIndex(int index)
        {
            int ret = VSwapLoader.DrawWeapon(index);

            if (ret < 0)
                return;

            actIndex = ret;

            ImgLower.Source = VSwapLoader.Bitmap;
            TxtIndex.Text = actIndex.ToString("000");
        }

        private void DrawMinimap()
        {
            int scale = 6;
            int stride = ScreenWidth * 4;
            int mapW = map.GetLength(0);
            int mapH = map.GetLength(1);

            for (int my = 0; my < mapH; my++)
            {
                for (int mx = 0; mx < mapW; mx++)
                {
                    byte r = 20, g = 20, b = 20;

                    if (isPushWall[mx, my])
                    {
                        // Yellow = Secret push wall!
                        r = 255; g = 220; b = 0;
                    }
                    else if (map[mx, my] >= 90 && map[mx, my] <= 101)
                    {
                        // Blue = Door
                        r = 50; g = 50; b = 255;
                    }
                    else if (map[mx, my] > 0)
                    {
                        // Gray = Standard wall
                        r = 140; g = 140; b = 140;
                    }

                    // Draw a square for each cell
                    for (int py = 0; py < scale; py++)
                    {
                        for (int px = 0; px < scale; px++)
                        {
                            int idx = (my * scale + py) * stride + (mx * scale + px) * 4;
                            pixels[idx] = b;
                            pixels[idx + 1] = g;
                            pixels[idx + 2] = r;
                            pixels[idx + 3] = 255;
                        }
                    }
                }
            }

            for (int i = 0; i < sprites.Count; i++)
            {
                int objId = sprites[i].ObjectId;

                // Optional: skip dead bodies (24) and standard decorations (23..42)
                if (objId == 24 || (objId >= 23 && objId <= 42))
                    continue;

                byte b = 0, g = 255, r = 0; // Standard: Green (supplies, health, ammo, weapons)

                if (objId >= 108)
                {
                    // Living enemies (guards, dogs, SS soldiers): Red!
                    b = 40;
                    g = 40;
                    r = 255;
                }
                else if (objId == 43 || objId == 44)
                {
                    // Keys: Light blue / Cyan
                    b = 255;
                    g = 220;
                    r = 0;
                }

                int spriteSize = Math.Max(2, scale * 2 / 3);
                int spriteOffset = spriteSize / 2;

                int sx = (int)(sprites[i].X * scale) - spriteOffset;
                int sy = (int)(sprites[i].Y * scale) - spriteOffset;

                // Draw all sprites (objects + guards) as green dots on the minimap
                for (int py = 0; py < spriteSize; py++)
                {
                    for (int px = 0; px < spriteSize; px++)
                    {
                        int x = sx + px;
                        int y = sy + py;

                        if (x >= 0 && x < ScreenWidth &&
                            y >= 0 && y < ScreenHeight)
                        {
                            int idx = y * stride + x * 4;

                            pixels[idx] = b;
                            pixels[idx + 1] = g;
                            pixels[idx + 2] = r;
                            pixels[idx + 3] = 255;
                        }
                    }
                }
            }

            // Rita spelaren som en röd prick
            int pScreenX = (int)(playerX * scale);
            int pScreenY = (int)(playerY * scale);
            for (int py = -1; py <= 1; py++)
            {
                for (int px = -1; px <= 1; px++)
                {
                    int sx = pScreenX + px;
                    int sy = pScreenY + py;
                    if (sx >= 0 && sx < ScreenWidth && sy >= 0 && sy < ScreenHeight)
                    {
                        int idx = sy * stride + sx * 4;
                        pixels[idx] = 0;
                        pixels[idx + 1] = 0;
                        pixels[idx + 2] = 255;
                        pixels[idx + 3] = 255;
                    }
                }
            }
        }

        private void ComBoPlayLevel_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (maps == null)
                return;

            if (ComBoPlayLevel.SelectedIndex < 0)
                return;

            LoadLevel(ComBoPlayLevel.SelectedIndex);
        }

        private void LoadLevel(int levelIndex)
        {
            if (maps == null || levelIndex < 0 || levelIndex >= maps.Count)
                return;

            currentLevelIndex = levelIndex;

            WolfMap level = maps[levelIndex];

            // Create new arrays for the selected level
            map = new int[level.Width, level.Height];
            isPushWall = new bool[level.Width, level.Height];
            rawFloorCode = new ushort[level.Width, level.Height];

            sprites.Clear();

            // v
            playerX = 0;
            playerY = 0;
            //playerAngle = 0;

            for (int y = 0; y < level.Height; y++)
            {
                for (int x = 0; x < level.Width; x++)
                {
                    ushort wallId = level.Walls[x, y];
                    ushort objId = level.Objects[x, y];

                    rawFloorCode[x, y] = wallId;

                    // Walls and doors
                    if ((wallId >= 1 && wallId <= 63) ||
                        (wallId >= 90 && wallId <= 101))
                        map[x, y] = wallId;
                    else
                        map[x, y] = 0;

                    // Pushwall
                    if (objId == 98 && wallId >= 1 && wallId <= 63)
                        isPushWall[x, y] = true;

                    // The player's starting position
                    if (objId >= 19 && objId <= 22)
                    {
                        playerX = x + 0.5;
                        playerY = y + 0.5;

                    }

                    // Static objects and pickups
                    if (objId >= 23 && objId <= 70)
                    {
                        int spriteIdx = objId - 23;

                        if (spriteIdx >= 0 &&
                            spriteIdx < spriteTextures.Length)
                        {
                            sprites.Add(new SpriteInstance
                            {
                                X = x + 0.5,
                                Y = y + 0.5,
                                SpriteIndex = spriteIdx,
                                ObjectId = objId
                            });
                        }
                    }
                    // Fiender
                    else if (objId >= 108)
                    {
                        int enemySprite = 49;

                        // Dogs
                        if ((objId >= 134 && objId <= 141) ||
                            (objId >= 170 && objId <= 177) ||
                            (objId >= 206 && objId <= 213))
                        {
                            enemySprite = 98;
                        }
                        // SS-solders
                        else if ((objId >= 126 && objId <= 133) ||
                                 (objId >= 162 && objId <= 169) ||
                                 (objId >= 198 && objId <= 205))
                        {
                            enemySprite = 137;
                        }
                        // Hans Grosse
                        else if (objId == 214)
                        {
                            enemySprite = 175;
                        }

                        if (enemySprite < spriteTextures.Length)
                        {
                            sprites.Add(new SpriteInstance
                            {
                                X = x + 0.5,
                                Y = y + 0.5,
                                SpriteIndex = enemySprite,
                                BaseSpriteIndex = enemySprite,
                                ObjectId = objId,
                                AttackCooldown = aiRandom.Next(30, 80)
                            });
                        }
                    }
                }
            }

            // Clear old image data
            Array.Clear(pixels, 0, pixels.Length);

            // Draw the new map
            DrawMinimap();

            // Update bitmap
            int stride = ScreenWidth * 4;

            bitmap.WritePixels(
                new Int32Rect(0, 0, ScreenWidth, ScreenHeight),
                pixels,
                stride,
                0);

        }

        private void BtnDownload_Click(object sender, RoutedEventArgs e)
        {
            System.Diagnostics.Process.Start("https://www.dosgamesarchive.com/download/wolfenstein-3d/");
        }

        //To install the three data files from Wolf3d V1.0
        private void BtnInstall_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();

            dialog.Title = "Select Wolfenstein 3D v1.0 ZIP file";
            dialog.Filter = "ZIP files (*.zip)|*.zip";
            dialog.CheckFileExists = true;

            if (dialog.ShowDialog() != true)
                return;

            string zipFile = dialog.FileName;

            string sevenZip = Find7Zip();

            if (sevenZip == null)
            {
                MessageBoxResult result = MessageBox.Show(
                    "7-Zip is required to install the Wolfenstein 3D data files.\n\n" +
                    "Please install 7-Zip and try again.\n\n" +
                    "Would you like to visit the 7-Zip website?",
                    "7-Zip not found",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);

                if (result == MessageBoxResult.Yes)
                {
                    System.Diagnostics.Process.Start(
                        new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "https://www.7-zip.org/",
                            UseShellExecute = true
                        });
                }

                return;
            }

            // Create a unique temporary working folder
            string tempFolder = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "WolfMapInstall_" + Guid.NewGuid().ToString("N"));

            string outerFolder = System.IO.Path.Combine(tempFolder, "Outer");
            string innerFolder = System.IO.Path.Combine(tempFolder, "Inner");
            string gameFolder = System.IO.Path.Combine(tempFolder, "Game");

            try
            {
                // Unpack the outer ZIP archive
                if (!ExtractArchive(sevenZip, zipFile, outerFolder))
                {
                    MessageBox.Show(
                        "Could not extract the downloaded ZIP file.",
                        "Installation error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    return;
                }

                // Find the inner ZIP archive
                string innerZip = System.IO.Path.Combine(
                    outerFolder, "1WOLF3D.ZIP");

                if (!File.Exists(innerZip))
                {
                    MessageBox.Show(
                        "1WOLF3D.ZIP was not found in the downloaded archive.",
                        "Installation error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    return;
                }

                // Unpack the inner ZIP archive
                if (!ExtractArchive(sevenZip, innerZip, innerFolder))
                {
                    MessageBox.Show(
                        "Could not extract 1WOLF3D.ZIP.",
                        "Installation error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    return;
                }

                // Find the game archive
                string gameArchive = System.IO.Path.Combine(
                    innerFolder, "W3D1-ASP.EXE");

                if (!File.Exists(gameArchive))
                {
                    MessageBox.Show(
                        "W3D1-ASP.EXE was not found.",
                        "Installation error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    return;
                }

                // Unpack the game archive
                if (!ExtractArchive(sevenZip, gameArchive, gameFolder))
                {
                    MessageBox.Show(
                        "Could not extract W3D1-ASP.EXE.",
                        "Installation error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    return;
                }

                // Check that the original files are correct
                if (!CheckWolf3DData(gameFolder))
                {
                    MessageBox.Show(
                        "The Wolfenstein 3D data files do not match the original version 1.0.\n\n" +
                        "Installation has been cancelled.",
                        "Invalid game files",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    return;
                }

                // Install the verified files
                if (!InstallDataFiles(gameFolder))
                    return;

                MessageBox.Show(
                    "Wolfenstein 3D version 1.0 data files were successfully installed!\nPlease restart WolfMaps to load the installed data files.",
                    "Installation complete",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "An unexpected error occurred during installation:\n\n" +
                    ex.Message,
                    "Installation error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                // Always try to remove the temporary working folder
                if (Directory.Exists(tempFolder))
                {
                    try
                    {
                        Directory.Delete(tempFolder, true);
                    }
                    catch
                    {
                        // Ignore cleanup errors
                    }
                }
            }
        }
        //We need 7-Zip
        private string Find7Zip()
        {
            string path = @"C:\Program Files\7-Zip\7z.exe";

            if (File.Exists(path))
                return path;

            path = @"C:\Program Files (x86)\7-Zip\7z.exe";

            if (File.Exists(path))
                return path;

            return null;
        }
        //Extract the three data files
        private bool ExtractArchive(
            string sevenZip,
            string archiveFile,
            string outputFolder)
        {
            Directory.CreateDirectory(outputFolder);

            System.Diagnostics.ProcessStartInfo psi =
                new System.Diagnostics.ProcessStartInfo();

            psi.FileName = sevenZip;

            psi.Arguments =
                "x \"" + archiveFile + "\" -o\"" +
                outputFolder + "\" -y";

            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            using (System.Diagnostics.Process process =
                System.Diagnostics.Process.Start(psi))
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();

                process.WaitForExit();

                return process.ExitCode == 0;
            }
        }
        //Version Control
        private bool CheckFileMD5(string filePath, string expectedMD5)
        {
            if (!File.Exists(filePath))
                return false;

            using (MD5 md5 = MD5.Create())
            using (FileStream stream = File.OpenRead(filePath))
            {
                byte[] hash = md5.ComputeHash(stream);

                string actualMD5 = BitConverter.ToString(hash)
                    .Replace("-", "");

                return string.Equals(
                    actualMD5,
                    expectedMD5,
                    StringComparison.OrdinalIgnoreCase);
            }
        }
        //Version control of the data files
        private bool CheckWolf3DData(string folder)
        {
            bool vswapOK = CheckFileMD5(
                System.IO.Path.Combine(folder, "VSWAP.WL1"),
                "50AEBC9EDC2DE0C0A4622A7A59AE2097");

            bool mapHeadOK = CheckFileMD5(
                System.IO.Path.Combine(folder, "MAPHEAD.WL1"),
                "ED41668F5F1AF0C9BCF0464961B9E4CD");

            bool mapTempOK = CheckFileMD5(
                System.IO.Path.Combine(folder, "MAPTEMP.WL1"),
                "75668C68D30CE3B5D3C3BE8354201A7A");

            return vswapOK && mapHeadOK && mapTempOK;
        }

        private bool InstallDataFiles(string gameFolder)
        {
            string[] files =
            {
                "VSWAP.WL1",
                "MAPHEAD.WL1",
                "MAPTEMP.WL1"
            };

            string transactionFolder = System.IO.Path.Combine(
                dataFolder,
                ".WolfMapInstall_" + Guid.NewGuid().ToString("N"));

            string stageFolder = System.IO.Path.Combine(
                transactionFolder, "Stage");

            string backupFolder = System.IO.Path.Combine(
                transactionFolder, "Backup");

            List<string> installedFiles = new List<string>();

            try
            {
                Directory.CreateDirectory(dataFolder);
                Directory.CreateDirectory(stageFolder);
                Directory.CreateDirectory(backupFolder);

                // First, copy all new files to staging.
                foreach (string file in files)
                {
                    string source = System.IO.Path.Combine(gameFolder, file);
                    string staged = System.IO.Path.Combine(stageFolder, file);

                    File.Copy(source, staged, true);
                }

                // Also check the copied files.
                if (!CheckWolf3DData(stageFolder))
                    throw new Exception("Staged files failed MD5 validation.");

                // Back up old files and install new ones.
                foreach (string file in files)
                {
                    string destination = System.IO.Path.Combine(dataFolder, file);
                    string backup = System.IO.Path.Combine(backupFolder, file);
                    string staged = System.IO.Path.Combine(stageFolder, file);

                    if (File.Exists(destination))
                        File.Move(destination, backup);

                    File.Move(staged, destination);
                    installedFiles.Add(file);
                }

                // Check the completed installation.
                if (!CheckWolf3DData(dataFolder))
                    throw new Exception("Installed files failed MD5 validation.");

                Directory.Delete(transactionFolder, true);

                return true;
            }
            catch (Exception ex)
            {
                // Remove new files that were installed.
                foreach (string file in installedFiles)
                {
                    string destination = System.IO.Path.Combine(dataFolder, file);

                    if (File.Exists(destination))
                        File.Delete(destination);
                }

                // Restore previous files.
                foreach (string file in files)
                {
                    string backup = System.IO.Path.Combine(backupFolder, file);
                    string destination = System.IO.Path.Combine(dataFolder, file);

                    if (File.Exists(backup))
                    {
                        if (File.Exists(destination))
                            File.Delete(destination);

                        File.Move(backup, destination);
                    }
                }

                MessageBox.Show(
                    "Installation failed:\n\n" + ex.Message,
                    "Installation error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                return false;
            }
            finally
            {
                // Try to remove the working directory.
                if (Directory.Exists(transactionFolder))
                {
                    try
                    {
                        Directory.Delete(transactionFolder, true);
                    }
                    catch
                    {
                        // Temporary files may need to be removed manually.
                    }
                }
            }
        }
    }
}
