using System;
using System.IO;
using System.Text;
using Echoes.Audio;
using UnityEditor;
using UnityEngine;

namespace Echoes.EditorTools
{
    // Writes every game sound as a WAV file to Builds/audio-preview/ (git-ignored) so it can be listened to
    // outside Unity, plus index.txt with each sound's length, peak and priority.
    public static class SoundPreview
    {
        public const string Folder = "Builds/audio-preview";

        [MenuItem("Tools/Echoes/Export Sound Preview")]
        public static void Export()
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, Folder);
            Directory.CreateDirectory(dir);
            var index = new StringBuilder("sound\tseconds\tpeak\tpriority\n");
            int n = 0;
            foreach (SfxSound sound in Enum.GetValues(typeof(SfxSound)))
            {
                var cue = SfxLibrary.For(sound);
                if (sound == SfxSound.Blip)
                {
                    for (int i = 0; i < SfxLibrary.BlipRatios.Length; i++)
                        n += Write(dir, index, $"{(int)sound:00}_{sound}_{i}", SfxSynth.Render(SfxLibrary.BlipVariant(i)), cue.Priority);
                    continue;
                }
                n += Write(dir, index, $"{(int)sound:00}_{sound}", SfxSynth.Render(cue.Notes), cue.Priority);
            }
            File.WriteAllText(Path.Combine(dir, "index.txt"), index.ToString());
            Debug.Log($"[Echoes] Sound preview: {n} WAV files in {dir}");
            EditorUtility.RevealInFinder(Path.Combine(dir, "index.txt"));
        }

        static int Write(string dir, StringBuilder index, string fileName, float[] samples, int priority)
        {
            File.WriteAllBytes(Path.Combine(dir, fileName + ".wav"), SfxWav.Encode(samples, SfxSynth.SampleRate));
            index.Append(fileName).Append('\t')
                .Append(((float)samples.Length / SfxSynth.SampleRate).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)).Append('\t')
                .Append(SfxSynth.Peak(samples).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)).Append('\t')
                .Append(priority).Append('\n');
            return 1;
        }
    }
}
