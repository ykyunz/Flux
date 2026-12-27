using System;
using System.Collections.Generic;
using System.Linq;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Windows;

namespace Flux
{
    public partial class MainWindow : Window
    {
        private readonly string savePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Flux", "profiles.json");

        private readonly ObservableCollection<Profile> profiles = new();

        public MainWindow()
        {
            InitializeComponent();

            try
            {
                if (File.Exists(savePath))
                {
                    var saved = JsonSerializer.Deserialize<Profile[]>(File.ReadAllText(savePath));
                    foreach (var p in saved ?? Array.Empty<Profile>()) profiles.Add(p);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Couldn't load profiles.\n\n" + ex.Message);
            }

            if (profiles.Count == 0) profiles.Add(new Profile("Default", 60));

            FlagNameBox.ItemsSource = AllowedFlags.Select(f => $"{f.Key}  ({f.Value})").ToList();
            ProfileBox.ItemsSource = profiles;
            ProfilesGrid.ItemsSource = profiles;
            string lastPath = Path.Combine(Path.GetDirectoryName(savePath)!, "last.txt");
            int last = 0;
            if (File.Exists(lastPath)) int.TryParse(File.ReadAllText(lastPath), out last);
            ProfileBox.SelectedIndex = last >= 0 && last < profiles.Count ? last : 0;
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(savePath)!, "last.txt"),
                ProfileBox.SelectedIndex.ToString());
            base.OnClosing(e);
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            string name = NameBox.Text.Trim();
            if (name == "" || !int.TryParse(FpsBox.Text, out int fps) || fps <= 0)
            {
                MessageBox.Show("Enter a name and a whole number for the FPS cap.");
                return;
            }

            var profile = new Profile(name, fps);
            profiles.Add(profile);
            ProfileBox.SelectedItem = profile;
            NameBox.Clear();
            FpsBox.Clear();
            Save();
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (ProfileBox.SelectedItem is not Profile profile) return;
            profiles.Remove(profile);
            if (profiles.Count > 0) ProfileBox.SelectedIndex = 0;
            Save();
        }

        // Flags Roblox reads from ClientAppSettings.json. The list can change.
        private static readonly Dictionary<string, string> AllowedFlags = new()
        {
            ["DFIntCSGLevelOfDetailSwitchingDistance"] = "distance where unions get simpler, lower = more FPS",
            ["DFIntCSGLevelOfDetailSwitchingDistanceL12"] = "detail distance, level 1 to 2",
            ["DFIntCSGLevelOfDetailSwitchingDistanceL23"] = "detail distance, level 2 to 3",
            ["DFIntCSGLevelOfDetailSwitchingDistanceL34"] = "detail distance, level 3 to 4",
            ["DFFlagTextureQualityOverrideEnabled"] = "true turns on the texture quality override",
            ["DFIntTextureQualityOverride"] = "texture quality, 0 to 3",
            ["FIntDebugForceMSAASamples"] = "anti-aliasing: 1, 2 or 4",
            ["DFIntDebugFRMQualityLevelOverride"] = "locks graphics quality, 1 to 21",
            ["FIntFRMMaxGrassDistance"] = "how far grass draws, 0 = no grass",
            ["FIntFRMMinGrassDistance"] = "distance setting for where grass rendering starts",
            ["DFFlagDebugPauseVoxelizer"] = "true pauses voxel lighting updates",
            ["FFlagDebugSkyGray"] = "true makes the sky gray",
            ["FFlagDebugGraphicsPreferD3D11"] = "true prefers DirectX 11",
            ["FIntGrassMovementReducedMotionFactor"] = "reduces grass movement"
        };

        private void Profile_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e) => ShowFlags();

        private void ShowFlags()
        {
            FlagList.ItemsSource = (ProfileBox.SelectedItem as Profile)?.Flags
                .Select(f => $"{f.Key} = {f.Value}  ({AllowedFlags.GetValueOrDefault(f.Key)})").ToList();
        }

        private void SetFlag_Click(object sender, RoutedEventArgs e)
        {
            string value = FlagValueBox.Text.Trim();
            if (ProfileBox.SelectedItem is not Profile profile ||
                FlagNameBox.SelectedItem is not string flag || value == "")
            {
                MessageBox.Show("Pick a flag and enter a value.");
                return;
            }

            profile.Flags[flag.Split(' ')[0]] = value;
            ShowFlags();
            Save();
        }

        private void RemoveFlag_Click(object sender, RoutedEventArgs e)
        {
            if (ProfileBox.SelectedItem is not Profile profile ||
                FlagList.SelectedItem is not string line) return;

            profile.Flags.Remove(line.Split(" = ")[0]);
            ShowFlags();
            Save();
        }

        private void ApplyFlags()
        {
            if (ProfileBox.SelectedItem is not Profile profile) return;

            var folders = RobloxFolders();

            if (folders.Count == 0)
            {
                MessageBox.Show("Couldn't find the Roblox folder, so FFlags weren't applied.");
                return;
            }

            foreach (var folder in folders)
            {
                string settings = Path.Combine(folder, "ClientSettings");
                Directory.CreateDirectory(settings);
                File.WriteAllText(Path.Combine(settings, "ClientAppSettings.json"),
                    JsonSerializer.Serialize(profile.Flags));
            }
        }

        private void ApplyFpsCap()
        {
            if (ProfileBox.SelectedItem is not Profile profile) return;

            if (Process.GetProcessesByName("RobloxPlayerBeta").Length > 0)
            {
                MessageBox.Show("Roblox is already open. Close it and launch again to change the FPS cap.");
                return;
            }

            string path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Roblox", "GlobalBasicSettings_13.xml");

            string pattern = "(<int name=\"FramerateCap\">)-?\\d+(</int>)";
            string xml = File.Exists(path) ? File.ReadAllText(path) : "";

            if (!Regex.IsMatch(xml, pattern))
            {
                MessageBox.Show("FPS cap not applied. Join a game once, close Roblox, then try again.");
                return;
            }

            File.WriteAllText(path, Regex.Replace(xml, pattern, "${1}" + profile.Fps + "${2}"));
        }

        private static List<string> RobloxFolders()
        {
            string versions = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Roblox", "Versions");

            return Directory.Exists(versions)
                ? Directory.GetDirectories(versions)
                    .Where(d => File.Exists(Path.Combine(d, "RobloxPlayerBeta.exe"))).ToList()
                : new List<string>();
        }

        private string ModPath(string name) =>
            Path.Combine(Path.GetDirectoryName(savePath)!, "Mods", name);

        private void ChooseMod_Click(object sender, RoutedEventArgs e)
        {
            string name = (string)((FrameworkElement)sender).Tag;
            string filter = name switch
            {
                "cursor.png" => "PNG image|*.png",
                "death.ogg" => "OGG sound|*.ogg",
                _ => "Font|*.ttf;*.otf"
            };

            var dialog = new Microsoft.Win32.OpenFileDialog { Filter = filter };
            if (dialog.ShowDialog() != true) return;

            Directory.CreateDirectory(Path.GetDirectoryName(ModPath(name))!);
            File.Copy(dialog.FileName, ModPath(name), true);
            ModStatus.Text = "Saved. It applies the next time you launch.";
        }

        private void ResetMod_Click(object sender, RoutedEventArgs e)
        {
            File.Delete(ModPath((string)((FrameworkElement)sender).Tag));
            ModStatus.Text = "Reset. The original comes back the next time you launch.";
        }

        private void ApplyMods()
        {
            if (Process.GetProcessesByName("RobloxPlayerBeta").Length > 0) return;

            foreach (var folder in RobloxFolders())
            {
                string content = Path.Combine(folder, "content");

                SwapFile(Path.Combine(content, "textures", "Cursors", "KeyboardMouse", "ArrowCursor.png"), "cursor.png");
                SwapFile(Path.Combine(content, "textures", "Cursors", "KeyboardMouse", "ArrowFarCursor.png"), "cursor.png");
                SwapFile(Path.Combine(content, "sounds", "ouch.ogg"), "death.ogg");
                SwapFile(Path.Combine(content, "sounds", "oof.ogg"), "death.ogg");
                ApplyFont(Path.Combine(content, "fonts"));
            }
        }

        // Keeps a .fluxbak copy of the original so Reset can restore it.
        private void SwapFile(string target, string mod)
        {
            string backup = target + ".fluxbak";

            if (File.Exists(ModPath(mod)) && File.Exists(target))
            {
                if (!File.Exists(backup)) File.Copy(target, backup);
                File.Copy(ModPath(mod), target, true);
            }
            else if (File.Exists(backup))
            {
                File.Copy(backup, target, true);
            }
        }

        private void ApplyFont(string fonts)
        {
            string families = Path.Combine(fonts, "families");
            if (!Directory.Exists(families)) return;

            bool custom = File.Exists(ModPath("font.ttf"));
            if (custom) File.Copy(ModPath("font.ttf"), Path.Combine(fonts, "FluxFont.ttf"), true);

            foreach (var family in Directory.GetFiles(families, "*.json"))
            {
                string backup = family + ".fluxbak";

                if (custom)
                {
                    if (!File.Exists(backup)) File.Copy(family, backup);
                    File.WriteAllText(family, Regex.Replace(File.ReadAllText(backup),
                        "(\"assetId\"\\s*:\\s*\")[^\"]*(\")", "${1}rbxasset://fonts/FluxFont.ttf${2}"));
                }
                else if (File.Exists(backup))
                {
                    File.Copy(backup, family, true);
                }
            }
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
                File.WriteAllText(savePath, JsonSerializer.Serialize(profiles));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Couldn't save profiles.\n\n" + ex.Message);
            }
        }

        private void Launch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ApplyFlags();
                ApplyFpsCap();
                ApplyMods();
                Process.Start(new ProcessStartInfo("roblox://") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Couldn't launch Roblox. Is it installed?\n\n" + ex.Message);
            }
        }
    }

    public record Profile(string Name, int Fps)
    {
        public Dictionary<string, string> Flags { get; set; } = new();
    }
}
