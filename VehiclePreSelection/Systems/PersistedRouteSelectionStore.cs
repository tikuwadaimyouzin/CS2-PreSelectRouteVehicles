using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using UnityEngine;

namespace VehiclePreSelection
{
    internal static class PersistedRouteSelectionStore
    {
        [DataContract]
        internal sealed class PersistedSelectionFile
        {
            [DataMember]
            public List<PersistedRouteSelection> routes = new List<PersistedRouteSelection>();

            [DataMember]
            public List<PersistedColorPreference> colors = new List<PersistedColorPreference>();
        }

        [DataContract]
        internal sealed class PersistedRouteSelection
        {
            [DataMember]
            public string routeKey;

            [DataMember]
            public List<string> primary = new List<string>();

            [DataMember]
            public List<string> secondary = new List<string>();
        }

        [DataContract]
        internal sealed class PersistedColorPreference
        {
            [DataMember]
            public string key;

            [DataMember]
            public bool enabled;
        }

        private static readonly string s_Path =
            Path.Combine(Application.persistentDataPath, "ModsData", "VehiclePreSelection", "vehicle-selections.json");

        internal static string PathValue => s_Path;

        private static PersistedSelectionFile s_CachedFile;
        private static System.DateTime s_LastWriteTimeUtc;
        private static long s_Length;

        internal static PersistedSelectionFile Load()
        {
            try
            {
                var info = new FileInfo(s_Path);
                if (!info.Exists)
                {
                    s_CachedFile = null;
                    return new PersistedSelectionFile();
                }

                if (s_CachedFile != null && info.LastWriteTimeUtc == s_LastWriteTimeUtc && info.Length == s_Length)
                {
                    return s_CachedFile;
                }

                var json = File.ReadAllText(s_Path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new PersistedSelectionFile();
                }

                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
                var serializer = new DataContractJsonSerializer(typeof(PersistedSelectionFile));
                var file = serializer.ReadObject(stream) as PersistedSelectionFile ?? new PersistedSelectionFile();
                file.routes ??= new List<PersistedRouteSelection>();
                file.colors ??= new List<PersistedColorPreference>();
                s_CachedFile = file;
                s_LastWriteTimeUtc = info.LastWriteTimeUtc;
                s_Length = info.Length;
                return file;
            }
            catch (System.Exception ex)
            {
                Mod.LogException(ex, $"Failed to load persisted selections. Path={s_Path}.");
                return new PersistedSelectionFile();
            }
        }

        internal static void Save(PersistedSelectionFile file)
        {
            file.routes ??= new List<PersistedRouteSelection>();
            file.colors ??= new List<PersistedColorPreference>();
            var directory = System.IO.Path.GetDirectoryName(s_Path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using var stream = new MemoryStream();
            var serializer = new DataContractJsonSerializer(typeof(PersistedSelectionFile));
            serializer.WriteObject(stream, file);
            // Commit on the same volume so a failed write cannot truncate the
            // player's existing preferences. No backup file is retained.
            var temporary = s_Path + "." + System.Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temporary, stream.ToArray());
                if (File.Exists(s_Path))
                    File.Replace(temporary, s_Path, null);
                else
                    File.Move(temporary, s_Path);
                var info = new FileInfo(s_Path);
                s_CachedFile = file;
                s_LastWriteTimeUtc = info.LastWriteTimeUtc;
                s_Length = info.Length;
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        internal static PersistedRouteSelection Find(PersistedSelectionFile file, string routeKey)
        {
            if (file?.routes == null || string.IsNullOrEmpty(routeKey))
            {
                return null;
            }

            for (var i = 0; i < file.routes.Count; i++)
            {
                if (file.routes[i].routeKey == routeKey)
                {
                    return file.routes[i];
                }
            }

            return null;
        }

        internal static PersistedRouteSelection FindOrCreate(PersistedSelectionFile file, string routeKey)
        {
            var existing = Find(file, routeKey);
            if (existing != null)
            {
                return existing;
            }

            var created = new PersistedRouteSelection { routeKey = routeKey };
            file.routes.Add(created);
            return created;
        }

        internal static PersistedColorPreference FindColorPreference(PersistedSelectionFile file, string key)
        {
            if (file?.colors == null || string.IsNullOrEmpty(key))
            {
                return null;
            }

            for (var i = 0; i < file.colors.Count; i++)
            {
                if (file.colors[i].key == key)
                {
                    return file.colors[i];
                }
            }

            return null;
        }

        internal static PersistedColorPreference FindOrCreateColorPreference(PersistedSelectionFile file, string key)
        {
            var existing = FindColorPreference(file, key);
            if (existing != null)
            {
                return existing;
            }

            var created = new PersistedColorPreference { key = key };
            file.colors.Add(created);
            return created;
        }
    }
}
