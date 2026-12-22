using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GuitarCoach.Core;
using Windows.Storage;

namespace GuitarCoach.Services
{
    public sealed class ProgressStore
    {
        private readonly SemaphoreSlim saving = new SemaphoreSlim(1, 1);
        public PracticeProgress Data { get; private set; } = new PracticeProgress();
        public async Task LoadAsync()
        {
            var file = await ApplicationData.Current.LocalFolder.TryGetItemAsync("practice.json") as StorageFile;
            if (file == null) return;
            string json = await FileIO.ReadTextAsync(file);
            PracticeProgress loaded;
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                loaded = (PracticeProgress)new DataContractJsonSerializer(typeof(PracticeProgress)).ReadObject(stream);
            if (loaded == null || loaded.Lessons == null || loaded.Results == null || loaded.Earned == null || loaded.LessonCredits == null ||
                loaded.LessonCredits.Any(c => c == null || c.Split('|').Length != 2 || !Lessons.All.Any(l => l.Topic == c.Split('|')[0]) || !Music.Roots.Contains(c.Split('|')[1])) ||
                loaded.Results.Any(r => r == null || string.IsNullOrEmpty(r.Id) || r.Topic == null || r.Source == null))
                throw new InvalidDataException("Local progress has an invalid shape. It has not been overwritten.");
            Data = loaded;
        }
        public async Task SaveAsync()
        {
            await saving.WaitAsync();
            try
            {
                string json;
                using (var stream = new MemoryStream())
                {
                    new DataContractJsonSerializer(typeof(PracticeProgress)).WriteObject(stream, Data);
                    json = Encoding.UTF8.GetString(stream.ToArray());
                }
                var folder = ApplicationData.Current.LocalFolder;
                var temp = await folder.CreateFileAsync("practice.pending.json", CreationCollisionOption.ReplaceExisting);
                await FileIO.WriteTextAsync(temp, json);
                await temp.RenameAsync("practice.json", NameCollisionOption.ReplaceExisting);
            }
            finally { saving.Release(); }
        }
    }
}
